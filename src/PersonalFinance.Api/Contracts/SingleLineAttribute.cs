using System.Buffers;
using System.ComponentModel.DataAnnotations;

namespace PersonalFinance.Api.Contracts;

[AttributeUsage(AttributeTargets.Parameter | AttributeTargets.Property)]
internal sealed class SingleLineAttribute() : ValidationAttribute("Текст должен занимать одну строку.")
{
	private static readonly SearchValues<char> s_lineBreaks = SearchValues.Create("\r\n\u0085\u2028\u2029");

	/// <inheritdoc />
	public override bool IsValid(object? value)
	{
		return value is null || (value is string text && !text.AsSpan().ContainsAny(s_lineBreaks));
	}
}
