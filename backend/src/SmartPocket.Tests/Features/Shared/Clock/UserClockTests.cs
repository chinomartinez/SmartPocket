using SmartPocket.Features.Shared.Clock;
using SmartPocket.Tests.Infrastructures;

namespace SmartPocket.Tests.Features.Shared.Clock
{
    public class UserClockTests
    {
        [Theory]
        [InlineData("2026-12-09T00:00:00Z", "2026-12-08")] // 21:00 en Argentina: UTC ya cambió de día
        [InlineData("2026-12-09T02:59:59Z", "2026-12-08")] // 23:59:59 en Argentina
        [InlineData("2026-12-09T03:00:00Z", "2026-12-09")] // 00:00 en Argentina
        [InlineData("2026-12-08T12:00:00Z", "2026-12-08")] // Mediodía: coinciden
        public void Today_InBuenosAires_ReturnsTheLocalCalendarDate(string utcNow, string expected)
        {
            // Arrange
            var clock = new UserClock(
                new FixedTimeProvider(DateTimeOffset.Parse(utcNow)),
                new UserClockOptions { TimeZoneId = "America/Argentina/Buenos_Aires" });

            // Act
            var result = clock.Today();

            // Assert
            Assert.Equal(DateOnly.Parse(expected), result);
        }

        [Fact]
        public void Today_WithDefaultOptions_UsesBuenosAires()
        {
            // Arrange
            var clock = new UserClock(
                new FixedTimeProvider(DateTimeOffset.Parse("2026-12-09T01:00:00Z")),
                new UserClockOptions());

            // Act
            var result = clock.Today();

            // Assert
            Assert.Equal(new DateOnly(2026, 12, 8), result);
        }

        [Theory]
        [InlineData("2026-12-13T03:00:00Z", "2026-12-13T03:10:00Z")] // 00:00 en Argentina: hoy a las 00:10
        [InlineData("2026-12-13T03:10:00Z", "2026-12-14T03:10:00Z")] // Justo 00:10: la siguiente es mañana
        [InlineData("2026-12-13T15:00:00Z", "2026-12-14T03:10:00Z")] // Mediodía: mañana a las 00:10
        [InlineData("2026-12-14T02:00:00Z", "2026-12-14T03:10:00Z")] // 23:00 del 13 en Argentina; UTC ya es 14
        public void NextOccurrenceOf_InBuenosAires_ReturnsTheNextLocalTimeAfterNow(string utcNow, string expected)
        {
            // Arrange
            var clock = TestUserClock.At(DateTimeOffset.Parse(utcNow));

            // Act
            var result = clock.NextOccurrenceOf(new TimeOnly(0, 10));

            // Assert
            Assert.Equal(DateTimeOffset.Parse(expected), result);
        }

        [Fact]
        public void Constructor_WithUnknownTimeZone_Throws()
        {
            // Arrange
            var options = new UserClockOptions { TimeZoneId = "Mars/Olympus_Mons" };

            // Act
            var exception = Record.Exception(() => new UserClock(TimeProvider.System, options));

            // Assert
            Assert.IsType<TimeZoneNotFoundException>(exception);
        }
    }
}
