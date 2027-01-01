namespace LedgerPay.Application;

public interface IDepositService
{
    Task<DepositOutcome> CreateAsync(string idempotencyKey, DepositRequest request, CancellationToken cancellationToken);
}
