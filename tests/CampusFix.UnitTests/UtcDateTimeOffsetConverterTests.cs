using CampusFix.Infrastructure.Persistence;

namespace CampusFix.UnitTests;

public sealed class UtcDateTimeOffsetConverterTests
{
    [Fact]
    public void Conversion_NormalizesNonUtcOffsetToUtc()
    {
        var converter = new UtcDateTimeOffsetConverter();
        var localOffset = new DateTimeOffset(2026, 4, 10, 14, 30, 0, TimeSpan.FromHours(2));

        var storedValue = (DateTimeOffset)converter.ConvertToProvider(localOffset)!;

        Assert.Equal(TimeSpan.Zero, storedValue.Offset);
        Assert.Equal(localOffset.UtcDateTime, storedValue.UtcDateTime);
    }
}
