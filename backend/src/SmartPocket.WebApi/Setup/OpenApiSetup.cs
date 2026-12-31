using Scalar.AspNetCore;

namespace SmartPocket.WebApi.Setup
{
    public static class OpenApiSetup
    {
        public static void AddSmartPocketOpenApi(this IServiceCollection services, string prefix)
        {
            // El documento no incluye el prefijo del grupo en las rutas: va en la URL del servidor.
            services.AddOpenApi(opt => opt.AddDocumentTransformer((document, _, _) =>
            {
                foreach (var server in document.Servers ?? [])
                    server.Url = server.Url?.TrimEnd('/') + prefix;

                return Task.CompletedTask;
            }));
        }

        public static void MapSmartPocketOpenApi(this IEndpointRouteBuilder app,
            IWebHostEnvironment environment, string prefix)
        {
            if (!environment.IsDevelopment()) return;

            app.MapOpenApi();

            app.MapScalarApiReference(opt =>
            {
                opt.OpenApiRoutePattern = $"{prefix}/openapi/{{documentName}}.json";
                opt.DefaultHttpClient = new(ScalarTarget.JavaScript, ScalarClient.Axios);
            });
        }
    }
}
