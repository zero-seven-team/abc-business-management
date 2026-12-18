using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using AbcBusinessManagement.Application.Common.Models;
using AbcBusinessManagement.Application.DTOs.Contracts;
using AbcBusinessManagement.Domain.Constants;
using Microsoft.EntityFrameworkCore;

namespace AbcBusinessManagement.IntegrationTests;

/// <summary>
/// Integration test cho PB-05 & PB-06:
/// Danh sách hợp đồng phân trang/lọc/tìm kiếm, tải xuống & xóa tệp đính kèm,
/// và quy tắc CTR-01 khi chỉnh sửa hợp đồng.
/// </summary>
[Collection(ApiCollection.Name)]
public sealed class ContractsSprint02ApiTests(ApiDatabaseFixture fixture)
{
    [Fact]
    public async Task GetContracts_SearchFilterAndPagination_ReturnsExpectedPage()
    {
        using var salesClient = fixture.CreateSalesClient();
        var tokenTag = $"KHO-{Guid.NewGuid():N}"[..12];

        var first = await TestData.CreateContractAsync(salesClient, $"Hợp đồng {tokenTag} Lô 01");
        var second = await TestData.CreateContractAsync(salesClient, $"Hợp đồng {tokenTag} Lô 02");

        // Tìm theo từ khóa độc nhất với pageSize=1
        var page1 = await salesClient.GetFromJsonAsync<PagedResult<ContractSummaryResponse>>(
            $"/api/contracts?search={tokenTag}&customerId={TestData.ActiveCustomerId}&status=Draft&page=1&pageSize=1",
            TestData.Json);

        Assert.NotNull(page1);
        Assert.Equal(2, page1.TotalItems);
        Assert.Equal(2, page1.TotalPages);
        Assert.Single(page1.Items);

        var page2 = await salesClient.GetFromJsonAsync<PagedResult<ContractSummaryResponse>>(
            $"/api/contracts?search={tokenTag}&page=2&pageSize=1",
            TestData.Json);

        Assert.NotNull(page2);
        Assert.Single(page2.Items);
        var returnedIds = new[] { page1.Items[0].Id, page2.Items[0].Id };
        Assert.Contains(first.Id, returnedIds);
        Assert.Contains(second.Id, returnedIds);

        // Từ khóa không khớp -> danh sách rỗng
        var empty = await salesClient.GetFromJsonAsync<PagedResult<ContractSummaryResponse>>(
            "/api/contracts?search=KHONG-TON-TAI-999999",
            TestData.Json);
        Assert.NotNull(empty);
        Assert.Empty(empty.Items);
        Assert.Equal(0, empty.TotalItems);
    }

    [Fact]
    public async Task UpdateContract_DraftAndRevisionRequested_SucceedsAndUpdatesAuditFields()
    {
        using var salesClient = fixture.CreateSalesClient();
        var created = await TestData.CreateContractAsync(salesClient, "Hợp đồng nháp ban đầu để cập nhật");

        var updateDraft = new UpdateContractRequest
        {
            ContractName = "Hợp đồng đã cập nhật ở trạng thái Bản nháp",
            CustomerId = TestData.ActiveCustomerId,
            EffectiveFrom = new DateOnly(2026, 11, 15),
            EffectiveTo = new DateOnly(2027, 11, 15),
            ContractValue = 180_000_000m,
            Currency = "VND",
            PaymentTerms = "Thanh toán 2 đợt trong vòng 30 ngày kể từ ngày xuất hóa đơn.",
            ServiceTerms = "Dịch vụ vận chuyển đa phương thức và khai báo hải quan.",
            Note = "Cập nhật giá trị theo thương thảo lần 2"
        };

        var draftResp = await salesClient.PutAsJsonAsync($"/api/contracts/{created.Id}", updateDraft);
        Assert.Equal(HttpStatusCode.OK, draftResp.StatusCode);
        var updatedDraft = await draftResp.Content.ReadFromJsonAsync<ContractDetailResponse>(TestData.Json);
        Assert.NotNull(updatedDraft);
        Assert.Equal("Hợp đồng đã cập nhật ở trạng thái Bản nháp", updatedDraft.ContractName);
        Assert.Equal(180_000_000m, updatedDraft.ContractValue);
        Assert.Equal(TestData.DemoActor, updatedDraft.UpdatedBy);
        Assert.NotNull(updatedDraft.UpdatedAt);

        // Chuyển sang RevisionRequested trực tiếp trong DB và xác nhận vẫn cho phép chỉnh sửa theo CTR-01
        await using (var db = fixture.CreateDbContext())
        {
            await db.Contracts
                .Where(c => c.Id == created.Id)
                .ExecuteUpdateAsync(s => s.SetProperty(c => c.Status, ContractStatusConstants.RevisionRequested));
        }

        updateDraft.ContractName = "Hợp đồng hoàn thiện sau yêu cầu chỉnh sửa";
        updateDraft.ContractValue = 195_000_000m;
        var revResp = await salesClient.PutAsJsonAsync($"/api/contracts/{created.Id}", updateDraft);
        Assert.Equal(HttpStatusCode.OK, revResp.StatusCode);
        var updatedRev = await revResp.Content.ReadFromJsonAsync<ContractDetailResponse>(TestData.Json);
        Assert.Equal(ContractStatusConstants.RevisionRequested, updatedRev!.Status);
        Assert.Equal(195_000_000m, updatedRev.ContractValue);
    }

