using FluentValidation;
using SmartPocket.Domain.RecurringTransactions;
using SmartPocket.Features.Abstractions.Handlers;
using SmartPocket.Features.RecurringTransactions.Shared;
using SmartPocket.Features.Shared.Clock;
using SmartPocket.Features.Shared.Validators;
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

        private readonly IValidator<RecurringTransactionPreviewRequest> _validator;
        private readonly UserClock _userClock;

        public RecurringTransactionPreviewQueryHandler(
            IValidator<RecurringTransactionPreviewRequest> validator,
            UserClock userClock)
        {
            _validator = validator;
            _userClock = userClock;
        }

        public async Task<ResultWithErrors<RecurringTransactionPreviewResponse>> Preview(
            RecurringTransactionPreviewRequest request,
            CancellationToken cancellationToken)
        {
            var validation = await _validator.ValidateCommand(request, cancellationToken);
            if (validation.IsNotValid) return validation.Errors;

            var today = _userClock.Today();

            var dueDates = RecurrenceCalendar.Upcoming(request.ToPattern(), today, PreviewCount);

            return new RecurringTransactionPreviewResponse(dueDates);
        }
    }
}
