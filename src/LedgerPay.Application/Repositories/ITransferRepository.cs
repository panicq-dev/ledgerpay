using LedgerPay.Domain;

namespace LedgerPay.Application;

public interface ITransferRepository
{
    public Task<Transfer?> GetByIdempotencyKeyAsync(string idempotencyKey, CancellationToken ct);
    public Task<TransferResult> ExecuteAsync(Transfer transfer, CancellationToken ct);
}