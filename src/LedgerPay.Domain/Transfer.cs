namespace LedgerPay.Domain;

public class Transfer
{
    public Guid Id { get; private set; }
    public string IdempotencyKey { get; private set; } = null!;
    public Guid FromAccountId { get; private set; } // De
    public Guid ToAccountId { get; private set; } // Para
    public decimal Amount { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    
    private Transfer() { }

    public Transfer(string idempotencyKey, Guid fromAccountId, Guid toAccountId, decimal amount)
    {
        // Se número negativo.
        ArgumentOutOfRangeException.ThrowIfNegative(amount);

        // Se a transferência tiver mais que duas casas decimais.
        if (decimal.Round(amount, 2) != amount)
        {
            throw new ArgumentException("Amount cannot have more than two decimal places", nameof(amount));
        }
        // Se a origem e destino tiverem o mesmo id.
        if (fromAccountId == toAccountId)
        {
            throw new ArgumentException("Source and destination must be different.");
        }

        // Atribuição de campos.
        Id = Guid.CreateVersion7();
        IdempotencyKey = idempotencyKey;
        FromAccountId = fromAccountId;
        ToAccountId = toAccountId;
        Amount = amount;
        CreatedAt = DateTimeOffset.UtcNow;
    }

    // Comparação.
    public bool Matches(Guid fromAccountId, Guid toAccountId, decimal amount) =>
            FromAccountId == fromAccountId && ToAccountId == toAccountId && Amount == amount;
    
}

