using System.Net.Http.Headers;
using System.Net.Mail;
using Microsoft.Extensions.Options;
using Qhatu.Api.Domain.Exceptions;
using Qhatu.Api.Options;

namespace Qhatu.Api.Infrastructure.Email;

/// <summary>Seam de envío de correos transaccionales (verificación `@utp.edu.pe` y recuperación).</summary>
public interface IEmailSender
{
    /// <summary>Envía un correo transaccional de verificación institucional.</summary>
    Task SendEmailVerificationAsync(string toEmail, string verificationToken, CancellationToken ct);

    /// <summary>Envía un correo transaccional de restablecimiento de contraseña.</summary>
    Task SendPasswordResetAsync(string toEmail, string resetToken, CancellationToken ct);
}

/// <summary>Adaptador de desarrollo local que registra el envío sin exponer tokens en producción.</summary>
public sealed class ConsoleEmailSender(ILogger<ConsoleEmailSender> logger) : IEmailSender
{
    /// <inheritdoc />
    public Task SendEmailVerificationAsync(string toEmail, string verificationToken, CancellationToken ct)
    {
        logger.LogInformation("[DEV EMAIL] Verification email queued for domain {Domain}. TokenLength={Length}",
            toEmail[(toEmail.IndexOf('@') + 1)..], verificationToken.Length);
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task SendPasswordResetAsync(string toEmail, string resetToken, CancellationToken ct)
    {
        logger.LogInformation("[DEV EMAIL] Password reset email queued for domain {Domain}. TokenLength={Length}",
            toEmail[(toEmail.IndexOf('@') + 1)..], resetToken.Length);
        return Task.CompletedTask;
    }
}

/// <summary>Adaptador HTTPS para Resend API (TLS 1.3, sin SMTP plano).</summary>
public sealed class ResendEmailSender(
    HttpClient httpClient,
    IOptions<EmailOptions> options) : IEmailSender
{
    private readonly EmailOptions _options = options.Value;

    /// <inheritdoc />
    public Task SendEmailVerificationAsync(string toEmail, string verificationToken, CancellationToken ct) =>
        SendAsync(
            toEmail,
            "Verifica tu cuenta institucional en Qhatu",
            $"<p>Tu código de verificación institucional es: <strong>{verificationToken}</strong></p>",
            ct);

    /// <inheritdoc />
    public Task SendPasswordResetAsync(string toEmail, string resetToken, CancellationToken ct) =>
        SendAsync(
            toEmail,
            "Restablece tu contraseña en Qhatu",
            $"<p>Usa este código para restablecer tu contraseña: <strong>{resetToken}</strong></p>",
            ct);

    private async Task SendAsync(string toEmail, string subject, string html, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(_options.ResendApiKey))
        {
            throw new ExternalServiceException("EMAIL_PROVIDER_MISCONFIGURED", "La API key de Resend no está configurada.");
        }

        using var request = new HttpRequestMessage(HttpMethod.Post, "https://api.resend.com/emails");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _options.ResendApiKey);
        request.Content = JsonContent.Create(new
        {
            from = $"{_options.FromName} <{_options.FromEmail}>",
            to = new[] { toEmail },
            subject,
            html
        });

        using var response = await httpClient.SendAsync(request, ct);
        if (!response.IsSuccessStatusCode)
        {
            throw new ExternalServiceException("EMAIL_DELIVERY_FAILED", "No se pudo enviar el correo transaccional.");
        }
    }
}

/// <summary>Adaptador SMTP plano para pruebas locales con Mailpit.</summary>
public sealed class MailpitEmailSender(IOptions<EmailOptions> options) : IEmailSender
{
    private readonly EmailOptions _options = options.Value;

    /// <inheritdoc />
    public Task SendEmailVerificationAsync(string toEmail, string verificationToken, CancellationToken ct) =>
        SendAsync(
            toEmail,
            "Verifica tu cuenta institucional en Qhatu",
            $"<p>Tu código de verificación institucional es: <strong>{verificationToken}</strong></p>",
            ct);

    /// <inheritdoc />
    public Task SendPasswordResetAsync(string toEmail, string resetToken, CancellationToken ct) =>
        SendAsync(
            toEmail,
            "Restablece tu contraseña en Qhatu",
            $"<p>Usa este código para restablecer tu contraseña: <strong>{resetToken}</strong></p>",
            ct);

    private async Task SendAsync(string toEmail, string subject, string html, CancellationToken ct)
    {
        using var client = new SmtpClient(_options.SmtpHost, _options.SmtpPort)
        {
            EnableSsl = false,
            UseDefaultCredentials = false,
            DeliveryMethod = SmtpDeliveryMethod.Network
        };

        using var message = new MailMessage
        {
            From = new MailAddress(_options.FromEmail, _options.FromName),
            Subject = subject,
            Body = html,
            IsBodyHtml = true
        };
        message.To.Add(toEmail);

        await client.SendMailAsync(message, ct);
    }
}
