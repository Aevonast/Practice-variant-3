using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using PersonalFinance.Api.Contracts;
using PersonalFinance.Api.Data;

namespace PersonalFinance.Api.Controllers;

/// <summary>Статьи расходов и их связь с категориями.</summary>
[ApiController]
[Route("api/expense-items")]
public sealed class ExpenseItemsController(FinanceDbContext db) : ControllerBase
{
	/// <summary>Показать статьи расходов.</summary>
	/// <param name="activeOnly">Вернуть только активные статьи.</param>
	/// <param name="cancellationToken">Отмена запроса.</param>
	[HttpGet]
	[ProducesResponseType<ExpenseItemResponse[]>(StatusCodes.Status200OK)]
	[ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
	public async Task<ActionResult<ExpenseItemResponse[]>> ListAsync([FromQuery] bool activeOnly, CancellationToken cancellationToken)
	{
		return await Responses(db.ExpenseItems
			.Where(item => !activeOnly || item.IsActive)
			.OrderBy(item => item.Name)
			.ThenBy(item => item.Id)).ToArrayAsync(cancellationToken);
	}

	/// <summary>Получить статью по идентификатору.</summary>
	[HttpGet("{id:int}", Name = nameof(GetExpenseItemAsync))]
	[ProducesResponseType<ExpenseItemResponse>(StatusCodes.Status200OK)]
	[ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
	public async Task<ActionResult<ExpenseItemResponse>> GetExpenseItemAsync(int id, CancellationToken cancellationToken)
	{
		ExpenseItemResponse? response = await Responses(db.ExpenseItems.Where(item => item.Id == id))
			.SingleOrDefaultAsync(cancellationToken);

		return response is null ? NotFound() : response;
	}

	/// <summary>Создать статью в существующей категории.</summary>
	[HttpPost]
	[ProducesResponseType<ExpenseItemResponse>(StatusCodes.Status201Created)]
	[ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
	public async Task<ActionResult<ExpenseItemResponse>> CreateAsync(ExpenseItemRequest request, CancellationToken cancellationToken)
	{
		await using IDbContextTransaction write = await db.Database.BeginTransactionAsync(cancellationToken);
		Category? category = await db.Categories.FindAsync([request.CategoryId], cancellationToken);
		if (category is null)
		{
			return CategoryMissing();
		}

		var item = new ExpenseItem
		{
			Name = request.Name.Trim(),
			Category = category,
			IsActive = request.IsActive!.Value
		};

		db.ExpenseItems.Add(item);
		await db.SaveChangesAsync(cancellationToken);
		await write.CommitAsync(cancellationToken);

		return CreatedAtRoute(nameof(GetExpenseItemAsync), new { id = item.Id }, ToResponse(item, category));
	}

	/// <summary>Изменить название, категорию и активность статьи.</summary>
	[HttpPut("{id:int}")]
	[ProducesResponseType<ExpenseItemResponse>(StatusCodes.Status200OK)]
	[ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
	[ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
	public async Task<ActionResult<ExpenseItemResponse>> UpdateAsync(int id, ExpenseItemRequest request, CancellationToken cancellationToken)
	{
		await using IDbContextTransaction write = await db.Database.BeginTransactionAsync(cancellationToken);
		ExpenseItem? item = await db.ExpenseItems.FindAsync([id], cancellationToken);
		if (item is null)
		{
			return NotFound();
		}

		Category? category = await db.Categories.FindAsync([request.CategoryId], cancellationToken);
		if (category is null)
		{
			return CategoryMissing();
		}

		item.Name = request.Name.Trim();
		item.Category = category;
		item.IsActive = request.IsActive!.Value;
		await db.SaveChangesAsync(cancellationToken);
		await write.CommitAsync(cancellationToken);
		return ToResponse(item, category);
	}

	/// <summary>Удалить статью, по которой нет транзакций.</summary>
	[HttpDelete("{id:int}")]
	[ProducesResponseType(StatusCodes.Status204NoContent)]
	[ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
	[ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
	public async Task<IActionResult> DeleteAsync(int id, CancellationToken cancellationToken)
	{
		await using IDbContextTransaction write = await db.Database.BeginTransactionAsync(cancellationToken);
		if (await db.Transactions.AnyAsync(entry => entry.ExpenseItemId == id, cancellationToken))
		{
			return Problem(statusCode: StatusCodes.Status409Conflict,
				title: "По статье уже есть транзакции.",
				detail: "Сделайте статью неактивной, чтобы сохранить историю и убрать её из списка выбора.");
		}

		int deleted = await db.ExpenseItems.Where(item => item.Id == id).ExecuteDeleteAsync(cancellationToken);
		await write.CommitAsync(cancellationToken);
		return deleted == 0 ? NotFound() : NoContent();
	}

	private static IQueryable<ExpenseItemResponse> Responses(IQueryable<ExpenseItem> items)
	{
		return items.Select(item => new ExpenseItemResponse(item.Id, item.Name, item.CategoryId, item.Category.Name, item.IsActive));
	}

	private static ExpenseItemResponse ToResponse(ExpenseItem item, Category category)
	{
		return new ExpenseItemResponse(item.Id, item.Name, category.Id, category.Name, item.IsActive);
	}

	private ActionResult CategoryMissing()
	{
		ModelState.AddModelError(nameof(ExpenseItemRequest.CategoryId), "Выбранная категория не найдена.");
		return ValidationProblem(ModelState);
	}
}
