namespace LedgerPay.Application;

public enum DepositResult
{
    Created,
    Replayed,
    AccountNotFound,
    AccountInactive,
    DuplicateKey,
    KeyConflict
}
