namespace LicenseKeyTool.Models;

public sealed class LicensePayload
{
    public string Customer { get; set; } = "";
    public string Product { get; set; } = "";
    public DateTime IssuedUtc { get; set; }
    public DateTime ExpiryUtc { get; set; }
    public string[] Features { get; set; } = Array.Empty<string>();
}
