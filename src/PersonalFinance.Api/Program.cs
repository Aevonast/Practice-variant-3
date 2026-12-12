using System.Reflection;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using PersonalFinance.Api.Data;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);
string? connectionString = builder.Configuration.GetConnectionString("Finance");

if (string.IsNullOrWhiteSpace(connectionString))
{
	string dataDirectory = Path.Combine(builder.Environment.ContentRootPath, "App_Data");
	Directory.CreateDirectory(dataDirectory);
	connectionString = new SqliteConnectionStringBuilder
	{
		DataSource = Path.Combine(dataDirectory, "finance.db"),
		ForeignKeys = true
	}.ToString();
}

builder.Services.AddDbContext<FinanceDbContext>(options => options.UseSqlite(connectionString));
builder.Services.AddControllers();
builder.Services.AddProblemDetails();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
	options.SwaggerDoc("v1", new()
	{
		Title = "Личный бюджет",
		Version = "v1",
		Description = "Категории, статьи расходов, операции и месячные бюджеты. Суммы указаны в рублях."
	});

	string xmlFile = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
	options.IncludeXmlComments(Path.Combine(AppContext.BaseDirectory, xmlFile), includeControllerXmlComments: true);
});

WebApplication app = builder.Build();

await using (AsyncServiceScope scope = app.Services.CreateAsyncScope())
{
	FinanceDbContext db = scope.ServiceProvider.GetRequiredService<FinanceDbContext>();
	await db.Database.MigrateAsync();
}

app.UseExceptionHandler();
app.UseDefaultFiles();
app.UseStaticFiles();
app.UseSwagger();
app.UseSwaggerUI(options => options.DocumentTitle = "Личный бюджет — Swagger");
app.MapControllers();

await app.RunAsync();
