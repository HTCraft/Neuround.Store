using Neuround.Store.Api.Configuration;
using MailKit.Security;
using MailKit.Net.Smtp;
using Microsoft.Extensions.Options;
using MimeKit;

namespace Neuround.Store.Api.Services;

public class MailtrapEmailSender : IEmailSender
{
    private readonly EmailOptions _options;

    public MailtrapEmailSender(IOptions<EmailOptions> options)
    {
        _options = options.Value;
    }

    public async Task SendAsync(
        string toEmail,
        string subject,
        string textBody,
        string? htmlBody = null,
        CancellationToken cancellationToken = default)
    {
        var message = new MimeMessage();

        message.From.Add(
            MailboxAddress.Parse(_options.FromEmail));

        message.To.Add(
            MailboxAddress.Parse(toEmail));

        message.Subject = subject;

        var bodyBuilder = new BodyBuilder
        {
            TextBody = textBody,
            HtmlBody = htmlBody
        };

        message.Body = bodyBuilder.ToMessageBody();

        using var smtpClient = new SmtpClient();

        await smtpClient.ConnectAsync(
            _options.SmtpHost,
            _options.SmtpPort,
            SecureSocketOptions.StartTls,
            cancellationToken);

        try
        {
            await smtpClient.AuthenticateAsync(
                _options.SmtpUser,
                _options.SmtpPassword,
                cancellationToken);

            await smtpClient.SendAsync(
                message,
                cancellationToken);
        }
        finally
        {
            if (smtpClient.IsConnected)
            {
                await smtpClient.DisconnectAsync(
                    true,
                    cancellationToken);
            }
        }
    }
}