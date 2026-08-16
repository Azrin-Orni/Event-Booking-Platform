namespace EventBookingPlatform.Api.Common.Auth;

public class JwtSettings
{
    public string Key { get; set; } = string.Empty;
    public string Issuer { get; set; } = string.Empty;
    public string Audience { get; set; } = string.Empty;
    public int ExpiryMinutes { get; set; } = 60;
}

public class SeatHoldSettings
{
    public int HoldDurationMinutes { get; set; } = 5;
    public int ExpirySweepIntervalSeconds { get; set; } = 20;
}
