using Confluent.Kafka;
using LedgerPay.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace LedgerPay.Infrastructure;

public class OutboxMessagePublisher : BackgroundService
{
    private readonly IServiceScopeFactory _scopes;
    private readonly IConfiguration _config;
    private readonly ILogger<OutboxMessagePublisher> _logger;
    private const int BatchSize = 100;
    private const string Topic = "transfer";

    public OutboxMessagePublisher(
        IServiceScopeFactory scopes,
        IConfiguration config,
        ILogger<OutboxMessagePublisher> logger)
    {
        _scopes = scopes;
        _config = config;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        var producerConfig = new ProducerConfig
        {
            BootstrapServers = _config["Kafka:BootstrapServers"],
            Acks = Acks.All,
            EnableIdempotence = true
        };

        using var producer = new ProducerBuilder<string, string>(producerConfig).Build();
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(5));

        try
        {
            while (await timer.WaitForNextTickAsync(ct))
            {
                try
                {
                    using var scope = _scopes.CreateScope();
                    var db = scope.ServiceProvider.GetRequiredService<LedgerPayDbContext>();

                    var transfers = await db.OutboxMessages
                        .Where(o => o.ProcessedAt == null)
                        .OrderBy(o => o.Sequence)
                        .Take(BatchSize)
                        .ToListAsync(ct);

                    foreach (var t in transfers)
                    {
                        var message = new Message<string, string>
                        {
                            Key = t.Key,
                            Value = t.Payload
                        };

                        try
                        {
                            var kafkaResult = await producer.ProduceAsync(Topic, message, ct);
                            t.MarkProcessed();
                            await db.SaveChangesAsync(CancellationToken.None);

                            _logger.LogInformation(
                                "{OutboxId} has published in {Topic} topic. Partition: {Partition} | Offset: {Offset}",
                                t.Id, kafkaResult.Topic, kafkaResult.Partition.Value, kafkaResult.Offset.Value);
                        }
                        catch (ProduceException<string, string> ex)
                        {
                            _logger.LogError(ex, "Failed to publish: {error}", ex.Error.Reason);
                            t.MarkFailed(ex.Error.Reason);
                            await db.SaveChangesAsync(CancellationToken.None);
                            break;
                        }
                    }
                }
                catch (Exception ex) when (!ct.IsCancellationRequested)
                {
                    _logger.LogError(ex, "Unexpected error, will retry");
                }
            }
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            _logger.LogInformation("Shutdown due to cancellation token");
        }
        finally
        {
            producer.Flush(TimeSpan.FromSeconds(10));
        }
    }
}