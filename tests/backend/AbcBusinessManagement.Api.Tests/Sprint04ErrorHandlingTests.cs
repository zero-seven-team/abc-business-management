using System.Net.Http.Json;
using System.Text.Json;

namespace AbcBusinessManagement.Api.Tests;

public sealed class Sprint04ErrorHandlingTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Theory]
    [InlineData("TOKEN_REVOKED", 401, null)]
    [InlineData("INVALID_ATTACHMENT", 400, "files")]
    [InlineData("DOCUMENT_NOT_FOUND", 404, null)]
    [InlineData("NOTIFICATION_NOT_FOUND", 404, null)]
    [InlineData("OUTBOX_EVENT_NOT_FOUND", 404, null)]
    [InlineData("CONTRACT_DELETE_FORBIDDEN", 422, null)]
    [InlineData("OUTBOX_EVENT_RETRY_FORBIDDEN", 422, null)]
    [InlineData("LAST_ADMIN_LOCK_FORBIDDEN", 422, null)]
    [InlineData("ADMIN_ROLE_CHANGE_FORBIDDEN", 422, null)]
    [InlineData("WORKFLOW_DEFINITION_IMMUTABLE", 422, null)]
    [InlineData("WORKFLOW_NOT_REQUIRED", 422, null)]
    public async Task Sprint04DomainErrorsMapToExpectedRfc7807StatusAndField(
        string errorCode,
        int expectedStatus,
        string? expectedField)
    {
        using var client = factory.CreateClient();
        var path = $"/test/errors/domain/{errorCode}";
        using var response = await client.GetAsync(path);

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
