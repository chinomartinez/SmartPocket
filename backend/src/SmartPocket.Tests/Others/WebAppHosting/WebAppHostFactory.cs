using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using SmartPocket.Persistence;
using SmartPocket.WebApi;

namespace SmartPocket.Tests.Others.WebAppHosting
{
    /// <summary>
    /// Levanta la API como en producción, con una webapp mínima en <c>wwwroot</c> y SQLite en memoria.
    /// </summary>
    public sealed class WebAppHostFactory : WebApplicationFactory<Program>, IAsyncLifetime
    {
        public const string IndexContent = "<html>SmartPocket</html>";

        private readonly string _connectionString =
            $"Data Source={Guid.NewGuid():N};Mode=Memory;Cache=Shared;Foreign Keys=True";

        private readonly DirectoryInfo _webRoot = Directory.CreateTempSubdirectory("smartpocket-webroot-");

        // La base en memoria existe mientras haya una conexión abierta.
        private SqliteConnection? _keepAlive;

        public async ValueTask InitializeAsync()
        {
            var assets = _webRoot.CreateSubdirectory("assets");
            await File.WriteAllTextAsync(Path.Combine(_webRoot.FullName, "index.html"), IndexContent);
            await File.WriteAllTextAsync(Path.Combine(assets.FullName, "index-abc123.js"), "export {};");

            _keepAlive = new SqliteConnection(_connectionString);
            await _keepAlive.OpenAsync();

            using var scope = Services.CreateScope();
            await scope.ServiceProvider.GetRequiredService<SmartPocketContext>().Database.EnsureCreatedAsync();
        }

        public override async ValueTask DisposeAsync()
        {
            await base.DisposeAsync();

            if (_keepAlive is not null)
                await _keepAlive.DisposeAsync();

            _webRoot.Delete(recursive: true);
        }

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment(Environments.Production);
            builder.UseWebRoot(_webRoot.FullName);
            builder.UseSetting("ConnectionStrings:SmartPocketContext", _connectionString);

            // El job de vencimientos no participa: correría antes de crear la base.
            builder.ConfigureTestServices(services => services.RemoveAll<IHostedService>());
        }
    }
}
