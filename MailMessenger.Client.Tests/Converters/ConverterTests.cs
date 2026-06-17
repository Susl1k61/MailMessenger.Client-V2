using System.Globalization;
using MailMessenger.Client.Converters;

namespace MailMessenger.Client.Tests.Converters;

public class ConverterTests
{
	private static readonly CultureInfo Ru = CultureInfo.GetCultureInfo("ru-RU");

	[Theory]
	[InlineData("alice", "A")]
	[InlineData("  bob  ", "B")]
	[InlineData("", "?")]
	[InlineData("   ", "?")]
	[InlineData(null, "?")]
	public void FirstLetterConverter_ReturnsExpected(object? input, string expected)
	{
		var converter = new FirstLetterConverter();

		var result = converter.Convert(input, typeof(string), null, Ru);

		Assert.Equal(expected, result);
	}

	[Theory]
	[InlineData(true, false)]
	[InlineData(false, true)]
	[InlineData(null, true)]
	public void InvertedBoolConverter_InvertsFlag(object? input, bool expected)
	{
		var converter = new InvertedBoolConverter();

		var result = converter.Convert(input, typeof(bool), null, Ru);

		Assert.Equal(expected, result);
	}

	[Theory]
	[InlineData(0, "")]
	[InlineData(-1, "")]
	[InlineData(1, "1")]
	[InlineData(42, "42")]
	[InlineData(100, "99+")]
	public void UnreadCountToTextConverter_FormatsCount(object input, string expected)
	{
		var converter = new UnreadCountToTextConverter();

		var result = converter.Convert(input, typeof(string), null, Ru);

		Assert.Equal(expected, result);
	}

	[Theory]
	[InlineData(0, false)]
	[InlineData(1, true)]
	[InlineData(5, true)]
	public void UnreadCountToVisibleConverter_ShowsBadgeOnlyWhenPositive(object input, bool expected)
	{
		var converter = new UnreadCountToVisibleConverter();

		var result = converter.Convert(input, typeof(bool), null, Ru);

		Assert.Equal(expected, result);
	}

	[Theory]
	[InlineData("hello", true)]
	[InlineData("  ", false)]
	[InlineData(null, false)]
	public void StringNotNullOrEmptyConverter_DetectsNonEmptyStrings(object? input, bool expected)
	{
		var converter = new StringNotNullOrEmptyConverter();

		var result = converter.Convert(input, typeof(bool), null, Ru);

		Assert.Equal(expected, result);
	}

	[Theory]
	[InlineData("hello", false)]
	[InlineData("  ", true)]
	[InlineData(null, true)]
	public void StringIsNullOrEmptyConverter_DetectsEmptyStrings(object? input, bool expected)
	{
		var converter = new StringIsNullOrEmptyConverter();

		var result = converter.Convert(input, typeof(bool), null, Ru);

		Assert.Equal(expected, result);
	}

	[Fact]
	public void UtcToLocalTimeConverter_FormatsUtcTime()
	{
		var converter = new UtcToLocalTimeConverter();
		var utc = new DateTime(2025, 6, 17, 9, 15, 0, DateTimeKind.Utc);
		var expected = utc.ToLocalTime().ToString("HH:mm", Ru);

		var result = converter.Convert(utc, typeof(string), null, Ru);

		Assert.Equal(expected, result);
	}

	[Fact]
	public void UtcToLocalTimeConverter_ReturnsEmpty_ForNonDateTime()
	{
		var converter = new UtcToLocalTimeConverter();

		var result = converter.Convert("not-a-date", typeof(string), null, Ru);

		Assert.Equal(string.Empty, result);
	}

	[Fact]
	public void DateTimeToChatListTimeConverter_ShowsTimeForToday()
	{
		var converter = new DateTimeToChatListTimeConverter();
		var todayUtc = DateTime.UtcNow;
		var local = todayUtc.Kind == DateTimeKind.Utc
			? todayUtc.ToLocalTime()
			: todayUtc;
		var expected = local.ToString("HH:mm", Ru);

		var result = converter.Convert(todayUtc, typeof(string), null, Ru);

		Assert.Equal(expected, result);
	}

	[Fact]
	public void DateTimeToChatListTimeConverter_ShowsYesterdayLabel()
	{
		var converter = new DateTimeToChatListTimeConverter();
		var yesterdayLocal = DateTime.Today.AddDays(-1).AddHours(14);
		var utc = DateTime.SpecifyKind(yesterdayLocal.ToUniversalTime(), DateTimeKind.Utc);

		var result = converter.Convert(utc, typeof(string), null, Ru);

		Assert.Equal("вчера", result);
	}

	[Fact]
	public void DateTimeToChatListTimeConverter_ShowsShortDate_ForOlderMessages()
	{
		var converter = new DateTimeToChatListTimeConverter();
		var oldLocal = new DateTime(2024, 3, 10, 8, 0, 0, DateTimeKind.Local);
		var utc = oldLocal.ToUniversalTime();

		var result = converter.Convert(utc, typeof(string), null, Ru);

		Assert.Equal(oldLocal.ToString("dd.MM.yy", Ru), result);
	}

	[Fact]
	public void EmailToAvatarColorConverter_ReturnsStableColorForSameEmail()
	{
		var converter = new EmailToAvatarColorConverter();

		var first = converter.Convert("user@test.ru", typeof(Color), null, Ru);
		var second = converter.Convert("user@test.ru", typeof(Color), null, Ru);

		Assert.IsType<Color>(first);
		Assert.Equal(first, second);
	}
}
