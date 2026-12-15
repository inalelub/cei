using System.Net;

namespace backend.Services;

/// <summary>Builds the emails that carry a link back to the website.</summary>
public static class EmailLinks
{
    /// <summary>The address of a website page, with the email and token the page needs: {baseUrl}/{path}?email=…&amp;token=…</summary>
    public static string PageLink(string baseUrl, string path, string email, string token) => $"{baseUrl.TrimEnd('/')}/{path}?email={Uri.EscapeDataString(email)}&token={Uri.EscapeDataString(token)}";

    /// <summary>The body of the confirmation email: a clickable link, plus the plain address in case the link does not work.</summary>
    public static string ConfirmationEmail(string baseUrl, string email, string token)
    {
        var link = WebUtility.HtmlEncode(PageLink(baseUrl, "confirm-email", email, token));

        return $"""
            <p>Please confirm your email address by clicking the link below. The link works for 15 minutes.</p>
            <p><a href="{link}" target="_blank">Confirm my email</a></p>
            <p>If the link does not open, copy this address into your browser:<br>{link}</p>
            """;
    }

    /// <summary>The body of the password reset email: a clickable link, plus the plain address in case the link does not work.</summary>
    public static string PasswordResetEmail(string baseUrl, string email, string token)
    {
        var link = WebUtility.HtmlEncode(PageLink(baseUrl, "reset-password", email, token));

        return $"""
            <p>We received a request to reset your password. Click the link below to choose a new one. The link works for 15 minutes.</p>
            <p><a href="{link}" target="_blank">Reset my password</a></p>
            <p>If the link does not open, copy this address into your browser:<br>{link}</p>
            <p>If you did not ask for this, you can ignore this email.</p>
            """;
    }

    /// <summary>
    /// The body of the email sent when someone registers with an address that already has an account.
    /// Registration answers the same way for new and existing emails, so this email is how the owner finds out.
    /// </summary>
    public static string AccountExistsEmail(string baseUrl)
    {
        var root = baseUrl.TrimEnd('/');
        var login = WebUtility.HtmlEncode($"{root}/login");
        var forgotPassword = WebUtility.HtmlEncode($"{root}/forgot-password");

        return $"""
            <p>Someone tried to register with this email address, but you already have an account.</p>
            <p><a href="{login}" target="_blank">Sign in</a></p>
            <p>Forgot your password? <a href="{forgotPassword}" target="_blank">Reset it</a>.</p>
            <p>If this was not you, you can ignore this email. Your account has not changed.</p>
            """;
    }
}
