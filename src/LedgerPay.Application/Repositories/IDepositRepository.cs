using LedgerPay.Domain;

namespace LedgerPay.Application;

public interface IDepositRepository
{
    Task<Deposit?> FindByIdempotencyKeyAsync(string idempotencyKey, CancellationToken cancellationToken);

    /// <summary>Credits the account and stores the deposit in one database transaction.</summary>
    Task<DepositResult> ExecuteAsync(Deposit deposit, CancellationToken cancellationToken);
}
