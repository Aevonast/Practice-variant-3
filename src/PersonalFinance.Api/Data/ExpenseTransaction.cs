namespace PersonalFinance.Api.Data;

/// <summary>Фактический расход.</summary>
public sealed class ExpenseTransaction
{
	/// <summary>Идентификатор транзакции.</summary>
	public int Id { get; set; }

	/// <summary>Дата расхода.</summary>
	public DateOnly Date { get; set; }

	/// <summary>Точная сумма в копейках.</summary>
	public long AmountKopecks { get; set; }

	/// <summary>Комментарий к транзакции.</summary>
	public required string Comment { get; set; }

	/// <summary>Идентификатор статьи расхода.</summary>
	public int ExpenseItemId { get; set; }

	/// <summary>Статья расхода.</summary>
	public ExpenseItem ExpenseItem { get; set; } = null!;
}
