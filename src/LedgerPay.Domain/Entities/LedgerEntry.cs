namespace LedgerPay.Domain;

/// <summary>An immutable movement on an account. Amount is always positive; Type gives the direction.</summary>
public class LedgerEntry
{
    public Guid Id { get; private set; }
    public Guid AccountId { get; private set; }
    public EntryType Type { get; private set; }
    public decimal Amount { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    /// <summary>The transfer that created this entry; null for deposits.</summary>
    public Guid? TransferId { get; private set; }

    private LedgerEntry() { }

    public LedgerEntry(Guid accountId, EntryType type, decimal amount, Guid? transferId = null)
    {
        ArgumentOutOfRangeException.ThrowIfEqual(accountId, Guid.Empty);
        if (!Enum.IsDefined(type))
            throw new ArgumentOutOfRangeException(nameof(type));
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(amount);
        if (decimal.Round(amount, 2) != amount)
            throw new ArgumentException("Amount cannot have more than two decimal places.", nameof(amount));

        Id = Guid.CreateVersion7();
        AccountId = accountId;
        Type = type;
        Amount = amount;
        CreatedAt = DateTimeOffset.UtcNow;
        TransferId = transferId;
    }
}
