using System.ComponentModel.DataAnnotations;

namespace Qhatu.Api.Options;

/// <summary>Configuración del proveedor de correo electrónico transaccional.</summary>
public sealed class EmailOptions
{
    /// <summary>Nombre de la sección en configuración.</summary>
    public const string SectionName = "Email";

    /// <summary>Proveedor activo (`Console`, `Mailpit` o `Resend`).</summary>
    [Required, RegularExpression("^(Console|Mailpit|Resend)$")]
    public string Provider { get; init; } = "Console";

    /// <summary>API Key de Resend (obligatoria cuando Provider es `Resend`).</summary>
    public string? ResendApiKey { get; init; }

    /// <summary>Dirección remitente.</summary>
    [Required, EmailAddress]
    public string FromEmail { get; init; } = "no-reply@qhatu.pe";

    /// <summary>Nombre visible del remitente.</summary>
    [Required]
    public string FromName { get; init; } = "Qhatu";

    /// <summary>Host SMTP para desarrollo local (ej. `localhost` o `mailpit`).</summary>
    [Required]
    public string SmtpHost { get; init; } = "localhost";

    /// <summary>Puerto SMTP para desarrollo local (default `1025`).</summary>
    [Range(1, 65535)]
    public int SmtpPort { get; init; } = 1025;
}
