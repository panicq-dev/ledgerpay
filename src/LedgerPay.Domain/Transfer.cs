namespace LedgerPay.Domain;

public class Transfer
{
    public Guid Id { get; private set; }
    public string? IdempotencyKey { get; private set; } = null!;
    public Guid FromAccountId { get; private set; } // De
    public Guid ToAccountId { get; private set; } // Para
    public decimal Amount { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    
    private Transfer() { }

    public Transfer(string? idempotencyKey, Guid fromAccountId, Guid toAccountId, decimal amount)
    {
        // Nulo, vazio ou espaços.
        ArgumentException.ThrowIfNullOrWhiteSpace(idempotencyKey);

        // Chaves maiores que 100 caracteres
        if (idempotencyKey.Length > 100)
        {
            throw new ArgumentException("Idempotency key cannot exceed 100 characters.", nameof(idempotencyKey));
        }

        // Guid vazio.
        if (fromAccountId == Guid.Empty)
        {
            throw new ArgumentException("Source account ID cannot be empty.", nameof(fromAccountId));
        }

        if (toAccountId == Guid.Empty)
        {
            throw new ArgumentException("Destination account ID cannot be empty.", nameof(toAccountId));
        }

        // Transferência para mesma conta
        if (fromAccountId == toAccountId)
        {
            throw new ArgumentException("Source and destination accounts must be different.", nameof(toAccountId));
        }

        // Valor negativo OU igual a zero (0.00)
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(amount);

        // Mais de duas casas decimais
        if (decimal.Round(amount, 2) != amount)
        {
            throw new ArgumentException("Amount cannot have more than two decimal places.", nameof(amount));
        }

        Id = Guid.CreateVersion7();
        IdempotencyKey = idempotencyKey.Trim(); 
        FromAccountId = fromAccountId;
        ToAccountId = toAccountId;
        Amount = amount;
        CreatedAt = DateTimeOffset.UtcNow;
    }


    // Comparação.
    public bool Matches(Guid fromAccountId, Guid toAccountId, decimal amount) =>
            FromAccountId == fromAccountId && ToAccountId == toAccountId && Amount == amount;
    
}

