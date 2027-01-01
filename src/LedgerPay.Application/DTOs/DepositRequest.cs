namespace LedgerPay.Application;

public record DepositRequest(Guid AccountId, decimal Amount);
