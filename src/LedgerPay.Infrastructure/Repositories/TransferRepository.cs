using LedgerPay.Application;
using LedgerPay.Domain;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace LedgerPay.Infrastructure;

internal class TransferRepository : ITransferRepository
{
    private readonly LedgerPayDbContext _db;
    private readonly IAccountRepository _accountsRepository;

    public TransferRepository(LedgerPayDbContext db, IAccountRepository accountsRepository)
    {
        _db = db;
        _accountsRepository = accountsRepository;
    }

    public async Task<Transfer?> GetByIdempotencyKeyAsync(string idempotencyKey, CancellationToken ct) 
    {
        var result = await _db.Transfers
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.IdempotencyKey == idempotencyKey, ct);
        return result;
    }
    
    public async Task<TransferResult> ExecuteAsync(Transfer transfer, CancellationToken ct)
    {
        await using var transaction = await _db.Database.BeginTransactionAsync(ct);
        
        var from = await _db.Accounts
            .FromSql($"""SELECT * FROM "Accounts" WHERE "Id" = {transfer.FromAccountId} FOR NO KEY UPDATE""")
            .AsNoTracking()
            .ToListAsync(ct);
        
        
        // Tratamento de duplicidade
        if (await _db.Transfers.AnyAsync(t => t.IdempotencyKey == transfer.IdempotencyKey, ct))
            return TransferResult.DuplicateKey;
        
        // Tratando conta não encontrada ou inativa.
        var toIsActive = await _db.Accounts
            .Where(a => a.Id == transfer.ToAccountId)
            .Select(a => (bool?)a.IsActive)
            .SingleOrDefaultAsync(ct);

        if (from.Count == 0 || toIsActive is null)
            return TransferResult.AccountNotFound;

        if (!from[0].IsActive || toIsActive == false)
            return TransferResult.AccountInactive;

        // Verificando se há saldo suficiente.
        var balance = await _accountsRepository.GetBalanceAsync(transfer.FromAccountId, ct);
        if (balance < transfer.Amount)
        {
            // Sair sem Commit faz o await using dar rollback.
            return TransferResult.InsufficientFunds;
        }
        
        _db.Transfers.Add(transfer);
        _db.LedgerEntries.AddRange(
            new LedgerEntry(transfer.FromAccountId, EntryType.Debit, transfer.Amount, transfer.Id),
            new LedgerEntry(transfer.ToAccountId, EntryType.Credit, transfer.Amount, transfer.Id));
        _db.OutboxMessages.Add(OutboxMessages.From(transfer));

         try
         {
             await _db.SaveChangesAsync(ct);
             await transaction.CommitAsync(CancellationToken.None);
             return TransferResult.Created;
         }
         catch (DbUpdateException e) when (e.InnerException is PostgresException
                                           {
                                               SqlState: PostgresErrorCodes.UniqueViolation,
                                               ConstraintName: "IX_Transfers_IdempotencyKey"
                                           })
         {
             return TransferResult.DuplicateKey;
         }
    }
}
