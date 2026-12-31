namespace LedgerPay.Application;

public class TransferRequest
{
    public Guid FromAccountId { get; private set; } // De
    public Guid ToAccountId { get; private set; } // Para
    public decimal Amount { get; private set; }
}