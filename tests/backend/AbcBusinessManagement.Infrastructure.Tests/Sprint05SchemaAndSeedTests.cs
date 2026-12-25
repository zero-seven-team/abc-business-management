using AbcBusinessManagement.Domain.Constants;
using AbcBusinessManagement.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace AbcBusinessManagement.Infrastructure.Tests;

public sealed class Sprint05SchemaAndSeedTests(PostgresFixture database) : IClassFixture<PostgresFixture>
{
    private static readonly Guid ActiveCustomerId = Guid.Parse("11111111-1111-1111-1111-111111111101");
    private static readonly Guid PriceListDocTypeId = Guid.Parse("33333333-3333-3333-3333-333333333303");
    private static readonly Guid PaymentDocTypeId = Guid.Parse("33333333-3333-3333-3333-333333333304");
    private static readonly Guid AddendumDocTypeId = Guid.Parse("33333333-3333-3333-3333-333333333302");

    [Fact]
    public async Task MigrationSeedsAllFourDefaultWorkflowDefinitions()
    {
        await using var context = database.CreateContext();

        var activeWorkflows = await context.WorkflowDefinitions
            .AsNoTracking()
            .Include(w => w.Steps)
            .Where(w => w.IsActive)
            .ToListAsync();

        Assert.True(activeWorkflows.Count >= 4);

        var plWf = Assert.Single(activeWorkflows, w => w.DocumentTypeId == PriceListDocTypeId);
        var plSteps = plWf.Steps.OrderBy(s => s.StepOrder).ToList();
        Assert.Equal(2, plSteps.Count);
        Assert.Equal(RoleConstants.Accounting, plSteps[0].RequiredRole);
        Assert.Equal(RoleConstants.Management, plSteps[1].RequiredRole);

        var payWf = Assert.Single(activeWorkflows, w => w.DocumentTypeId == PaymentDocTypeId);
        var paySteps = payWf.Steps.OrderBy(s => s.StepOrder).ToList();
        Assert.Equal(2, paySteps.Count);
        Assert.Equal(RoleConstants.Operations, paySteps[0].RequiredRole);
        Assert.Equal(RoleConstants.Management, paySteps[1].RequiredRole);

        var addWf = Assert.Single(activeWorkflows, w => w.DocumentTypeId == AddendumDocTypeId);
        var addSteps = addWf.Steps.OrderBy(s => s.StepOrder).ToList();
        Assert.Equal(2, addSteps.Count);
        Assert.Equal(RoleConstants.Legal, addSteps[0].RequiredRole);
        Assert.Equal(RoleConstants.Management, addSteps[1].RequiredRole);
    }

