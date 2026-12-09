using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Qhatu.Api.Domain.ValueObjects;

namespace Qhatu.Api.Infrastructure.Data.ValueConverters;

/// <summary>Conversores EF Core para los Value Objects de dominio.</summary>
public static class QhatuValueConverters
{
    /// <summary>Conversor de <see cref="Money"/> a decimal (`numeric(10,2)`).</summary>
    public sealed class MoneyConverter()
        : ValueConverter<Money, decimal>(v => v.Amount, v => new Money(v));

    /// <summary>Conversor de <see cref="InstitutionalEmail"/> a string.</summary>
    public sealed class InstitutionalEmailConverter()
        : ValueConverter<InstitutionalEmail, string>(v => v.Value, v => new InstitutionalEmail(v));

    /// <summary>Conversor de <see cref="StudentCode"/> a string.</summary>
    public sealed class StudentCodeConverter()
        : ValueConverter<StudentCode, string>(v => v.Value, v => new StudentCode(v));

    /// <summary>Conversor de <see cref="R2ObjectKey"/> a string.</summary>
    public sealed class R2ObjectKeyConverter()
        : ValueConverter<R2ObjectKey, string>(v => v.Value, v => new R2ObjectKey(v));
}
