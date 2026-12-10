using SmartPocket.Features.Shared.Clock;

namespace SmartPocket.Tests.Infrastructures
{
    internal static class TestUserClock
    {
        /// <summary>
        /// Reloj del usuario en la zona por defecto (Buenos Aires) fijado en el instante UTC indicado.
        /// </summary>
        public static UserClock At(DateTimeOffset utcNow)
        {
            return new UserClock(new FixedTimeProvider(utcNow), new UserClockOptions());
        }
    }
}
