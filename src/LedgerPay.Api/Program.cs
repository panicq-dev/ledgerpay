using LedgerPay.Application;
using LedgerPay.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("LedgerPay")
    ?? throw new InvalidOperationException("Connection string 'LedgerPay' is not configured. See the README.");

builder.Services.AddInfrastructure(connectionString);
builder.Services.AddScoped<AccountService>();
builder.Services.AddControllers();

var app = builder.Build();

app.MapControllers();

app.Run();
