using SmartPocket.Persistence;
using SmartPocket.WebApi.BackgroundJobs;
using SmartPocket.WebApi.Errors;
using SmartPocket.WebApi.Setup;

namespace SmartPocket.WebApi
{
    public class Program
    {
        private static readonly string _PREFIX = "/api";

        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            AddServices(builder.Services, builder.Configuration, builder.Environment);

            var app = builder.Build();
            AddApplication(app);

            app.Run();
        }

        private static void AddServices(IServiceCollection services, ConfigurationManager configuration,
            IWebHostEnvironment env)
        {
            services.AddEndpointsApiExplorer();
            services.AddControllers(x => 
            {
                x.Conventions.Add(new ApiProducesConvention());
                x.Filters.AddService<ErrorResultFilter>();
            });
            services.AddSmartPocketOpenApi(_PREFIX);

            services.AddErrors();
            AddDbContext(services, configuration, env);
            services.AddFeatures(configuration);
            services.AddHostedService<DueOccurrencesJob>();
        }

        private static void AddDbContext(IServiceCollection services, ConfigurationManager configuration,
            IWebHostEnvironment env)
        {
            // appsettings.json la define vacía: también se considera faltante.
            var connectionString = configuration.GetConnectionString(DbContextStartup.ConnectionStringName);
            if (string.IsNullOrWhiteSpace(connectionString))
                throw new InvalidOperationException(
                    $"Connection string '{DbContextStartup.ConnectionStringName}' not found.");

            services.AddSmartPocketContext(
                connectionString: connectionString,
                isProduction: env.IsProduction());
        }

        private static void AddApplication(WebApplication app)
        {
            app.UseErrorMiddlewares(isDevelopment: app.Environment.IsDevelopment());
            app.UseWebApp();

            var origins = app.Configuration.GetSection("AllowedOrigins").Get<string[]>() 
                ?? Array.Empty<string>();

            if (origins.Length > 0)
            {
                app.UseCors(builder =>
                {
                    builder.WithOrigins(origins)
                        .AllowCredentials()
                        .AllowAnyHeader()
                        .AllowAnyMethod()
                        .WithExposedHeaders("Content-Disposition");
                });
            }

            app.UseRouting();

            app.UseAuthorization();

            // Solo bajo el prefijo: React usa rutas con los mismos nombres, como /accounts.
            var api = app.MapGroup(_PREFIX);
            api.MapControllers();
            api.MapSmartPocketOpenApi(app.Environment, _PREFIX);
        }
    }
}
