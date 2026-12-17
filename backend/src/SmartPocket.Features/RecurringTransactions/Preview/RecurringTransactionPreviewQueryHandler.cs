using FluentValidation;
using SmartPocket.Domain.RecurringTransactions;
using SmartPocket.Features.Abstractions.Handlers;
using SmartPocket.Features.RecurringTransactions.Shared;
using SmartPocket.Features.Shared.Clock;
using SmartPocket.Features.Shared.Validators;
using SmartPocket.Persistence;
using SmartPocket.SharedKernel.Results;

namespace SmartPocket.Features.RecurringTransactions.Preview
{
    /// <summary>
    /// Calcula las próximas ocurrencias de un patrón sin persistir nada.
    /// Es la única fuente de verdad del cálculo para el formulario.
    /// </summary>
    public class RecurringTransactionPreviewQueryHandler : IHandler
    {
        public const int PreviewCount = 3;

        private readonly ISmartPocketContext _smartPocketContext;
        private readonly IValidator<RecurringTransactionPreviewRequest> _validator;
        private readonly UserClock _userClock;

        public RecurringTransactionPreviewQueryHandler(
            ISmartPocketContext smartPocketContext,
            IValidator<RecurringTransactionPreviewRequest> validator,
            UserClock userClock)
        {
            _smartPocketContext = smartPocketContext;
            _validator = validator;
            _userClock = userClock;
        }

        /// <summary>
        /// Al editar, usa la línea de tiempo de la regla con los datos nuevos: lo guardado ocupa su
        /// fecha y cuenta para el fin, como quedará después de guardar.
        /// </summary>
        public async Task<ResultWithErrors<RecurringTransactionPreviewResponse>> Preview(
            RecurringTransactionPreviewRequest request,
            CancellationToken cancellationToken)
        {
            var validation = await _validator.ValidateCommand(request, cancellationToken);
            if (validation.IsNotValid) return validation.Errors;

            var today = _userClock.Today();
            var pattern = request.ToPattern();

            List<TimelineOccurrence> stored = request.RecurringTransactionId is { } ruleId
                ? await _smartPocketContext.GetStoredTimeline(ruleId, cancellationToken)
                : [];

            var timeline = RecurrenceTimeline.Build(pattern, stored, today);

            var dueDates = timeline
                .Where(x => x.Status == OccurrenceStatus.Scheduled)
                .Take(PreviewCount)
                .Select(x => x.DueDate)
                .ToList();

            if (!HasEnd(pattern))
                return new RecurringTransactionPreviewResponse(dueDates);

            // Con fin, la línea de tiempo termina: se recorre entera.
            var all = timeline.ToList();

            return new RecurringTransactionPreviewResponse(
                dueDates,
                LastDueDate: all.Count == 0 ? null : all[^1].DueDate,
                RemainingCount: all.Count(x => x.Status == OccurrenceStatus.Scheduled));
        }

        private static bool HasEnd(RecurrencePattern pattern)
        {
            return pattern.Frequency == RecurrenceFrequency.Once
                || pattern.EndDate is not null
                || pattern.OccurrenceCount is not null;
        }
    }
}
