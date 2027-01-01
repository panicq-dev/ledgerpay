using Microsoft.Extensions.DependencyInjection;

namespace LedgerPay.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services) =>
        services
            .AddScoped<IAccountService, AccountService>()
            .AddScoped<ITransferService, TransferService>()
            .AddScoped<IDepositService, DepositService>();
}
