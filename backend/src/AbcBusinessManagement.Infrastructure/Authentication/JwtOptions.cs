namespace AbcBusinessManagement.Infrastructure.Authentication;

public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    public string Issuer { get; set; } = "AbcBusinessManagement";
    public string Audience { get; set; } = "AbcBusinessManagementWeb";
    public string SigningKey { get; set; } = string.Empty;
    public int AccessTokenMinutes { get; set; } = 60;
}
