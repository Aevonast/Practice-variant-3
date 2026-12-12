using System.Globalization;

namespace PersonalFinance.Api;

internal readonly record struct MonthPeriod(DateOnly FirstDay, DateOnly LastDay)
{
	internal const string FormatError = "Укажите месяц в формате ГГГГ-ММ.";

	internal static bool TryParse(string? value, out MonthPeriod period)
	{
		if (DateOnly.TryParseExact($"{value}-01", "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateOnly firstDay))
		{
			int dayCount = DateTime.DaysInMonth(firstDay.Year, firstDay.Month);
			period = new MonthPeriod(firstDay, new DateOnly(firstDay.Year, firstDay.Month, dayCount));
			return true;
		}

		period = default;
		return false;
	}
}
