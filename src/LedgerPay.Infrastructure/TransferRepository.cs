using LedgerPay.Application;
using LedgerPay.Domain;
using Microsoft.EntityFrameworkCore;

namespace LedgerPay.Infrastructure;

public class TransferRepository : ITransferRepository
{
    private readonly LedgerPayDbContext _db;

    public TransferRepository(LedgerPayDbContext db)
    {
        _db = db;
    }

    public async Task<Transfer?> GetByIdempotencyKeyAsync(string? idempotencyKey) 
    {
        var result = await _db.Transfers
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.IdempotencyKey == idempotencyKey);
        return result;
    }

    public async Task AddAndSaveAsync(Transfer transfer)
    {
        await _db.Transfers.AddAsync(transfer);
        await _db.SaveChangesAsync();
    }
}