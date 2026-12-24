using Ledger.Api;

var builder = WebApplication.CreateBuilder(args);
builder.WebHost.ConfigureKestrel(options => options.Limits.MaxRequestBodySize = 16 * 1024);
builder.Services.AddLedgerModule(builder.Configuration);

var app = builder.Build();
app.UseExceptionHandler();
app.MapLedgerEndpoints();

await app.Services.InitializeLedgerModuleAsync();
await app.RunAsync();
