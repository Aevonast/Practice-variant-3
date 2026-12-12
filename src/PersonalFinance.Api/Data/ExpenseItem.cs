namespace PersonalFinance.Api.Data;

/// <summary>Статья, по которой можно учитывать расходы.</summary>
public sealed class ExpenseItem
{
	/// <summary>Идентификатор статьи.</summary>
	public int Id { get; set; }

	/// <summary>Название статьи.</summary>
	public required string Name { get; set; }

	/// <summary>Идентификатор категории.</summary>
	public int CategoryId { get; set; }

	/// <summary>Категория статьи.</summary>
	public Category Category { get; set; } = null!;

	/// <summary>Доступна ли статья для новых транзакций.</summary>
	public bool IsActive { get; set; }
}
