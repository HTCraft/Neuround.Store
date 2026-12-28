using Neuround.Store.Api.Services;

namespace Neuround.Store.Tests.Unit;

public class FakeEmailSender : IEmailSender
{
    public List<SentEmail> SentEmails { get; } = new();

    public bool ShouldFail { get; set; }

    public Task SendAsync(
        string toEmail,
        string subject,
        string textBody,
        string? htmlBody = null,
        CancellationToken cancellationToken = default)
    {
        if (ShouldFail)
        {
            throw new InvalidOperationException(
                "Simulated SMTP failure.");
        }

        SentEmails.Add(new SentEmail(
            toEmail,
            subject,
            textBody,
            htmlBody));

        return Task.CompletedTask;
    }
}

public record SentEmail(
    string ToEmail,
    string Subject,
    string TextBody,
    string? HtmlBody);