namespace LedgerPay.Application;

public interface IAccountService
{
    /// <summary>Returns null when the document already has an account.</summary>
    Task<AccountResponse?> CreateAsync(CreateAccountRequest request, CancellationToken cancellationToken);

    Task<AccountResponse?> FindAsync(Guid id, CancellationToken cancellationToken);

    Task<BalanceResponse?> GetBalanceAsync(Guid id, CancellationToken cancellationToken);
}
