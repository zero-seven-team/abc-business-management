using System.Net.Http.Json;
using System.Text.Json;

namespace AbcBusinessManagement.Api.Tests;

public sealed class Sprint05ErrorHandlingTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Theory]
    [InlineData("PRICE_LIST_NOT_FOUND", 404, null)]
    [InlineData("ACTUAL_VOLUME_NOT_FOUND", 404, null)]
    [InlineData("PRICE_LIST_OVERLAP_CONFLICT", 409, "validFrom")]
    [InlineData("PRICE_LIST_OPEN_VERSION_EXISTS", 409, null)]
    [InlineData("PRICE_LIST_DUPLICATE_SERVICE_CODE", 409, "items")]
    [InlineData("ACTUAL_VOLUME_PERIOD_EXISTS", 409, "billingPeriod")]
    [InlineData("PRICE_LIST_SCOPE_INVALID", 422, null)]
    [InlineData("PRICE_LIST_EDIT_FORBIDDEN", 422, null)]
    [InlineData("PRICE_LIST_BILLING_LOCKED", 422, null)]
    [InlineData("PRICE_LIST_DELETE_FORBIDDEN", 422, null)]
    [InlineData("PRICE_LIST_SUBMIT_FORBIDDEN", 422, null)]
    [InlineData("PRICE_LIST_VERSION_FORBIDDEN", 422, null)]
    [InlineData("CONTRACT_NOT_ACTIVE_FOR_VOLUME", 422, null)]
    [InlineData("VOLUME_PERIOD_LOCKED", 422, null)]
    [InlineData("VOLUME_STATUS_TRANSITION_INVALID", 422, null)]
    [InlineData("VOLUME_UNLOCK_REASON_REQUIRED", 422, "reason")]
    [InlineData("VOLUME_ALREADY_BILLED", 422, null)]
    public async Task Sprint05DomainErrorsMapToExpectedRfc7807StatusAndField(
        string errorCode,
        int expectedStatus,
        string? expectedField)
    {
        using var client = factory.CreateClient();
        using var response = await client.GetAsync($"/test/errors/domain/{errorCode}");

        Assert.Equal(expectedStatus, (int)response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);

        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(expectedStatus, problem.GetProperty("status").GetInt32());
        Assert.Equal(errorCode, problem.GetProperty("errorCode").GetString());
        Assert.Equal("https://tools.ietf.org/html/rfc7807", problem.GetProperty("type").GetString());
        Assert.False(string.IsNullOrWhiteSpace(problem.GetProperty("title").GetString()));
        Assert.False(string.IsNullOrWhiteSpace(problem.GetProperty("traceId").GetString()));

        if (expectedField is not null)
        {
            Assert.True(problem.TryGetProperty("errors", out var errorsElement));
            Assert.True(errorsElement.TryGetProperty(expectedField, out var fieldErrors));
            Assert.NotEmpty(fieldErrors.EnumerateArray());
        }
    }
}
