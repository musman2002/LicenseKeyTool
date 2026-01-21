namespace LicenseKeyTool.Utils;

public static class Base64Url
{
    public static string Encode(byte[] data)
    {
        var s = Convert.ToBase64String(data);
        s = s.TrimEnd('=').Replace('+', '-').Replace('/', '_');
        return s;
    }

    public static byte[] Decode(string base64Url)
    {
        var s = base64Url.Replace('-', '+').Replace('_', '/');
        switch (s.Length % 4)
        {
            case 0: break;
            case 2: s += "=="; break;
            case 3: s += "="; break;
            default: throw new FormatException("Invalid Base64Url length.");
        }
        return Convert.FromBase64String(s);
    }
}
