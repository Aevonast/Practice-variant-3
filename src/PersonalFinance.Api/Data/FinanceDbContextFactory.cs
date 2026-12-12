using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace PersonalFinance.Api.Data;

/// <summary>Создаёт контекст для команд миграции EF Core.</summary>
public sealed class FinanceDbContextFactory : IDesignTimeDbContextFactory<FinanceDbContext>
{
	/// <inheritdoc />
	public FinanceDbContext CreateDbContext(string[] args)
	{
		string? connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__Finance");
		if (string.IsNullOrWhiteSpace(connectionString))
		{
			Directory.CreateDirectory("App_Data");
			connectionString = "Data Source=App_Data/finance.db;Foreign Keys=True";
		}

		DbContextOptions<FinanceDbContext> options = new DbContextOptionsBuilder<FinanceDbContext>()
			.UseSqlite(connectionString).Options;

		return new FinanceDbContext(options);
	}
}
