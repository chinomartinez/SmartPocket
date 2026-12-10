namespace SmartPocket.Features.Shared.Clock
{
    /// <summary>
    /// Configuración de la sección "UserClock".
    /// </summary>
    public class UserClockOptions
    {
        public const string SectionName = "UserClock";

        /// <summary>
        /// Zona IANA del usuario que define "hoy" (ADR-0002).
        /// </summary>
        public string TimeZoneId { get; set; } = "America/Argentina/Buenos_Aires";
    }
}
