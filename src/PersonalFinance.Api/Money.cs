namespace PersonalFinance.Api;

internal static class Money
{
	internal const int KopecksPerRuble = 100;
	internal const int DailyLimitRubles = 1_000_000;
	internal const long DailyLimitKopecks = (long)DailyLimitRubles * KopecksPerRuble;

	internal static long ToKopecks(decimal rubles) => (long)(rubles * KopecksPerRuble);

	internal static decimal ToRubles(long kopecks) => kopecks / (decimal)KopecksPerRuble;
}
