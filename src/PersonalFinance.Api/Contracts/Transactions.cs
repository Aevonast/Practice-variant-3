using System.ComponentModel.DataAnnotations;

namespace PersonalFinance.Api.Contracts;

/// <summary>Данные для записи или изменения расхода.</summary>
/// <param name="Date">Дата без времени в формате ГГГГ-ММ-ДД.</param>
/// <param name="Amount">Положительная сумма в рублях с точностью до копейки.</param>
/// <param name="Comment">Необязательный комментарий в одну строку.</param>
/// <param name="ExpenseItemId">Статья расхода. Для неактивной статьи оставьте прежний идентификатор при редактировании.</param>
public sealed record TransactionRequest(
	[Required(ErrorMessage = "Укажите дату расхода.")] DateOnly? Date,
	[Required(ErrorMessage = "Укажите сумму.")]
	[KopeckAmount(positive: true, ErrorMessage = "Укажите положительную сумму с точностью до копейки.")] decimal? Amount,
	[SingleLine] string? Comment,
	[Range(1, int.MaxValue, ErrorMessage = "Выберите статью расхода.")] int ExpenseItemId);

/// <summary>Расход со статьёй и категорией.</summary>
/// <param name="Id">Идентификатор транзакции.</param>
/// <param name="Date">Дата расхода.</param>
/// <param name="Amount">Сумма в рублях.</param>
/// <param name="Comment">Комментарий.</param>
/// <param name="ExpenseItemId">Идентификатор статьи.</param>
/// <param name="ExpenseItemName">Название статьи.</param>
/// <param name="ExpenseItemIsActive">Можно ли изменить статью транзакции.</param>
/// <param name="CategoryId">Идентификатор категории.</param>
/// <param name="CategoryName">Название категории.</param>
public sealed record TransactionResponse(
	int Id,
	DateOnly Date,
	decimal Amount,
	string Comment,
	int ExpenseItemId,
	string ExpenseItemName,
	bool ExpenseItemIsActive,
	int CategoryId,
	string CategoryName);

/// <summary>Итог расходов за день.</summary>
/// <param name="Date">Дата расходов.</param>
/// <param name="Total">Сумма в рублях.</param>
/// <param name="Badge">Код green для суммы меньше 500 ₽, yellow для суммы от 500 до 2 000 ₽ включительно, red для суммы свыше 2 000 ₽.</param>
public sealed record DailySummaryResponse(DateOnly Date, decimal Total, string Badge);
