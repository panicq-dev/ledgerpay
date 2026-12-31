using LedgerPay.Application;
using LedgerPay.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("LedgerPay")
    ?? throw new InvalidOperationException("Connection string 'LedgerPay' is not configured. See the README.");

builder.Services.AddInfrastructure(connectionString);
builder.Services.AddScoped<AccountService>();
builder.Services.AddScoped<TransferService>();
builder.Services.AddControllers();
builder.Services.AddProblemDetails();
builder.Services.AddSwaggerGen();

var app = builder.Build();

// Turn unhandled exceptions and empty error responses into ProblemDetails.
app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.MapControllers();

app.Run();
