namespace SmartPocket.Features.Shared.Clock
{
    /// <summary>
    /// Fecha de calendario de "hoy" en la zona horaria del usuario (ADR-0002).
    /// Usar en lugar de la fecha UTC para todo cálculo con vencimientos: con UTC,
    /// en Argentina el día cambiaría a las 21:00.
    /// </summary>
    public class UserClock
    {
        private readonly TimeProvider _timeProvider;
        private readonly TimeZoneInfo _timeZone;

        public UserClock(TimeProvider timeProvider, UserClockOptions options)
        {
            _timeProvider = timeProvider;
            _timeZone = TimeZoneInfo.FindSystemTimeZoneById(options.TimeZoneId);
        }

        public DateOnly Today()
        {
            var localNow = TimeZoneInfo.ConvertTime(_timeProvider.GetUtcNow(), _timeZone);

            return DateOnly.FromDateTime(localNow.DateTime);
        }
    }
}
