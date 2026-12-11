namespace LeaveEase.Api.Configuration;

public sealed class JwtSettings
{
    public const string SectionName = "JwtSettings";

    public string Issuer { get; set; } = "LeaveEase.Api";
    public string Audience { get; set; } = "LeaveEase.Client";
    public string SigningKey { get; set; } = string.Empty;
    public int ExpiryMinutes { get; set; } = 120;
}
