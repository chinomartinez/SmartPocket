using Microsoft.Net.Http.Headers;

namespace SmartPocket.WebApi.Setup
{
    /// <summary>
    /// Entrega la webapp compilada desde <c>wwwroot</c>. En desarrollo esa carpeta no existe,
    /// porque la webapp la sirve Vite, y la API responde sola.
    /// </summary>
    internal static class WebAppSetup
    {
        private const string IndexFile = "index.html";

        // Las rutas de React no son archivos: reciben index.html, también al recargar la página.
        // Las de /api quedan afuera para que una ruta inexistente siga dando 404.
        private const string ReactRoutePattern = "{*path:nonfile:regex(^(?!api(/|$)).*$)}";

        internal static void UseWebApp(this WebApplication app)
        {
            if (!app.Environment.WebRootFileProvider.GetFileInfo(IndexFile).Exists) return;

            var options = new StaticFileOptions
            {
                OnPrepareResponse = context => SetCacheControl(context.Context)
            };

            app.UseDefaultFiles();
            app.UseStaticFiles(options);
            app.MapFallbackToFile(ReactRoutePattern, IndexFile, options);
        }

        /// <summary>
        /// Vite pone un hash en el nombre de lo que genera en <c>assets</c>, así que no cambia nunca.
        /// El resto se revalida: si no, el navegador podría seguir con la versión anterior.
        /// </summary>
        private static void SetCacheControl(HttpContext context)
        {
            context.Response.Headers[HeaderNames.CacheControl] =
                context.Request.Path.StartsWithSegments("/assets")
                    ? "public, max-age=31536000, immutable"
                    : "no-cache";
        }
    }
}
