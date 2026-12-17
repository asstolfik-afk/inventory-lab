using Api03;
using Infrastructure02.Data;
using Infrastructure02.Repository;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
var databasePath = Path.GetFullPath(
    builder.Configuration["Database:Path"] ?? "App_Data/inventory.db",
    builder.Environment.ContentRootPath);
Directory.CreateDirectory(Path.GetDirectoryName(databasePath)!);
var connectionString = new SqliteConnectionStringBuilder
{
    DataSource = databasePath,
    ForeignKeys = true,
    DefaultTimeout = 10,
}.ConnectionString;

builder.Services.AddDbContext<StockContext>(options => options.UseSqlite(connectionString));
builder.Services.AddScoped<IngredientRepository>();
builder.Services.AddScoped<RecipeRepository>();
builder.Services.AddScoped<WriteOffRepository>();
builder.Services.AddExceptionHandler<ApiExceptionHandler>();
builder.Services.AddProblemDetails();
builder.Services.AddControllers();

var app = builder.Build();
await using (var scope = app.Services.CreateAsyncScope())
    await scope.ServiceProvider.GetRequiredService<StockContext>().Database.MigrateAsync();

app.UseExceptionHandler();
app.MapControllers();
await app.RunAsync();
