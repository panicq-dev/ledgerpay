namespace LedgerPay.Domain;

public record TransferCompleted(Guid TransferId, Guid FromAccountId, Guid ToAccountId, decimal Amount);