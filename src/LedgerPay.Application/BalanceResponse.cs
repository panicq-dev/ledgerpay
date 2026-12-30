namespace LedgerPay.Application;

public record BalanceResponse(Guid AccountId, decimal Balance);
