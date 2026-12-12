using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using PersonalFinance.Api.Contracts;
using PersonalFinance.Api.Data;

namespace PersonalFinance.Api.Controllers;

/// <summary>Учёт транзакций и итог расходов за день.</summary>
[ApiController]
[Route("api/transactions")]
public sealed class TransactionsController(FinanceDbContext db) : ControllerBase
{
	/// <summary>Показать расходы за всё время, день или месяц.</summary>
	/// <param name="date">Дата в формате ГГГГ-ММ-ДД. Используйте один фильтр.</param>
	/// <param name="month">Месяц в формате ГГГГ-ММ. Используйте один фильтр.</param>
	/// <param name="cancellationToken">Отмена запроса.</param>
	[HttpGet]
	[ProducesResponseType<TransactionResponse[]>(StatusCodes.Status200OK)]
	[ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
	public async Task<ActionResult<TransactionResponse[]>> ListAsync(
		[FromQuery] DateOnly? date,
		[FromQuery] string? month,
		CancellationToken cancellationToken)
	{
		if (date.HasValue && month is not null)
		{
			ModelState.AddModelError(nameof(month), "Укажите только день или только месяц.");
			return ValidationProblem(ModelState);
		}

		IQueryable<ExpenseTransaction> entries = db.Transactions;

		if (date.HasValue)
		{
			entries = entries.Where(entry => entry.Date == date.Value);
		}

		if (month is not null)
		{
			if (!MonthPeriod.TryParse(month, out MonthPeriod period))
			{
				ModelState.AddModelError(nameof(month), MonthPeriod.FormatError);
				return ValidationProblem(ModelState);
			}

			entries = entries.Where(entry => entry.Date >= period.FirstDay && entry.Date <= period.LastDay);
		}

		return await Responses(entries.OrderByDescending(entry => entry.Date).ThenByDescending(entry => entry.Id))
			.ToArrayAsync(cancellationToken);
	}

	/// <summary>Получить транзакцию по идентификатору.</summary>
	[HttpGet("{id:int}", Name = nameof(GetTransactionAsync))]
	[ProducesResponseType<TransactionResponse>(StatusCodes.Status200OK)]
	[ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
	public async Task<ActionResult<TransactionResponse>> GetTransactionAsync(int id, CancellationToken cancellationToken)
	{
		TransactionResponse? response = await Responses(db.Transactions.Where(entry => entry.Id == id))
			.SingleOrDefaultAsync(cancellationToken);

		return response is null ? NotFound() : response;
	}

	/// <summary>Добавить расход по активной статье в пределах дневного лимита.</summary>
	[HttpPost]
	[ProducesResponseType<TransactionResponse>(StatusCodes.Status201Created)]
	[ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
	[ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
	public async Task<ActionResult<TransactionResponse>> CreateAsync(TransactionRequest request, CancellationToken cancellationToken)
	{
		await using IDbContextTransaction write = await db.Database.BeginTransactionAsync(cancellationToken);
		ExpenseItem? item = await db.ExpenseItems.FindAsync([request.ExpenseItemId], cancellationToken);
		if (item is null)
		{
			return ExpenseItemMissing();
		}

		if (!item.IsActive)
		{
			return InactiveExpenseItem();
		}

		DateOnly date = request.Date!.Value;
		decimal amount = request.Amount!.Value;
		if (!await FitsDailyLimitAsync(date, amount, null, cancellationToken))
		{
			return DailyLimitExceeded();
		}

		var entry = new ExpenseTransaction
		{
			Date = date,
			AmountKopecks = Money.ToKopecks(amount),
			Comment = request.Comment?.Trim() ?? string.Empty,
			ExpenseItem = item
		};

		db.Transactions.Add(entry);
		await db.SaveChangesAsync(cancellationToken);
		TransactionResponse response = await ResponseAsync(entry.Id, cancellationToken);
		await write.CommitAsync(cancellationToken);

		return CreatedAtRoute(nameof(GetTransactionAsync), new { id = entry.Id }, response);
	}

	/// <summary>Изменить расход. Статью можно сменить, только если текущая и новая статьи активны.</summary>
	[HttpPut("{id:int}")]
	[ProducesResponseType<TransactionResponse>(StatusCodes.Status200OK)]
	[ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
	[ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
	[ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
	public async Task<ActionResult<TransactionResponse>> UpdateAsync(int id, TransactionRequest request, CancellationToken cancellationToken)
	{
		await using IDbContextTransaction write = await db.Database.BeginTransactionAsync(cancellationToken);
		ExpenseTransaction? entry = await db.Transactions.Include(entry => entry.ExpenseItem)
			.SingleOrDefaultAsync(entry => entry.Id == id, cancellationToken);

		if (entry is null)
		{
			return NotFound();
		}

		if (entry.ExpenseItemId != request.ExpenseItemId)
		{
			if (!entry.ExpenseItem.IsActive)
			{
				return Problem(statusCode: StatusCodes.Status409Conflict,
					title: "Статью этой транзакции нельзя изменить.",
					detail: "Текущая статья неактивна. Можно изменить дату, сумму и комментарий.");
			}

			ExpenseItem? item = await db.ExpenseItems.FindAsync([request.ExpenseItemId], cancellationToken);
			if (item is null)
			{
				return ExpenseItemMissing();
			}

			if (!item.IsActive)
			{
				return InactiveExpenseItem();
			}

			entry.ExpenseItem = item;
		}

		DateOnly date = request.Date!.Value;
		decimal amount = request.Amount!.Value;
		if (!await FitsDailyLimitAsync(date, amount, entry.Id, cancellationToken))
		{
			return DailyLimitExceeded();
		}

		entry.Date = date;
		entry.AmountKopecks = Money.ToKopecks(amount);
		entry.Comment = request.Comment?.Trim() ?? string.Empty;
		await db.SaveChangesAsync(cancellationToken);
		TransactionResponse response = await ResponseAsync(id, cancellationToken);
		await write.CommitAsync(cancellationToken);
		return response;
	}

	/// <summary>Удалить транзакцию.</summary>
	[HttpDelete("{id:int}")]
	[ProducesResponseType(StatusCodes.Status204NoContent)]
	[ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
	public async Task<IActionResult> DeleteAsync(int id, CancellationToken cancellationToken)
	{
		int deleted = await db.Transactions.Where(entry => entry.Id == id).ExecuteDeleteAsync(cancellationToken);
		return deleted == 0 ? NotFound() : NoContent();
	}

	/// <summary>Показать сумму расходов и цвет стикера за выбранный день.</summary>
	/// <param name="date">Дата в формате ГГГГ-ММ-ДД.</param>
	/// <param name="cancellationToken">Отмена запроса.</param>
	[HttpGet("daily-summary")]
	[ProducesResponseType<DailySummaryResponse>(StatusCodes.Status200OK)]
	[ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
	public async Task<ActionResult<DailySummaryResponse>> DailySummaryAsync(
		[FromQuery, Required] DateOnly? date,
		CancellationToken cancellationToken)
	{
		DateOnly selectedDate = date!.Value;
		long totalKopecks = await db.Transactions.Where(entry => entry.Date == selectedDate)
			.SumAsync(entry => entry.AmountKopecks, cancellationToken);

		decimal total = Money.ToRubles(totalKopecks);
		string badge = total switch
		{
			< 500 => "green",
			<= 2_000 => "yellow",
			_ => "red"
		};

		return new DailySummaryResponse(selectedDate, total, badge);
	}

	private async Task<bool> FitsDailyLimitAsync(DateOnly date, decimal amount, int? excludedId, CancellationToken cancellationToken)
	{
		if (amount > Money.DailyLimitRubles)
		{
			return false;
		}

		// Проверка и запись выполняются внутри одной транзакции SQLite.
		long recordedKopecks = await db.Transactions
			.Where(entry => entry.Date == date && entry.Id != excludedId)
			.SumAsync(entry => entry.AmountKopecks, cancellationToken);

		return Money.ToKopecks(amount) <= Money.DailyLimitKopecks - recordedKopecks;
	}

	private Task<TransactionResponse> ResponseAsync(int id, CancellationToken cancellationToken)
	{
		return Responses(db.Transactions.Where(entry => entry.Id == id)).SingleAsync(cancellationToken);
	}

	private static IQueryable<TransactionResponse> Responses(IQueryable<ExpenseTransaction> entries)
	{
		return entries.Select(entry => new TransactionResponse(
			entry.Id,
			entry.Date,
			entry.AmountKopecks / (decimal)Money.KopecksPerRuble,
			entry.Comment,
			entry.ExpenseItemId,
			entry.ExpenseItem.Name,
			entry.ExpenseItem.IsActive,
			entry.ExpenseItem.CategoryId,
			entry.ExpenseItem.Category.Name));
	}

	private ActionResult ExpenseItemMissing()
	{
		ModelState.AddModelError(nameof(TransactionRequest.ExpenseItemId), "Выбранная статья не найдена.");
		return ValidationProblem(ModelState);
	}

	private ObjectResult InactiveExpenseItem()
	{
		return Problem(statusCode: StatusCodes.Status409Conflict, title: "Выбранная статья неактивна.");
	}

	private ObjectResult DailyLimitExceeded()
	{
		return Problem(statusCode: StatusCodes.Status409Conflict,
			title: "Превышен дневной лимит расходов.",
			detail: "Общая сумма транзакций за одну дату не может превышать 1 000 000 ₽.");
	}
}
