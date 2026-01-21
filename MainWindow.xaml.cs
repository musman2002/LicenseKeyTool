using LicenseKeyTool.Crypto;
using LicenseKeyTool.Models;
using System.Text;
using System.Windows;

namespace LicenseKeyTool;

public partial class MainWindow
{
    public MainWindow()
    {
        InitializeComponent();

        // sensible defaults
        TxtProduct.Text = "MyApp";
        DpExpiry.SelectedDate = DateTime.UtcNow.Date.AddMonths(1);
        TxtFeatures.Text = "pro,cloud,export";
    }

    private void BtnGenerateKeys_Click(object sender, System.Windows.RoutedEventArgs e)
    {
        var kp = LicenseCrypto.GenerateKeyPairPem();
        TxtPublicKeyPem.Text = kp.PublicKeyPem;
        TxtPrivateKeyPem.Text = kp.PrivateKeyPem;

        // also place public key in validator side for convenience
        TxtValidatePublicKeyPem.Text = kp.PublicKeyPem;
        TxtGenStatus.Text = "✅ Generated new keypair.";
    }

    private void BtnCopyPublic_Click(object sender, System.Windows.RoutedEventArgs e)
    {
        Clipboard.SetText(TxtPublicKeyPem.Text ?? "");
        TxtGenStatus.Text = "📋 Public key copied.";
    }

    private void BtnCopyPrivate_Click(object sender, System.Windows.RoutedEventArgs e)
    {
        Clipboard.SetText(TxtPrivateKeyPem.Text ?? "");
        TxtGenStatus.Text = "📋 Private key copied (be careful).";
    }

    private void BtnClearPayload_Click(object sender, System.Windows.RoutedEventArgs e)
    {
        TxtCustomer.Text = "";
        TxtProduct.Text = "";
        DpExpiry.SelectedDate = null;
        TxtFeatures.Text = "";
        TxtLicenseToken.Text = "";
        TxtGenStatus.Text = "";
    }

    private void BtnGenerateLicense_Click(object sender, System.Windows.RoutedEventArgs e)
    {
        try
        {
            var privatePem = (TxtPrivateKeyPem.Text ?? "").Trim();
            if (string.IsNullOrWhiteSpace(privatePem))
                throw new InvalidOperationException("Private key PEM is required.");

            var customer = (TxtCustomer.Text ?? "").Trim();
            var product = (TxtProduct.Text ?? "").Trim();

            if (string.IsNullOrWhiteSpace(customer)) throw new InvalidOperationException("Customer Name is required.");
            if (string.IsNullOrWhiteSpace(product)) throw new InvalidOperationException("Product is required.");

            var expiryDate = DpExpiry.SelectedDate;
            if (expiryDate is null) throw new InvalidOperationException("Expiry date is required.");

            var featuresCsv = (TxtFeatures.Text ?? "").Trim();
            var features = featuresCsv
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray();

            var payload = new LicensePayload
            {
                Customer = customer,
                Product = product,
                ExpiryUtc = new DateTime(expiryDate.Value.Year, expiryDate.Value.Month, expiryDate.Value.Day, 0, 0, 0, DateTimeKind.Utc),
                Features = features,
                IssuedUtc = DateTime.UtcNow
            };

            var token = LicenseCrypto.CreateSignedLicenseToken(payload, privatePem);
            TxtLicenseToken.Text = token;

            // also place into validator side for convenience
            TxtValidateLicenseToken.Text = token;

            TxtGenStatus.Text = "✅ License generated and signed.";
        }
        catch (Exception ex)
        {
            TxtGenStatus.Text = "❌ " + ex.Message;
        }
    }

    private void BtnCopyLicense_Click(object sender, System.Windows.RoutedEventArgs e)
    {
        Clipboard.SetText(TxtLicenseToken.Text ?? "");
        TxtGenStatus.Text = "📋 License token copied.";
    }

    private void BtnPasteFromLeft_Click(object sender, System.Windows.RoutedEventArgs e)
    {
        TxtValidatePublicKeyPem.Text = TxtPublicKeyPem.Text ?? "";
        TxtValidateLicenseToken.Text = TxtLicenseToken.Text ?? "";
        TxtValStatus.Text = "↔️ Pasted from left side.";
    }

    private void BtnValidate_Click(object sender, System.Windows.RoutedEventArgs e)
    {
        try
        {
            var publicPem = (TxtValidatePublicKeyPem.Text ?? "").Trim();
            var token = (TxtValidateLicenseToken.Text ?? "").Trim();

            if (string.IsNullOrWhiteSpace(publicPem))
                throw new InvalidOperationException("Public key PEM is required.");

            if (string.IsNullOrWhiteSpace(token))
                throw new InvalidOperationException("License token is required.");

            var result = LicenseCrypto.ValidateLicenseToken(token, publicPem);

            var sb = new StringBuilder();
            sb.AppendLine($"Signature Valid: {result.SignatureValid}");
            sb.AppendLine($"Expired: {result.IsExpired}");
            sb.AppendLine();
            sb.AppendLine("Payload:");
            sb.AppendLine($"  Customer: {result.Payload?.Customer}");
            sb.AppendLine($"  Product: {result.Payload?.Product}");
            sb.AppendLine($"  IssuedUtc: {result.Payload?.IssuedUtc:O}");
            sb.AppendLine($"  ExpiryUtc: {result.Payload?.ExpiryUtc:O}");
            sb.AppendLine($"  Features: {string.Join(", ", result.Payload?.Features ?? Array.Empty<string>())}");

            TxtValidationResult.Text = sb.ToString();

            TxtValStatus.Text = result.SignatureValid && !result.IsExpired
                ? "✅ License is valid."
                : "⚠️ License is NOT valid (bad signature or expired).";
        }
        catch (Exception ex)
        {
            TxtValidationResult.Text = "";
            TxtValStatus.Text = "❌ " + ex.Message;
        }
    }
}
