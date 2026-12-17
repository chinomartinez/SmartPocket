using SmartPocket.Features.RecurringTransactions.Get;
using SmartPocket.Features.RecurringTransactions.Shared;

namespace SmartPocket.Features.RecurringTransactions.Detail
{
    /// <summary>
    /// Detalle de una regla (H30): sus datos, sus Vencidas y sus próximas fechas. El historial se
    /// pide aparte, con su filtro de período.
    /// </summary>
    public class RecurringTransactionDetailDTO : RecurringTransactionGetDTO
    {
        /// <summary>
        /// Sello "Autoconfirmación".
        /// </summary>
        public bool AutoConfirm { get; set; }

        /// <summary>
        /// Las Vencidas: Pendientes con fecha anterior a hoy, de la más antigua a la más nueva.
        /// </summary>
        public List<OccurrenceItemDTO> Overdue { get; set; } = [];

        /// <summary>
        /// Las primeras 5 ocurrencias desde hoy, más cualquier ocurrencia resuelta por adelantado que
        /// quede más lejos, en su lugar y con su estado (C11).
        /// </summary>
        public List<OccurrenceItemDTO> NextOccurrences { get; set; } = [];

        /// <summary>
        /// Cantidad de Confirmadas, de cualquier fecha: la advertencia de eliminar la regla (H27).
        /// </summary>
        public int RegisteredPaymentCount { get; set; }
    }
}