    [Fact]
    public async Task PriceLists_BtreeGistExclusionConstraint_BlocksOverlappingEffectiveForCustomerAndContractScopes()
    {
        var customerPl1Id = Guid.NewGuid();
        var customerPl2Id = Guid.NewGuid();
        var contractId = Guid.NewGuid();
        var contractPl1Id = Guid.NewGuid();
        var contractPl2Id = Guid.NewGuid();

        await using (var setup = database.CreateContext())
        {
            setup.Contracts.Add(new Contract
            {
                Id = contractId,
                ContractCode = "HD-2026-951",
                ContractName = "Hợp đồng kiểm tra ràng buộc btree_gist Sprint 05",
                CustomerId = ActiveCustomerId,
                EffectiveFrom = new DateOnly(2026, 1, 1),
                EffectiveTo = new DateOnly(2026, 12, 31),
                ContractValue = 100_000_000m,
                Currency = "VND",
                PaymentTerms = "Thanh toán trong vòng 30 ngày kể từ ngày xuất hóa đơn.",
                ServiceTerms = "Dịch vụ khai thác container và lưu bãi theo sản lượng.",
                Status = ContractStatusConstants.Active,
                CreatedBy = "NV-KD-001 | Nguyễn Văn An"
            });

            setup.PriceLists.Add(new PriceList
            {
                Id = customerPl1Id,
                PriceListCode = "BG-2026-901",
                Name = "Bảng giá khách hàng hiệu lực 1",
                ScopeType = PriceListScopeTypes.Customer,
                CustomerId = ActiveCustomerId,
                ContractId = null,
                ServiceCategory = ServiceCategories.Transport,
                VersionNumber = 1,
                RootPriceListId = customerPl1Id,
                ValidFrom = new DateOnly(2026, 1, 1),
                ValidTo = new DateOnly(2026, 6, 30),
                Currency = "VND",
                Status = PriceListStatusConstants.Effective,
                CreatedBy = "NV-KD-001 | Nguyễn Văn An"
            });

            setup.PriceLists.Add(new PriceList
            {
                Id = contractPl1Id,
                PriceListCode = "BG-2026-902",
                Name = "Bảng giá hợp đồng hiệu lực 1",
                ScopeType = PriceListScopeTypes.Contract,
                CustomerId = ActiveCustomerId,
                ContractId = contractId,
                ServiceCategory = ServiceCategories.ContainerOps,
                VersionNumber = 1,
                RootPriceListId = contractPl1Id,
                ValidFrom = new DateOnly(2026, 1, 1),
                ValidTo = new DateOnly(2026, 6, 30),
                Currency = "VND",
                Status = PriceListStatusConstants.Effective,
                CreatedBy = "NV-KD-001 | Nguyễn Văn An"
            });

            await setup.SaveChangesAsync();
        }

        try
        {
            // 1. Chồng lấn phạm vi Customer (contract_id IS NULL) -> SQLSTATE 23P01
            await using (var overlapCustomer = database.CreateContext())
            {
                overlapCustomer.PriceLists.Add(new PriceList
                {
                    Id = customerPl2Id,
                    PriceListCode = "BG-2026-903",
                    Name = "Bảng giá khách hàng chồng lấn",
                    ScopeType = PriceListScopeTypes.Customer,
                    CustomerId = ActiveCustomerId,
                    ContractId = null,
                    ServiceCategory = ServiceCategories.Transport,
                    VersionNumber = 1,
                    RootPriceListId = customerPl2Id,
                    ValidFrom = new DateOnly(2026, 6, 30),
                    ValidTo = new DateOnly(2026, 12, 31),
                    Currency = "VND",
                    Status = PriceListStatusConstants.Effective,
                    CreatedBy = "NV-KD-001 | Nguyễn Văn An"
                });

                var ex = await Assert.ThrowsAsync<DbUpdateException>(() => overlapCustomer.SaveChangesAsync());
                var pg = Assert.IsType<PostgresException>(ex.InnerException);
                Assert.Equal("23P01", pg.SqlState);
                Assert.Equal("ex_price_lists_no_overlapping_effective", pg.ConstraintName);
            }

            // 2. Chồng lấn phạm vi Contract -> SQLSTATE 23P01
            await using (var overlapContract = database.CreateContext())
            {
                overlapContract.PriceLists.Add(new PriceList
                {
                    Id = contractPl2Id,
                    PriceListCode = "BG-2026-904",
                    Name = "Bảng giá hợp đồng chồng lấn",
                    ScopeType = PriceListScopeTypes.Contract,
                    CustomerId = ActiveCustomerId,
                    ContractId = contractId,
                    ServiceCategory = ServiceCategories.ContainerOps,
                    VersionNumber = 1,
                    RootPriceListId = contractPl2Id,
                    ValidFrom = new DateOnly(2026, 3, 1),
                    ValidTo = new DateOnly(2026, 8, 31),
                    Currency = "VND",
                    Status = PriceListStatusConstants.Effective,
                    CreatedBy = "NV-KD-001 | Nguyễn Văn An"
                });

                var ex = await Assert.ThrowsAsync<DbUpdateException>(() => overlapContract.SaveChangesAsync());
                var pg = Assert.IsType<PostgresException>(ex.InnerException);
                Assert.Equal("23P01", pg.SqlState);
                Assert.Equal("ex_price_lists_no_overlapping_effective", pg.ConstraintName);
            }

            // 3. Khóa cứng currency = 'VND' -> SQLSTATE 23514
            await using (var badCurrency = database.CreateContext())
            {
                var id = Guid.NewGuid();
                badCurrency.PriceLists.Add(new PriceList
                {
                    Id = id,
                    PriceListCode = "BG-2026-905",
                    Name = "Bảng giá ngoại tệ sai quy định",
                    ScopeType = PriceListScopeTypes.Customer,
                    CustomerId = ActiveCustomerId,
                    ServiceCategory = ServiceCategories.Handling,
                    VersionNumber = 1,
                    RootPriceListId = id,
                    ValidFrom = new DateOnly(2026, 1, 1),
                    ValidTo = new DateOnly(2026, 12, 31),
                    Currency = "USD",
                    Status = PriceListStatusConstants.Draft,
                    CreatedBy = "NV-KD-001 | Nguyễn Văn An"
                });

                var ex = await Assert.ThrowsAsync<DbUpdateException>(() => badCurrency.SaveChangesAsync());
                var pg = Assert.IsType<PostgresException>(ex.InnerException);
                Assert.Equal(PostgresErrorCodes.CheckViolation, pg.SqlState);
                Assert.Equal("ck_price_lists_currency", pg.ConstraintName);
            }

            // 4. Ràng buộc UNIQUE (root_price_list_id, version_number)
            await using (var dupVer = database.CreateContext())
            {
                dupVer.PriceLists.Add(new PriceList
                {
                    Id = Guid.NewGuid(),
                    PriceListCode = "BG-2026-906",
                    Name = "Bảng giá trùng số phiên bản",
                    ScopeType = PriceListScopeTypes.Customer,
                    CustomerId = ActiveCustomerId,
                    ServiceCategory = ServiceCategories.Transport,
                    VersionNumber = 1,
                    RootPriceListId = customerPl1Id,
                    ValidFrom = new DateOnly(2027, 1, 1),
                    ValidTo = new DateOnly(2027, 12, 31),
                    Currency = "VND",
                    Status = PriceListStatusConstants.Draft,
                    CreatedBy = "NV-KD-001 | Nguyễn Văn An"
                });

                var ex = await Assert.ThrowsAsync<DbUpdateException>(() => dupVer.SaveChangesAsync());
                var pg = Assert.IsType<PostgresException>(ex.InnerException);
                Assert.Equal(PostgresErrorCodes.UniqueViolation, pg.SqlState);
                Assert.Equal("ux_price_lists_root_version", pg.ConstraintName);
            }
        }
        finally
        {
            await using var cleanup = database.CreateContext();
            await cleanup.PriceLists.Where(p => p.Id == customerPl1Id || p.Id == contractPl1Id).ExecuteDeleteAsync();
            await cleanup.Contracts.Where(c => c.Id == contractId).ExecuteDeleteAsync();
        }
    }
}
