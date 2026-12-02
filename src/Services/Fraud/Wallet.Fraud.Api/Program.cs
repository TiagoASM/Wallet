using Wallet.Fraud.Application.Decisions.EvaluateTransfer;
using Wallet.Fraud.Infrastructure;
using Wallet.Web;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();

builder.Services.AddOpenApi();
builder.Services.AddApiJson();
builder.Services.AddProblemDetails();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddHandlers(typeof(EvaluateTransferCommand).Assembly);
builder.Services.AddInfrastructure(
    builder.Configuration.GetConnectionString("wallet-db")
        ?? throw new InvalidOperationException("Connection string 'wallet-db' is missing."));
builder.Services.AddFraudPolicy();
builder.Services.AddRiskCounters();
builder.Services.AddOutboxPublishing();
builder.Services.AddEventConsumers();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseApiExceptionHandler();
app.UseHttpsRedirection();

app.MapDefaultEndpoints();

app.Run();
