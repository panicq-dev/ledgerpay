namespace LedgerPay.Application;

/// <summary>Balance is the account balance right after this deposit.</summary>
public record DepositResponse(Guid Id, Guid AccountId, decimal Amount, decimal Balance, DateTimeOffset CreatedAt);
