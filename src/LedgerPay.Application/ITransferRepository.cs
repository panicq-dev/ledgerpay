using LedgerPay.Domain;

namespace LedgerPay.Application;

public interface ITransferRepository
{
    public Task<Transfer?> GetByIdempotencyKeyAsync(string idempotencyKey);
    public Task AddAndSaveAsync(Transfer transfer);
}