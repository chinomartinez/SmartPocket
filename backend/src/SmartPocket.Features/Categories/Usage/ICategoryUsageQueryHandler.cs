namespace SmartPocket.Features.Categories.Usage
{
    /// <summary>
    /// Cuenta lo que usa una categoría. La comparten el endpoint de uso y la eliminación.
    /// </summary>
    public interface ICategoryUsageQueryHandler
    {
        /// <returns>El uso de la categoría, o null si no existe.</returns>
        Task<CategoryUsageDTO?> TryGet(int categoryId, CancellationToken cancellation);
    }
}
