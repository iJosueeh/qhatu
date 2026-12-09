using Qhatu.Api.Domain.Exceptions;

namespace Qhatu.Api.Domain.ValueObjects;

/// <summary>Value Object monetario en soles (numeric(10,2), >= 0).</summary>
public readonly record struct Money
{
    /// <summary>Valor decimal redondeado a 2 decimales.</summary>
    public decimal Amount { get; }

    /// <summary>Crea un monto validando no negatividad y precisión de 2 decimales.</summary>
    public Money(decimal amount)
    {
        if (amount < 0m)
        {
            throw new ValidationDomainException("INVALID_MONEY_AMOUNT", "El monto monetario no puede ser negativo.");
        }

        if (amount > 99_999_999.99m)
        {
            throw new ValidationDomainException("INVALID_MONEY_AMOUNT", "El monto excede el límite permitido.");
        }

        Amount = decimal.Round(amount, 2, MidpointRounding.AwayFromZero);
    }

    /// <summary>Crea un monto estrictamente positivo (> 0) para precios y totales.</summary>
    public static Money Positive(decimal amount)
    {
        if (amount <= 0m)
        {
            throw new ValidationDomainException("INVALID_MONEY_AMOUNT", "El monto debe ser mayor a cero.");
        }

        return new Money(amount);
    }

    /// <summary>Multiplica el monto por una cantidad entera positiva.</summary>
    public Money Multiply(int quantity)
    {
        if (quantity <= 0)
        {
            throw new ValidationDomainException("INVALID_QUANTITY", "La cantidad debe ser mayor a cero.");
        }

        return new Money(Amount * quantity);
    }

    /// <summary>Suma dos montos monetarios.</summary>
    public static Money operator +(Money left, Money right) => new(left.Amount + right.Amount);

    /// <inheritdoc />
    public override string ToString() => Amount.ToString("F2");
}
