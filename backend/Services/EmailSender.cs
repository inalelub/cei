using Microsoft.AspNetCore.Identity.UI.Services;
using MailKit.Net.Smtp;
using MailKit;
using MimeKit;


namespace backend.Services;

public class EmailSender(ILogger<EmailSender> logger, IConfiguration configuration) : IEmailSender
{
    public async Task SendEmailAsync(string toEmail, string subject, string htmlMessage)
    {
        await Execute(subject, htmlMessage, toEmail);
    }

    // NOTE: it recommended to not use the SmtpClient class from the docs & to use MailKit. I'll need to implement the sending of emails using this in the future. See "https://learn.microsoft.com/en-us/dotnet/api/system.net.mail.smtpclient?view=net-10.0"
    private async Task Execute(string subject, string htmlMessage, string toEmail)
    {
        var email = new MimeMessage();

        email.From.Add(new MailboxAddress("No Reply [CEI]", "noreply@cei.org"));
        email.To.Add(new MailboxAddress("", toEmail));
        email.Subject = subject;

        email.Body = new TextPart("html")
        {
            Text = htmlMessage
        };

        // The user waits for this, and the default timeout is two minutes.
        await using var smtp = new SmtpClient();
        smtp.Timeout = 10_000;

        try
        {
            await smtp.ConnectAsync(configuration["Smtp:Host"] ?? "mailpit", configuration.GetValue("Smtp:Port", 1025));
            await smtp.SendAsync(email);
            await smtp.DisconnectAsync(true);

            logger.LogInformation("Email sent successfully.");
        }
        catch (Exception exception)
        {
            // Not rethrown: a failed email must not fail a registration or reveal that an address is registered. People can ask for a new email.
            // Only the type is logged, as the message can contain the address.
            logger.LogError("Sending an email failed with {ErrorType}.", exception.GetType().Name);
        }
    }

}