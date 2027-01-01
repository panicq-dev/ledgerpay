using LedgerPay.Application;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace LedgerPay.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, string connectionString) =>
        services
                
            .AddDbContext<LedgerPayDbContext>(options => options.UseNpgsql(connectionString))
            .AddScoped<IAccountRepository, AccountRepository>()
            .AddScoped<ITransferRepository, TransferRepository>()
            .AddScoped<IDepositRepository, DepositRepository>()
            .AddHostedService<OutboxMessagePublisher>();
}
