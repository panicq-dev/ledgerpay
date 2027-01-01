namespace LedgerPay.Domain;

public class Account
{
    public const int HolderNameMaxLength = 120;

    public Guid Id { get; private set; }
    public string HolderName { get; private set; } = null!;
    public string Document { get; private set; } = null!;
    public DateTimeOffset CreatedAt { get; private set; }
    public bool IsActive { get; private set; } = true;

    private Account() { }

    public Account(string holderName, string document)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(holderName);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(holderName.Trim().Length, HolderNameMaxLength, nameof(holderName));
        if (!Cpf.IsValid(document))
            throw new ArgumentException("Document must be a valid CPF.", nameof(document));

        Id = Guid.CreateVersion7();
        HolderName = holderName.Trim();
        Document = Cpf.Normalize(document);
        CreatedAt = DateTimeOffset.UtcNow;
    }

    /// <summary>An inactive account cannot send or receive money.</summary>
    public void Deactivate() => IsActive = false;
}
