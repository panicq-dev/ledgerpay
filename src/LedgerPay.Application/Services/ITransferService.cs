namespace LedgerPay.Application;

public interface ITransferService
{
    Task<TransferResult> CreateAsync(string idempotencyKey, TransferRequest request, CancellationToken ct);
}
