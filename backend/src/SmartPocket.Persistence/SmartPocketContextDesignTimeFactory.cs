using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;

namespace SmartPocket.Persistence
{
    /// <summary>
    /// Crea el contexto para <c>dotnet ef</c>, que así no necesita <c>--startup-project</c>.
    /// Lee la cadena de los user secrets compartidos con WebApi (o de
    /// <c>ConnectionStrings__SmartPocketContext</c>). <c>dotnet ef</c> corre con la carpeta de este
    /// proyecto como directorio actual, que está al mismo nivel que la de WebApi, así que la ruta
    /// relativa del secret apunta a la misma base que usa la API.
    /// </summary>
    internal class SmartPocketContextDesignTimeFactory : IDesignTimeDbContextFactory<SmartPocketContext>
    {
        public SmartPocketContext CreateDbContext(string[] args)
        {
            var configuration = new ConfigurationBuilder()
                .AddUserSecrets(typeof(SmartPocketContextDesignTimeFactory).Assembly, optional: true)
                .AddEnvironmentVariables()
                .Build();

            var connectionString = configuration.GetConnectionString(DbContextStartup.ConnectionStringName);
            if (string.IsNullOrWhiteSpace(connectionString))
                throw new InvalidOperationException(
                    $"Connection string '{DbContextStartup.ConnectionStringName}' not found.");

            var optionsBuilder = new DbContextOptionsBuilder<SmartPocketContext>();
            optionsBuilder.ConfigureSmartPocketContext(connectionString, isProduction: false);

            return new SmartPocketContext(optionsBuilder.Options);
        }
    }
}
