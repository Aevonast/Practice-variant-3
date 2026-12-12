using System.ComponentModel.DataAnnotations;

namespace PersonalFinance.Api.Contracts;

/// <summary>Данные для создания или изменения статьи.</summary>
/// <param name="Name">Название в одну строку.</param>
/// <param name="CategoryId">Идентификатор существующей категории.</param>
/// <param name="IsActive">Можно ли выбрать статью при добавлении расхода.</param>
public sealed record ExpenseItemRequest(
	[Required(ErrorMessage = "Укажите название статьи."), SingleLine] string Name,
	[Range(1, int.MaxValue, ErrorMessage = "Выберите категорию.")] int CategoryId,
	[Required(ErrorMessage = "Укажите, активна ли статья.")] bool? IsActive);

/// <summary>Статья расхода с текущей категорией.</summary>
/// <param name="Id">Идентификатор статьи.</param>
/// <param name="Name">Название статьи.</param>
/// <param name="CategoryId">Идентификатор категории.</param>
/// <param name="CategoryName">Название категории.</param>
/// <param name="IsActive">Можно ли выбрать статью при добавлении расхода.</param>
public sealed record ExpenseItemResponse(int Id, string Name, int CategoryId, string CategoryName, bool IsActive);
