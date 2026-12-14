using SmartPocket.Features.RecurringTransactions.Shared;
using SmartPocket.Features.Shared.Clock;

namespace SmartPocket.WebApi.BackgroundJobs
{
    /// <summary>
    /// Guarda las ocurrencias al vencer (ADR-0005): se pone al día al arrancar y después corre
    /// todos los días a las 00:10 de la zona horaria configurada. Si el servidor estuvo caído,
    /// <see cref="DueOccurrenceProcessor"/> crea las que faltan sin duplicar.
    /// </summary>
    public sealed class DueOccurrencesJob : BackgroundService
    {
        private static readonly TimeOnly RunAt = new(0, 10);

        private readonly IServiceScopeFactory _scopeFactory;
        private readonly UserClock _userClock;
        private readonly TimeProvider _timeProvider;
        private readonly ILogger<DueOccurrencesJob> _logger;

        public DueOccurrencesJob(
            IServiceScopeFactory scopeFactory,
            UserClock userClock,
            TimeProvider timeProvider,
            ILogger<DueOccurrencesJob> logger)
        {
            _scopeFactory = scopeFactory;
            _userClock = userClock;
            _timeProvider = timeProvider;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            // No demora el arranque del servidor.
            await Task.Yield();

            // Puesta al día al arrancar.
            await Process(stoppingToken);

            while (!stoppingToken.IsCancellationRequested)
            {
                var delay = _userClock.NextOccurrenceOf(RunAt) - _timeProvider.GetUtcNow();

                if (delay > TimeSpan.Zero)
                    await Task.Delay(delay, _timeProvider, stoppingToken);

                await Process(stoppingToken);
            }
        }

        private async Task Process(CancellationToken stoppingToken)
        {
            var today = _userClock.Today();

            try
            {
                using var scope = _scopeFactory.CreateScope();
                var processor = scope.ServiceProvider.GetRequiredService<DueOccurrenceProcessor>();

                var failedRuleIds = await processor.ProcessAll(today, stoppingToken);

                if (failedRuleIds.Count > 0)
                    _logger.LogWarning(
                        "Vencimientos del {Today}: no se pudieron procesar las reglas {RuleIds}; se reintentan en la próxima corrida.",
                        today,
                        failedRuleIds);
                else
                    _logger.LogInformation("Vencimientos procesados hasta el {Today}.", today);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception exception)
            {
                // Un error no debe detener el servidor: la próxima corrida se pone al día.
                _logger.LogError(exception, "No se pudieron procesar los vencimientos del {Today}.", today);
            }
        }
    }
}
