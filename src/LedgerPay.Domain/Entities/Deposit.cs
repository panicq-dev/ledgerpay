namespace LedgerPay.Domain;

/// <summary>Money entering the system: the record of one deposit and the credit it created.</summary>
public class Deposit
{
    public const decimal MaxAmount = 1_000_000m;

    public Guid Id { get; private set; }
    public string IdempotencyKey { get; private set; } = null!;
    public Guid AccountId { get; private set; }
    public decimal Amount { get; private set; }
    public Guid LedgerEntryId { get; private set; }
    public decimal BalanceAfter { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    private Deposit() { }

    public Deposit(string idempotencyKey, Guid accountId, decimal amount)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(idempotencyKey);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(idempotencyKey.Length, 100, nameof(idempotencyKey));
        ArgumentOutOfRangeException.ThrowIfEqual(accountId, Guid.Empty);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(amount);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(amount, MaxAmount);
        if (decimal.Round(amount, 2) != amount)
            throw new ArgumentException("Amount cannot have more than two decimal places.", nameof(amount));

        Id = Guid.CreateVersion7();
        IdempotencyKey = idempotencyKey.Trim();
        AccountId = accountId;
        Amount = amount;
        CreatedAt = DateTimeOffset.UtcNow;
    }

    /// <summary>Creates the credit for this deposit and remembers the resulting balance.</summary>
    public LedgerEntry Apply(decimal currentBalance)
    {
        var entry = new LedgerEntry(AccountId, EntryType.Credit, Amount);
        LedgerEntryId = entry.Id;
        BalanceAfter = currentBalance + Amount;
        return entry;
    }

    public bool Matches(Guid accountId, decimal amount) => AccountId == accountId && Amount == amount;
}
