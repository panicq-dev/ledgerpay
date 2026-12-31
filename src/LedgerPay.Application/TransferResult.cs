namespace LedgerPay.Application;

public enum TransferResult
{
    Created,           
    AccountNotFound,   
    InsufficientFunds, 
    DuplicateKey,     
    KeyConflict       
}