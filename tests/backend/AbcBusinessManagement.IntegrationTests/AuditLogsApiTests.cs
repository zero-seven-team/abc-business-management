using System.Net;
using System.Net.Http.Json;
using AbcBusinessManagement.Application.Common.Models;
using AbcBusinessManagement.Application.DTOs.AuditLogs;
using AbcBusinessManagement.Application.DTOs.Contracts;
using AbcBusinessManagement.Domain.Constants;

namespace AbcBusinessManagement.IntegrationTests;

/// <summary>
/// Integration test cho phân hệ Nhật ký hệ thống (PB-07):
/// Append-only, tự động ghi nhận CREATE/UPDATE với snapshot Old/New JSON, lọc dữ liệu và phân quyền RBAC.
/// </summary>
[Collection(ApiCollection.Name)]
public sealed class AuditLogsApiTests(ApiDatabaseFixture fixture)
{
    [Fact]
    public async Task ContractCreateAndUpdate_AppendsDistinctAuditLogsWithSnapshots()
    {
        using var salesClient = fixture.CreateSalesClient();
        using var directorClient = await fixture.CreateAuthenticatedClientAsync("huy.vo", "Director@123");

        var created = await TestData.CreateContractAsync(salesClient, "Hợp đồng kiểm tra vết nhật ký");

        var updateResp = await salesClient.PutAsJsonAsync($"/api/contracts/{created.Id}", new UpdateContractRequest
        {
            ContractName = "Hợp đồng kiểm tra vết nhật ký (Đã sửa)",
            CustomerId = TestData.ActiveCustomerId,
            EffectiveFrom = new DateOnly(2026, 11, 1),
            EffectiveTo = new DateOnly(2027, 10, 31),
            ContractValue = 222_000_000m,
            Currency = "VND",
            PaymentTerms = "Thanh toán chuyển khoản trong vòng 30 ngày.",
            ServiceTerms = "Cung cấp dịch vụ xếp dỡ và lưu kho container.",
            Note = "Bổ sung điều chỉnh giá trị kiểm toán"
        });
        Assert.Equal(HttpStatusCode.OK, updateResp.StatusCode);

        var logsResult = await directorClient.GetFromJsonAsync<PagedResult<AuditLogResponse>>(
            $"/api/audit-logs?entityType={AuditActionConstants.EntityTypes.Contract}&entityId={created.Id}&page=1&pageSize=20",
            TestData.Json);

        Assert.NotNull(logsResult);
        Assert.True(logsResult.TotalItems >= 2);

        var createLog = Assert.Single(logsResult.Items, x => x.Action == AuditActionConstants.Actions.Create);
        Assert.Equal(created.ContractCode, createLog.EntityCode);
        Assert.Equal(RoleConstants.Sales, createLog.ActorRole);
        Assert.Equal("Draft", createLog.NewStatus);
        Assert.False(string.IsNullOrWhiteSpace(createLog.NewValuesJson));

        var updateLog = Assert.Single(logsResult.Items, x => x.Action == AuditActionConstants.Actions.Update);
        Assert.Equal(created.ContractCode, updateLog.EntityCode);
        Assert.Equal("Bổ sung điều chỉnh giá trị kiểm toán", updateLog.Note);
        Assert.False(string.IsNullOrWhiteSpace(updateLog.OldValuesJson));
        Assert.False(string.IsNullOrWhiteSpace(updateLog.NewValuesJson));
        Assert.Contains("222000000", updateLog.NewValuesJson);
    }

    [Fact]
    public async Task AuditLogs_EnforcesRoleAccessAndAppendOnlyEndpoints()
    {
        using var adminClient = await fixture.CreateAuthenticatedClientAsync("admin", "Admin@123");
        using var directorClient = await fixture.CreateAuthenticatedClientAsync("huy.vo", "Director@123");
        using var salesClient = fixture.CreateSalesClient();
        using var legalClient = await fixture.CreateAuthenticatedClientAsync("dung.pham", "Legal@123");

        Assert.Equal(HttpStatusCode.OK, (await adminClient.GetAsync("/api/audit-logs")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await directorClient.GetAsync("/api/audit-logs")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await salesClient.GetAsync("/api/audit-logs")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await legalClient.GetAsync("/api/audit-logs")).StatusCode);

        // Append-only: không có endpoint sửa/xóa nhật ký
        var deleteResp = await adminClient.DeleteAsync($"/api/audit-logs/{Guid.NewGuid()}");
        Assert.True(deleteResp.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.MethodNotAllowed);

        var putResp = await adminClient.PutAsJsonAsync($"/api/audit-logs/{Guid.NewGuid()}", new { note = "tamper" });
        Assert.True(putResp.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.MethodNotAllowed);
    }
}
