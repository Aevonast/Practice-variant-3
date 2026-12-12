using System.ComponentModel.DataAnnotations;

namespace PersonalFinance.Api.Contracts;

[AttributeUsage(AttributeTargets.Parameter | AttributeTargets.Property)]
internal sealed class KopeckAmountAttribute(bool positive = false) : ValidationAttribute
{
	/// <inheritdoc />
	public override bool IsValid(object? value)
	{
		return value is null || (value is decimal amount
			&& amount >= 0
			&& (!positive || amount > 0)
			&& amount == decimal.Round(amount, 2));
	}
}
