namespace LedgerPay.Application;

public class TransferService
{
    public void Create(string? idempotencyKey, TransferRequest request)
    {
        
    }
    
    public void Process(string? idempotencyKey, TransferRequest request)
    {
        Create(idempotencyKey, request);
    }
}