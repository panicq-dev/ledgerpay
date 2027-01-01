using LedgerPay.Domain;

namespace LedgerPay.Application;

internal class DepositService(IDepositRepository deposits) : IDepositService
{
    public async Task<DepositOutcome> CreateAsync(string idempotencyKey, DepositRequest request, CancellationToken cancellationToken)
    {
        var deposit = new Deposit(idempotencyKey, request.AccountId, request.Amount);

        var existing = await deposits.FindByIdempotencyKeyAsync(deposit.IdempotencyKey, cancellationToken);

        if (existing is null)
        {
            var result = await deposits.ExecuteAsync(deposit, cancellationToken);
            if (result == DepositResult.Created) return new(result, deposit.ToResponse());
            if (result != DepositResult.DuplicateKey) return new(result);

            // Another request stored this key first: compare with what it stored.
            existing = (await deposits.FindByIdempotencyKeyAsync(deposit.IdempotencyKey, cancellationToken))!;
        }

        return existing.Matches(request.AccountId, request.Amount)
            ? new(DepositResult.Replayed, existing.ToResponse())
            : new(DepositResult.KeyConflict);
    }
}
