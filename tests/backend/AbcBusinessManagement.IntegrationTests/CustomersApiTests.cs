using System.Net;
using System.Net.Http.Json;
using AbcBusinessManagement.Application.DTOs.Customers;
using Microsoft.EntityFrameworkCore;

namespace AbcBusinessManagement.IntegrationTests;

/// <summary>
/// Integration test cho phân hệ Quản lý Khách hàng (PB-04):
/// CRUD, kiểm tra trùng mã 409, tạm ngưng -> 422 khi tạo hợp đồng, kích hoạt lại và phân quyền RBAC.
/// </summary>
[Collection(ApiCollection.Name)]
public sealed class CustomersApiTests(ApiDatabaseFixture fixture)
{
    [Fact]
    public async Task CustomerLifecycle_CreateDuplicateUpdateSuspendAndReactivate_WorksEndToEnd()
    {
        using var salesClient = fixture.CreateSalesClient();
        var uniqueCode = $"KH-IT-{Guid.NewGuid():N}"[..14].ToUpperInvariant();
        Guid? createdCustomerId = null;

        try
        {
            // 1. Tạo mới khách hàng thành công (201)
            var createBody = new CreateCustomerRequest
            {
                CustomerCode = uniqueCode,
                CompanyName = "Công ty TNHH Kiểm thử Vận tải Sài Gòn",
                TaxCode = "0318889991",
                LegalRepresentative = "Ông Nguyễn Hoàng Nam",
                ContactPerson = "Bà Lê Thanh Thảo",
                ContactEmail = "thao.le@saigon-it.vn",
                ContactPhone = "0909888777",
                Address = "100 Nguyễn Văn Trỗi, Quận Phú Nhuận, TP.HCM"
            };

            var createResp = await salesClient.PostAsJsonAsync("/api/customers", createBody);
            Assert.Equal(HttpStatusCode.Created, createResp.StatusCode);
            var created = await createResp.Content.ReadFromJsonAsync<CustomerResponse>(TestData.Json);
            Assert.NotNull(created);
            createdCustomerId = created.Id;
            Assert.Equal(uniqueCode, created.CustomerCode);
            Assert.Equal("Active", created.Status);
            Assert.Equal("Ông Nguyễn Hoàng Nam", created.LegalRepresentative);

            // 2. Tạo trùng mã khách hàng trả về 409 CUSTOMER_CODE_EXISTS
            var dupResp = await salesClient.PostAsJsonAsync("/api/customers", createBody);
            Assert.Equal(HttpStatusCode.Conflict, dupResp.StatusCode);
            var dupProblem = await dupResp.Content.ReadFromJsonAsync<ProblemDto>(TestData.Json);
            Assert.Equal("CUSTOMER_CODE_EXISTS", dupProblem!.ErrorCode);

            // 3. Cập nhật thông tin khách hàng (200)
            var updateBody = new UpdateCustomerRequest
            {
                CustomerCode = uniqueCode,
                CompanyName = "Công ty CP Kiểm thử Vận tải Sài Gòn (Mới)",
                TaxCode = "0318889991",
                LegalRepresentative = "Ông Nguyễn Hoàng Nam",
                ContactPerson = "Bà Trần Thị Hương",
                ContactEmail = "huong.tran@saigon-it.vn",
                ContactPhone = "0909111222",
                Address = "200 Điện Biên Phủ, Quận Bình Thạnh, TP.HCM",
                Note = "Cập nhật đầu mối liên hệ"
            };

            var updateResp = await salesClient.PutAsJsonAsync($"/api/customers/{created.Id}", updateBody);
            Assert.Equal(HttpStatusCode.OK, updateResp.StatusCode);
            var updated = await updateResp.Content.ReadFromJsonAsync<CustomerResponse>(TestData.Json);
            Assert.Equal("Công ty CP Kiểm thử Vận tải Sài Gòn (Mới)", updated!.CompanyName);
            Assert.Equal("Bà Trần Thị Hương", updated.ContactPerson);

            // 4. Tạm ngưng khách hàng (Inactive) -> không còn trong activeOnly=true và chặn tạo hợp đồng (422)
            var suspendResp = await salesClient.PatchAsJsonAsync(
                $"/api/customers/{created.Id}/status",
                new UpdateCustomerStatusRequest { Status = "Inactive", Note = "Tạm ngưng đối soát công nợ" });
            Assert.Equal(HttpStatusCode.OK, suspendResp.StatusCode);
            var suspended = await suspendResp.Content.ReadFromJsonAsync<CustomerResponse>(TestData.Json);
            Assert.Equal("Inactive", suspended!.Status);

            var activeList = await salesClient.GetFromJsonAsync<List<CustomerResponse>>(
                "/api/customers?activeOnly=true", TestData.Json);
            Assert.DoesNotContain(activeList!, x => x.Id == created.Id);

            var contractResp = await salesClient.PostAsJsonAsync("/api/contracts", new
            {
                contractName = "Hợp đồng kiểm tra khách hàng tạm ngưng",
                customerId = created.Id,
                effectiveFrom = "2026-11-01",
                effectiveTo = "2027-10-31",
                contractValue = 50_000_000m,
                currency = "VND",
                paymentTerms = "Thanh toán chuyển khoản trong vòng 30 ngày.",
                serviceTerms = "Dịch vụ vận chuyển container theo đơn hàng."
            });
            Assert.Equal(HttpStatusCode.UnprocessableEntity, contractResp.StatusCode);
            var inactiveProblem = await contractResp.Content.ReadFromJsonAsync<ProblemDto>(TestData.Json);
            Assert.Equal("CUSTOMER_INACTIVE", inactiveProblem!.ErrorCode);

            // 5. Kích hoạt lại khách hàng (Active)
            var activateResp = await salesClient.PatchAsJsonAsync(
                $"/api/customers/{created.Id}/status",
                new UpdateCustomerStatusRequest { Status = "Active", Note = "Hoàn tất đối soát" });
            Assert.Equal(HttpStatusCode.OK, activateResp.StatusCode);
            var reactivated = await activateResp.Content.ReadFromJsonAsync<CustomerResponse>(TestData.Json);
            Assert.Equal("Active", reactivated!.Status);
        }
        finally
        {
            // Dọn dẹp khách hàng thử nghiệm để không ảnh hưởng kiểm thử danh sách seed gốc
            if (createdCustomerId.HasValue)
            {
                await using var db = fixture.CreateDbContext();
                await db.Customers.Where(c => c.Id == createdCustomerId.Value).ExecuteDeleteAsync();
            }
        }
    }

    [Fact]
    public async Task NonSalesRole_CanReadCustomers_ButGets403OnWrite()
    {
        using var opsClient = await fixture.CreateAuthenticatedClientAsync("binh.tran", "Ops@123");

        var getResp = await opsClient.GetAsync("/api/customers?activeOnly=false");
        Assert.Equal(HttpStatusCode.OK, getResp.StatusCode);

        var postResp = await opsClient.PostAsJsonAsync("/api/customers", new CreateCustomerRequest
        {
            CustomerCode = "KH-OPS-403",
            CompanyName = "Công ty thử quyền Khai thác",
            TaxCode = "0312223334",
            LegalRepresentative = "Ông A",
            ContactPerson = "Bà B",
            ContactEmail = "ops@test.vn",
            ContactPhone = "0901234567",
            Address = "10 Lê Lợi, Quận 1, TP.HCM"
        });
        Assert.Equal(HttpStatusCode.Forbidden, postResp.StatusCode);

        var patchResp = await opsClient.PatchAsJsonAsync(
            $"/api/customers/{TestData.ActiveCustomerId}/status",
            new UpdateCustomerStatusRequest { Status = "Inactive" });
        Assert.Equal(HttpStatusCode.Forbidden, patchResp.StatusCode);
    }
}
