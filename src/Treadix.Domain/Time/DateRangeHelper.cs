namespace Treadix.Domain.Time;

/// <summary>
/// Yarı-açık UTC zaman aralığı: [FromUtcInclusive, ToUtcExclusive).
/// Gün, ay ve yıl sınırlarındaki kayıtların eksik veya çift hesaplanmasını engeller.
/// </summary>
public readonly record struct UtcDateRange(DateTimeOffset FromUtcInclusive, DateTimeOffset ToUtcExclusive)
{
    public bool Contains(DateTimeOffset instant) =>
        instant >= FromUtcInclusive && instant < ToUtcExclusive;
}

/// <summary>
/// Yerel takvim tarihleri ile UTC DateTimeOffset aralıkları arasında güvenli ve saat diliminden bağımsız dönüşüm sağlar.
/// Sabit UTC+3 varsayımı yapmaz; verilen TimeZoneInfo (varsayılan TimeZoneInfo.Local) ofsetini dinamik hesaplar.
/// </summary>
public static class DateRangeHelper
{
    /// <summary>
    /// Verilen yerel başlangıç ve bitiş tarihlerini (her ikisi dahil) kapsayan yarı-açık UTC aralığını döndürür:
    /// [startDate 00:00:00 (yerel) -> UTC, (endDate + 1 gün) 00:00:00 (yerel) -> UTC).
    /// </summary>
    public static UtcDateRange ToUtcRange(DateTime startDate, DateTime endDate, TimeZoneInfo? timeZone = null)
    {
        var startDay = startDate.Date;
        var endDay = endDate.Date;

        if (startDay > endDay)
            throw new ArgumentException("Başlangıç tarihi bitiş tarihinden sonra olamaz.", nameof(startDate));

        var tz = timeZone ?? TimeZoneInfo.Local;
        var fromUtc = LocalMidnightToUtc(startDay, tz);
        var toUtcExclusive = LocalMidnightToUtc(endDay.AddDays(1), tz);
        return new UtcDateRange(fromUtc, toUtcExclusive);
    }

    public static UtcDateRange ToUtcRange(DateOnly startDate, DateOnly endDate, TimeZoneInfo? timeZone = null) =>
        ToUtcRange(startDate.ToDateTime(TimeOnly.MinValue), endDate.ToDateTime(TimeOnly.MinValue), timeZone);

    /// <summary>
    /// Referans anın belirtilen saat dilimindeki tam gün aralığını döndürür.
    /// </summary>
    public static UtcDateRange GetLocalDayRange(DateTimeOffset referenceUtc, TimeZoneInfo? timeZone = null)
    {
        var tz = timeZone ?? TimeZoneInfo.Local;
        var localDate = TimeZoneInfo.ConvertTime(referenceUtc, tz).Date;
        return ToUtcRange(localDate, localDate, tz);
    }

    /// <summary>
    /// Referans gün dahil geriye doğru belirtilen gün sayısını kapsayan yerel takvim aralığını döndürür.
    /// </summary>
    public static UtcDateRange GetLocalRollingDaysRange(DateTimeOffset referenceUtc, int daysInclusive, TimeZoneInfo? timeZone = null)
    {
        if (daysInclusive <= 0)
            throw new ArgumentOutOfRangeException(nameof(daysInclusive), "Gün sayısı 0'dan büyük olmalıdır.");

        var tz = timeZone ?? TimeZoneInfo.Local;
        var localToday = TimeZoneInfo.ConvertTime(referenceUtc, tz).Date;
        var localStart = localToday.AddDays(-(daysInclusive - 1));
        return ToUtcRange(localStart, localToday, tz);
    }

    /// <summary>
    /// Referans anın içinde bulunduğu yerel takvim ayının tam aralığını [ayın 1'i, sonraki ayın 1'i) döndürür.
    /// </summary>
    public static UtcDateRange GetLocalMonthRange(DateTimeOffset referenceUtc, TimeZoneInfo? timeZone = null)
    {
        var tz = timeZone ?? TimeZoneInfo.Local;
        var localDate = TimeZoneInfo.ConvertTime(referenceUtc, tz).Date;
        var monthStart = new DateTime(localDate.Year, localDate.Month, 1);
        var nextMonthStart = monthStart.AddMonths(1);
        return new UtcDateRange(LocalMidnightToUtc(monthStart, tz), LocalMidnightToUtc(nextMonthStart, tz));
    }

    /// <summary>
    /// Referans anın bir önceki yerel takvim ayının tam aralığını döndürür.
    /// </summary>
    public static UtcDateRange GetPreviousLocalMonthRange(DateTimeOffset referenceUtc, TimeZoneInfo? timeZone = null)
    {
        var tz = timeZone ?? TimeZoneInfo.Local;
        var localDate = TimeZoneInfo.ConvertTime(referenceUtc, tz).Date;
        var currentMonthStart = new DateTime(localDate.Year, localDate.Month, 1);
        var prevMonthStart = currentMonthStart.AddMonths(-1);
        return new UtcDateRange(LocalMidnightToUtc(prevMonthStart, tz), LocalMidnightToUtc(currentMonthStart, tz));
    }

    /// <summary>
    /// Referans anın içinde bulunduğu yerel takvim yılının tam aralığını [1 Ocak, sonraki yıl 1 Ocak) döndürür.
    /// </summary>
    public static UtcDateRange GetLocalYearRange(DateTimeOffset referenceUtc, TimeZoneInfo? timeZone = null)
    {
        var tz = timeZone ?? TimeZoneInfo.Local;
        var localDate = TimeZoneInfo.ConvertTime(referenceUtc, tz).Date;
        var yearStart = new DateTime(localDate.Year, 1, 1);
        var nextYearStart = new DateTime(localDate.Year + 1, 1, 1);
        return new UtcDateRange(LocalMidnightToUtc(yearStart, tz), LocalMidnightToUtc(nextYearStart, tz));
    }

    /// <summary>
    /// Bir UTC/DateTimeOffset anının belirtilen saat dilimindeki takvim gününü döndürür.
    /// </summary>
    public static DateOnly ToLocalDateOnly(DateTimeOffset instant, TimeZoneInfo? timeZone = null)
    {
        var tz = timeZone ?? TimeZoneInfo.Local;
        return DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(instant, tz).DateTime);
    }

    private static DateTimeOffset LocalMidnightToUtc(DateTime date, TimeZoneInfo tz)
    {
        var unspecified = DateTime.SpecifyKind(date.Date, DateTimeKind.Unspecified);
        if (tz.IsInvalidTime(unspecified))
            unspecified = unspecified.AddHours(1);

        var offset = tz.GetUtcOffset(unspecified);
        return new DateTimeOffset(unspecified, offset).ToUniversalTime();
    }
}
