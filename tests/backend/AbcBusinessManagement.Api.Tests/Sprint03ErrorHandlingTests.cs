using System.Net.Http.Json;
using System.Text.Json;

namespace AbcBusinessManagement.Api.Tests;

public sealed class Sprint03ErrorHandlingTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Theory]
    [InlineData("APPROVAL_NOT_ASSIGNEE", 403, null)]
    [InlineData("DOCUMENT_TYPE_NOT_FOUND", 404, null)]
    [InlineData("WORKFLOW_DEFINITION_NOT_FOUND", 404, null)]
    [InlineData("WORKFLOW_INSTANCE_NOT_FOUND", 404, null)]
    [InlineData("DOCUMENT_TYPE_CODE_EXISTS", 409, "code")]
    [InlineData("WORKFLOW_ALREADY_IN_PROGRESS", 409, null)]
    [InlineData("APPROVAL_STEP_NOT_ACTIONABLE", 409, null)]
    [InlineData("CONCURRENCY_CONFLICT", 409, null)]
    [InlineData("INVALID_WORKFLOW_STEPS", 422, "steps")]
    [InlineData("INVALID_STEP_ASSIGNEE", 422, null)]
    [InlineData("CONTRACT_SUBMIT_FORBIDDEN", 422, null)]
    [InlineData("CONTRACT_ATTACHMENT_REQUIRED", 422, "attachments")]
    [InlineData("CONTRACT_REJECTED_IMMUTABLE", 422, null)]
    [InlineData("CONTRACT_CLONE_FORBIDDEN", 422, null)]
    [InlineData("COMMENT_REQUIRED", 422, "comment")]
    public async Task Sprint03DomainErrorsMapToExpectedRfc7807StatusAndField(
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
