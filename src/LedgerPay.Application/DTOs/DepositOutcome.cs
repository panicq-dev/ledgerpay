namespace LedgerPay.Application;

/// <summary>Deposit is only filled for Created and Replayed.</summary>
public record DepositOutcome(DepositResult Result, DepositResponse? Deposit = null);
