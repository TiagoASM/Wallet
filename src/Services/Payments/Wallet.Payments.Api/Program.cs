using Wallet.Payments.Application.Transfers.CreateTransfer;
using Wallet.Payments.Infrastructure;
using Wallet.Web;
using Wallet.Web.Idempotency;
using Wallet.Web.Identity;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();

builder.Services.AddOpenApi();
builder.Services.AddApiJson();
builder.Services.AddProblemDetails();
builder.Services.AddEndpoints(typeof(Program).Assembly);
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddHeaderCurrentUser(); // TEMPORARY until Keycloak (CLAUDE.md section 3.2)
builder.Services.AddHandlers(typeof(CreateTransferCommand).Assembly);
builder.Services.AddInfrastructure(
    builder.Configuration.GetConnectionString("wallet-db")
        ?? throw new InvalidOperationException("Connection string 'wallet-db' is missing."));
builder.Services.AddOutboxPublishing();
builder.Services.AddEventConsumers();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseApiExceptionHandler();
app.UseHttpsRedirection();
app.UseIdempotency();

app.MapDefaultEndpoints();
app.MapEndpoints();

app.Run();
