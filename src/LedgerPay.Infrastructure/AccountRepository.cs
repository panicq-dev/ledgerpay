using LedgerPay.Application;
using LedgerPay.Domain;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace LedgerPay.Infrastructure;

public class AccountRepository(LedgerPayDbContext db) : IAccountRepository
{
    public async Task<bool> TryAddAsync(Account account, CancellationToken cancellationToken)
    {
        db.Accounts.Add(account);

        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return true;
        }
        // The unique index decides, so there is no gap between checking and inserting.
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation,
            ConstraintName: "IX_Accounts_Document"
        })
        {
            return false;
        }
    }

    public Task<Account?> FindAsync(Guid id, CancellationToken cancellationToken) =>
        db.Accounts.AsNoTracking().SingleOrDefaultAsync(account => account.Id == id, cancellationToken);
}
