using LedgerPay.Domain;

namespace LedgerPay.Application;

public interface IAccountRepository
{
    /// <summary>Returns false when the document already has an account.</summary>
    Task<bool> TryAddAsync(Account account, CancellationToken cancellationToken);

    Task<Account?> FindAsync(Guid id, CancellationToken cancellationToken);
}
