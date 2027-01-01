namespace LedgerPay.Application;
 
 public class TransferResponse
 {
     public Guid Id { get; init; }
     public Guid FromAccountId { get; init; }
     public Guid ToAccountId { get; init; }
     public decimal Amount { get; init; }
     public DateTimeOffset CreatedAt { get; init; }
 }