using System.Net;
using System.Net.Mail;

namespace SwapIt.PL.Services;

public sealed class PasswordResetMailer
{
    private readonly IConfigurationSection _settings;
    private readonly ILogger<PasswordResetMailer> _logger;
    private readonly Uri? _origin;

    public PasswordResetMailer(IConfiguration configuration, ILogger<PasswordResetMailer> logger)
    {
        _settings = configuration.GetSection("PasswordResetMail");
        _logger = logger;
        if (Uri.TryCreate(_settings["PublicOrigin"], UriKind.Absolute, out var origin) &&
            origin.Scheme == Uri.UriSchemeHttps && origin.AbsolutePath == "/" &&
            origin.UserInfo.Length == 0 && origin.Query.Length == 0 && origin.Fragment.Length == 0)
            _origin = origin;
    }

    public bool IsConfigured => _origin != null && !string.IsNullOrWhiteSpace(_settings["Host"]) &&
        MailAddress.TryCreate(_settings["From"], out _) &&
        (_settings["Port"] == null || (int.TryParse(_settings["Port"], out var port) && port is >= 1 and <= 65535));

    public async Task SendAsync(string recipient, string localPath)
    {
        var link = new Uri(_origin!.GetLeftPart(UriPartial.Authority) + localPath);
        using var message = new MailMessage(_settings["From"]!, recipient)
        {
            Subject = "Reset your SwapIt password",
            Body = $"Use this link to reset your SwapIt password:\n\n{link.AbsoluteUri}\n\nIf you didn't request this, you can ignore this email."
        };
        using var client = new SmtpClient(_settings["Host"], _settings.GetValue("Port", 587))
        {
            EnableSsl = true
        };
        if (!string.IsNullOrWhiteSpace(_settings["Username"]))
            client.Credentials = new NetworkCredential(_settings["Username"], _settings["Password"]);

        try
        {
            await client.SendMailAsync(message);
        }
        catch (SmtpException ex)
        {
            _logger.LogError("Password reset email delivery failed with SMTP status {Status}.", ex.StatusCode);
        }
    }
}
