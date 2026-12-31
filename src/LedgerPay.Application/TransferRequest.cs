namespace LedgerPay.Application;

public class TransferRequest
{
    public Guid FromAccountId { get; init; } // De
    public Guid ToAccountId { get; init; } // Para
    public decimal Amount { get; init; }
}