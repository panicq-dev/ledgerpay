using LedgerPay.Domain;

namespace LedgerPay.Application;

internal static class DepositMappings
{
    public static DepositResponse ToResponse(this Deposit deposit) =>
        new(deposit.Id, deposit.AccountId, deposit.Amount, deposit.BalanceAfter, deposit.CreatedAt);
}