    [Theory]
    [InlineData(ContractStatusConstants.Submitted)]
    [InlineData(ContractStatusConstants.UnderReview)]
    [InlineData(ContractStatusConstants.Approved)]
    [InlineData(ContractStatusConstants.Active)]
    [InlineData(ContractStatusConstants.Rejected)]
    [InlineData(ContractStatusConstants.Expired)]
    [InlineData(ContractStatusConstants.Cancelled)]
    public async Task UpdateContract_NonEditableStatus_Returns422ContractEditForbidden(string lockedStatus)
    {
        using var salesClient = fixture.CreateSalesClient();
        var created = await TestData.CreateContractAsync(salesClient, $"Hợp đồng kiểm tra CTR-01 ({lockedStatus})");

        await using (var db = fixture.CreateDbContext())
        {
            await db.Contracts
                .Where(c => c.Id == created.Id)
                .ExecuteUpdateAsync(s => s.SetProperty(c => c.Status, lockedStatus));
        }

        var resp = await salesClient.PutAsJsonAsync($"/api/contracts/{created.Id}", new UpdateContractRequest
        {
            ContractName = "Cố tình sửa hợp đồng đã khóa",
            CustomerId = TestData.ActiveCustomerId,
            EffectiveFrom = new DateOnly(2026, 11, 1),
            EffectiveTo = new DateOnly(2027, 10, 31),
            ContractValue = 99_000_000m,
            Currency = "VND",
            PaymentTerms = "Thanh toán chuyển khoản trong vòng 30 ngày.",
            ServiceTerms = "Dịch vụ vận chuyển container theo bảng giá."
        });

        Assert.Equal(HttpStatusCode.UnprocessableEntity, resp.StatusCode);
        var problem = await resp.Content.ReadFromJsonAsync<ProblemDto>(TestData.Json);
        var expectedCode = lockedStatus == ContractStatusConstants.Rejected
            ? "CONTRACT_REJECTED_IMMUTABLE"
            : "CONTRACT_EDIT_FORBIDDEN";
        Assert.Equal(expectedCode, problem!.ErrorCode);
    }

    [Fact]
    public async Task Attachments_DownloadAndDelete_WorksAndRespectsCtr01()
    {
        using var salesClient = fixture.CreateSalesClient();
        var created = await TestData.CreateContractAsync(salesClient, "Hợp đồng kiểm tra tải xuống và xóa tệp");

        var pdfBytes = Encoding.ASCII.GetBytes("%PDF-1.4\n%ABC Logistics test attachment\n%%EOF\n");
        using var form = new MultipartFormDataContent();
        var fileContent = new ByteArrayContent(pdfBytes);
        fileContent.Headers.ContentType = new MediaTypeHeaderValue("application/pdf");
        form.Add(fileContent, "files", "du-thao-hop-dong.pdf");

        var uploadResp = await salesClient.PostAsync($"/api/contracts/{created.Id}/attachments", form);
        Assert.Equal(HttpStatusCode.Created, uploadResp.StatusCode);
        var uploaded = await uploadResp.Content.ReadFromJsonAsync<UploadResultDto>(TestData.Json);
        var attachment = Assert.Single(uploaded!.Attachments);

        // Bất kỳ vai trò đăng nhập nào (VD: Phòng Kế toán) đều có thể tải xuống tệp đính kèm
        using var accountingClient = await fixture.CreateAuthenticatedClientAsync("chi.le", "Acc@123");
        var downloadResp = await accountingClient.GetAsync(
            $"/api/contracts/{created.Id}/attachments/{attachment.Id}/download");
        Assert.Equal(HttpStatusCode.OK, downloadResp.StatusCode);
        var downloadedBytes = await downloadResp.Content.ReadAsByteArrayAsync();
        Assert.Equal(pdfBytes, downloadedBytes);

        // Phòng Kế toán không được xóa tệp (403)
        var forbiddenDelete = await accountingClient.DeleteAsync(
            $"/api/contracts/{created.Id}/attachments/{attachment.Id}");
        Assert.Equal(HttpStatusCode.Forbidden, forbiddenDelete.StatusCode);

        // Sales xóa tệp ở trạng thái Draft -> 204 NoContent, sau đó tải xuống trả về 404
        var deleteResp = await salesClient.DeleteAsync(
            $"/api/contracts/{created.Id}/attachments/{attachment.Id}");
        Assert.Equal(HttpStatusCode.NoContent, deleteResp.StatusCode);

        var afterDeleteDownload = await salesClient.GetAsync(
            $"/api/contracts/{created.Id}/attachments/{attachment.Id}/download");
        Assert.Equal(HttpStatusCode.NotFound, afterDeleteDownload.StatusCode);
    }
}
