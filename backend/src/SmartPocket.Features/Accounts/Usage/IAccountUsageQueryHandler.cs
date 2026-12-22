namespace SmartPocket.Features.Accounts.Usage
{
    /// <summary>
    /// Cuenta lo que usa una cuenta. La comparten el endpoint de uso y la eliminación.
    /// </summary>
    public interface IAccountUsageQueryHandler
    {
        /// <returns>El uso de la cuenta, o null si no existe.</returns>
        Task<AccountUsageDTO?> TryGet(int accountId, CancellationToken cancellation);
    }
}
