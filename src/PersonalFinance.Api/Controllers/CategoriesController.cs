using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using PersonalFinance.Api.Contracts;
using PersonalFinance.Api.Data;

namespace PersonalFinance.Api.Controllers;

/// <summary>Справочник категорий и исполнение месячного бюджета.</summary>
[ApiController]
[Route("api/categories")]
public sealed class CategoriesController(FinanceDbContext db) : ControllerBase
{
	/// <summary>Показать все категории, включая неактивные.</summary>
	[HttpGet]
	[ProducesResponseType<CategoryResponse[]>(StatusCodes.Status200OK)]
	public async Task<ActionResult<CategoryResponse[]>> ListAsync(CancellationToken cancellationToken)
	{
		return await Responses(db.Categories.OrderBy(category => category.Name).ThenBy(category => category.Id))
			.ToArrayAsync(cancellationToken);
	}

	/// <summary>Получить категорию по идентификатору.</summary>
	[HttpGet("{id:int}", Name = nameof(GetCategoryAsync))]
	[ProducesResponseType<CategoryResponse>(StatusCodes.Status200OK)]
	[ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
	public async Task<ActionResult<CategoryResponse>> GetCategoryAsync(int id, CancellationToken cancellationToken)
	{
		CategoryResponse? response = await Responses(db.Categories.Where(category => category.Id == id))
			.SingleOrDefaultAsync(cancellationToken);

		return response is null ? NotFound() : response;
	}

	/// <summary>Создать категорию расходов.</summary>
	[HttpPost]
	[ProducesResponseType<CategoryResponse>(StatusCodes.Status201Created)]
	[ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
	public async Task<ActionResult<CategoryResponse>> CreateAsync(CategoryRequest request, CancellationToken cancellationToken)
	{
		var category = new Category
		{
			Name = request.Name.Trim(),
			MonthlyBudget = request.MonthlyBudget!.Value,
			IsActive = request.IsActive!.Value
		};

		db.Categories.Add(category);
		await db.SaveChangesAsync(cancellationToken);

		var response = new CategoryResponse(category.Id, category.Name, category.MonthlyBudget, category.IsActive);
		return CreatedAtRoute(nameof(GetCategoryAsync), new { id = category.Id }, response);
	}

	/// <summary>Изменить название, бюджет и активность категории.</summary>
	[HttpPut("{id:int}")]
	[ProducesResponseType<CategoryResponse>(StatusCodes.Status200OK)]
	[ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
	[ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
	public async Task<ActionResult<CategoryResponse>> UpdateAsync(int id, CategoryRequest request, CancellationToken cancellationToken)
	{
		string name = request.Name.Trim();
		decimal budget = request.MonthlyBudget!.Value;
		bool isActive = request.IsActive!.Value;
		int updated = await db.Categories.Where(category => category.Id == id)
			.ExecuteUpdateAsync(setters => setters
				.SetProperty(category => category.Name, name)
				.SetProperty(category => category.MonthlyBudget, budget)
				.SetProperty(category => category.IsActive, isActive), cancellationToken);

		return updated == 0 ? NotFound() : new CategoryResponse(id, name, budget, isActive);
	}

	/// <summary>Удалить категорию, у которой нет статей.</summary>
	[HttpDelete("{id:int}")]
	[ProducesResponseType(StatusCodes.Status204NoContent)]
	[ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
	[ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
	public async Task<IActionResult> DeleteAsync(int id, CancellationToken cancellationToken)
	{
		await using IDbContextTransaction write = await db.Database.BeginTransactionAsync(cancellationToken);
		if (await db.ExpenseItems.AnyAsync(item => item.CategoryId == id, cancellationToken))
		{
			return Problem(statusCode: StatusCodes.Status409Conflict,
				title: "К категории привязаны статьи расходов.",
				detail: "Перенесите статьи в другую категорию или сделайте текущую категорию неактивной.");
		}

		int deleted = await db.Categories.Where(category => category.Id == id).ExecuteDeleteAsync(cancellationToken);
		await write.CommitAsync(cancellationToken);
		return deleted == 0 ? NotFound() : NoContent();
	}

	/// <summary>Показать бюджет, расходы и остаток по активным категориям за месяц.</summary>
	/// <param name="month">Месяц в формате ГГГГ-ММ.</param>
	/// <param name="cancellationToken">Отмена запроса.</param>
	[HttpGet("monthly-summary")]
	[ProducesResponseType<CategoryBudgetResponse[]>(StatusCodes.Status200OK)]
	[ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
	public async Task<ActionResult<CategoryBudgetResponse[]>> MonthlySummaryAsync(
		[FromQuery, Required] string? month,
		CancellationToken cancellationToken)
	{
		if (!MonthPeriod.TryParse(month, out MonthPeriod period))
		{
			ModelState.AddModelError(nameof(month), MonthPeriod.FormatError);
			return ValidationProblem(ModelState);
		}

		var budgets = await db.Categories.Where(category => category.IsActive)
			.OrderBy(category => category.Name)
			.ThenBy(category => category.Id)
			.Select(category => new
			{
				category.Id,
				category.Name,
				category.MonthlyBudget,
				SpentKopecks = db.Transactions
					.Where(entry => entry.ExpenseItem.CategoryId == category.Id
						&& entry.Date >= period.FirstDay
						&& entry.Date <= period.LastDay)
					.Sum(entry => entry.AmountKopecks)
			}).ToArrayAsync(cancellationToken);

		return budgets.Select(category =>
		{
			decimal spent = Money.ToRubles(category.SpentKopecks);
			return new CategoryBudgetResponse(category.Id, category.Name, category.MonthlyBudget, spent, category.MonthlyBudget - spent);
		}).ToArray();
	}

	private static IQueryable<CategoryResponse> Responses(IQueryable<Category> categories)
	{
		return categories.Select(category => new CategoryResponse(
			category.Id,
			category.Name,
			category.MonthlyBudget,
			category.IsActive));
	}
}
