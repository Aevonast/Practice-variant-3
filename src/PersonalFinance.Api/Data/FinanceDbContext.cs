using Microsoft.EntityFrameworkCore;

namespace PersonalFinance.Api.Data;

/// <summary>Хранит категории, статьи и транзакции в SQLite.</summary>
public sealed class FinanceDbContext(DbContextOptions<FinanceDbContext> options) : DbContext(options)
{
	/// <summary>Категории расходов.</summary>
	public DbSet<Category> Categories => Set<Category>();

	/// <summary>Статьи расходов.</summary>
	public DbSet<ExpenseItem> ExpenseItems => Set<ExpenseItem>();

	/// <summary>Транзакции.</summary>
	public DbSet<ExpenseTransaction> Transactions => Set<ExpenseTransaction>();

	/// <inheritdoc />
	protected override void OnModelCreating(ModelBuilder modelBuilder)
	{
		modelBuilder.Entity<ExpenseItem>()
			.HasOne(item => item.Category)
			.WithMany()
			.HasForeignKey(item => item.CategoryId)
			.OnDelete(DeleteBehavior.Restrict);

		modelBuilder.Entity<ExpenseTransaction>()
			.HasOne(entry => entry.ExpenseItem)
			.WithMany()
			.HasForeignKey(entry => entry.ExpenseItemId)
			.OnDelete(DeleteBehavior.Restrict);

		modelBuilder.Entity<ExpenseTransaction>()
			.HasIndex(entry => entry.Date);

		modelBuilder.Entity<ExpenseTransaction>()
			.ToTable(table => table.HasCheckConstraint(
				"CK_Transactions_Amount",
				$"AmountKopecks BETWEEN 1 AND {Money.DailyLimitKopecks}"));
	}
}
