using System.Text.Json;

namespace LedgerPay.Domain;

public class OutboxMessages
{
    public Guid Id { get; set; }
    public long Sequence { get; set; }
    public string Type { get; private set; } = null!;
    public string Key { get; private set; } = null!;
    public string Payload { get; private set; } = null!;
    public DateTimeOffset OccurredAt { get; private set; }
    public DateTimeOffset? ProcessedAt { get; private set; }
    public int Attempts { get; private set; }
    public string? LastError { get; private set; }
    
    private OutboxMessages () {}

    public static OutboxMessages From(Transfer transfer) => new()
        {
            Id = Guid.CreateVersion7(),
            Type = "transfer.completed",
            Key = transfer.FromAccountId.ToString(),
            OccurredAt = DateTimeOffset.UtcNow,
            Payload = JsonSerializer.Serialize(new TransferCompleted(transfer.Id,
                transfer.FromAccountId,
                transfer.ToAccountId,
                transfer.Amount))
        };
    
    public void MarkProcessed() => ProcessedAt = DateTimeOffset.UtcNow;

    public void MarkFailed(string error)
    {
        Attempts++;
        LastError = error;
    }
}