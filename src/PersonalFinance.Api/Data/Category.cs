namespace PersonalFinance.Api.Data;

/// <summary>Категория с месячным бюджетом.</summary>
public sealed class Category
{
	/// <summary>Идентификатор категории.</summary>
	public int Id { get; set; }

	/// <summary>Название категории.</summary>
	public required string Name { get; set; }

	/// <summary>Месячный бюджет в рублях.</summary>
	public decimal MonthlyBudget { get; set; }

	/// <summary>Учитывается ли категория в бюджетировании.</summary>
	public bool IsActive { get; set; }
}
