using LedgerPay.Application;
using LedgerPay.Domain;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace LedgerPay.Infrastructure;

internal class DepositRepository(LedgerPayDbContext db, IAccountRepository accounts) : IDepositRepository
{
    public Task<Deposit?> FindByIdempotencyKeyAsync(string idempotencyKey, CancellationToken cancellationToken) =>
        db.Deposits.AsNoTracking().SingleOrDefaultAsync(d => d.IdempotencyKey == idempotencyKey, cancellationToken);

    public async Task<DepositResult> ExecuteAsync(Deposit deposit, CancellationToken cancellationToken)
    {
        // Leaving without Commit rolls everything back.
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        // Same row lock transfers take on the source account, so the balance read below stays in order.
        var locked = await db.Accounts
            .FromSql($"""SELECT * FROM "Accounts" WHERE "Id" = {deposit.AccountId} FOR NO KEY UPDATE""")
            .AsNoTracking()
            .ToListAsync(cancellationToken);

        // Checked before the account, so a retry of a stored deposit is still recognized.
        if (await db.Deposits.AnyAsync(d => d.IdempotencyKey == deposit.IdempotencyKey, cancellationToken))
            return DepositResult.DuplicateKey;

        if (locked.Count == 0)
            return DepositResult.AccountNotFound;

        if (!locked[0].IsActive)
            return DepositResult.AccountInactive;

        var balance = await accounts.GetBalanceAsync(deposit.AccountId, cancellationToken);

        db.LedgerEntries.Add(deposit.Apply(balance!.Value));
        db.Deposits.Add(deposit);

        try
        {
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(CancellationToken.None);
            return DepositResult.Created;
        }
        // Same key on two different accounts: the locks differ, so the unique index decides.
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation,
            ConstraintName: "IX_Deposits_IdempotencyKey"
        })
        {
            return DepositResult.DuplicateKey;
        }
    }
}
