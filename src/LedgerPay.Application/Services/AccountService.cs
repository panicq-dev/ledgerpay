using LedgerPay.Domain;

namespace LedgerPay.Application;

public class AccountService(IAccountRepository accounts)
{
    /// <summary>Returns null when the document already has an account.</summary>
    public async Task<AccountResponse?> CreateAsync(CreateAccountRequest request, CancellationToken cancellationToken)
    {
        var account = new Account(request.HolderName, request.Document);

        return await accounts.TryAddAsync(account, cancellationToken) ? AccountResponse.From(account) : null;
    }

    public async Task<AccountResponse?> FindAsync(Guid id, CancellationToken cancellationToken)
    {
        var account = await accounts.FindAsync(id, cancellationToken);

        return account is null ? null : AccountResponse.From(account);
    }

    public async Task<BalanceResponse?> GetBalanceAsync(Guid id, CancellationToken cancellationToken)
    {
        var balance = await accounts.GetBalanceAsync(id, cancellationToken);

        return balance is null ? null : new BalanceResponse(id, balance.Value);
    }
}
