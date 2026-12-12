using System.ComponentModel.DataAnnotations;

namespace PersonalFinance.Api.Contracts;

/// <summary>Данные для создания или изменения категории.</summary>
/// <param name="Name">Название в одну строку.</param>
/// <param name="MonthlyBudget">Неотрицательный месячный бюджет в рублях с точностью до копейки.</param>
/// <param name="IsActive">Участвует ли категория в бюджетировании.</param>
public sealed record CategoryRequest(
	[Required(ErrorMessage = "Укажите название категории."), SingleLine] string Name,
	[Required(ErrorMessage = "Укажите бюджет.")]
	[KopeckAmount(ErrorMessage = "Укажите неотрицательный бюджет с точностью до копейки.")] decimal? MonthlyBudget,
	[Required(ErrorMessage = "Укажите, активна ли категория.")] bool? IsActive);

/// <summary>Категория расходов.</summary>
/// <param name="Id">Идентификатор категории.</param>
/// <param name="Name">Название категории.</param>
/// <param name="MonthlyBudget">Месячный бюджет в рублях.</param>
/// <param name="IsActive">Участвует ли категория в бюджетировании.</param>
public sealed record CategoryResponse(int Id, string Name, decimal MonthlyBudget, bool IsActive);

/// <summary>Исполнение бюджета активной категории за месяц.</summary>
/// <param name="CategoryId">Идентификатор категории.</param>
/// <param name="Name">Название категории.</param>
/// <param name="MonthlyBudget">Запланированный бюджет в рублях.</param>
/// <param name="Spent">Сумма расходов в рублях.</param>
/// <param name="Remaining">Остаток бюджета в рублях. Отрицательная сумма означает перерасход.</param>
public sealed record CategoryBudgetResponse(int CategoryId, string Name, decimal MonthlyBudget, decimal Spent, decimal Remaining);
