namespace LedgerPay.Application;

public enum TransferResult
{
    Created,           
    AccountNotFound,   
    AccountInactive,
    InsufficientFunds, 
    DuplicateKey,     
    KeyConflict       
}