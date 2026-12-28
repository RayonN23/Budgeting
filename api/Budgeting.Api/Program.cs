using Budgeting.Api.Startup;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddBudgeting(builder.Configuration);

var app = builder.Build();
await app.MigrateDatabaseAsync();
app.UseBudgeting();
await app.RunAsync();
