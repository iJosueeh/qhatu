using Serilog.Core;
using Serilog.Events;

namespace Qhatu.Api.Infrastructure.Observability;

/// <summary>Política de Serilog que redacta propiedades sensibles y PII antes de emitir logs.</summary>
public sealed class SensitiveDataDestructuringPolicy : IDestructuringPolicy
{
    private static readonly HashSet<string> SensitivePropertyNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "Password",
        "NewPassword",
        "ConfirmPassword",
        "PasswordHash",
        "Token",
        "RefreshToken",
        "AccessToken",
        "OtpQrCode",
        "OtpCiphertext",
        "Authorization",
        "Cookie",
        "Set-Cookie",
        "InstitutionalEmail",
        "StudentCode",
        "FullName"
    };

    /// <inheritdoc />
    public bool TryDestructure(
        object value,
        ILogEventPropertyValueFactory propertyValueFactory,
        out LogEventPropertyValue result)
    {
        var type = value.GetType();
        if (type.IsPrimitive || value is string || value is Guid || value is DateTimeOffset)
        {
            result = null!;
            return false;
        }

        var properties = type.GetProperties();
        if (!properties.Any(p => SensitivePropertyNames.Contains(p.Name)))
        {
            result = null!;
            return false;
        }

        var logProperties = new List<LogEventProperty>(properties.Length);
        foreach (var prop in properties)
        {
            if (!prop.CanRead)
            {
                continue;
            }

            if (SensitivePropertyNames.Contains(prop.Name))
            {
                logProperties.Add(new LogEventProperty(prop.Name, new ScalarValue("[REDACTED]")));
            }
            else
            {
                var propValue = prop.GetValue(value);
                logProperties.Add(new LogEventProperty(
                    prop.Name,
                    propertyValueFactory.CreatePropertyValue(propValue, destructureObjects: true)));
            }
        }

        result = new StructureValue(logProperties, type.Name);
        return true;
    }
}
