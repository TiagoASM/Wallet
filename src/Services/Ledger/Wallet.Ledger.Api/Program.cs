using Wallet.Ledger.Infrastructure;
using Wallet.Web;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();

builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();
builder.Services.AddEndpoints(typeof(Program).Assembly);
builder.Services.AddInfrastructure(
    builder.Configuration.GetConnectionString("wallet-db")
        ?? throw new InvalidOperationException("Connection string 'wallet-db' is missing."));

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseExceptionHandler();
app.UseHttpsRedirection();

app.MapDefaultEndpoints();
app.MapEndpoints();

app.Run();
