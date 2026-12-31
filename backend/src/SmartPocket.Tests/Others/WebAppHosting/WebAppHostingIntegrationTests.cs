using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Hosting;
using SmartPocket.Tests.Infrastructures;

namespace SmartPocket.Tests.Others.WebAppHosting
{
    [IntegrationTest]
    public class WebAppHostingIntegrationTests : IClassFixture<WebAppHostFactory>
    {
        private readonly WebAppHostFactory _factory;
        private readonly HttpClient _client;

        public WebAppHostingIntegrationTests(WebAppHostFactory factory)
        {
            _factory = factory;
            _client = factory.CreateClient();
        }

        // /accounts también es un controller: sin el prefijo tiene que responder la webapp.
        [Theory]
        [InlineData("/")]
        [InlineData("/index.html")]
        [InlineData("/accounts")]
        [InlineData("/recurring/5?vencimiento=2026-12-30")]
        [InlineData("/apicultura")]
        public async Task Get_WhenPathIsNotApi_ReturnsWebApp(string path)
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            var response = await _client.GetAsync(path, cancellationToken);

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Equal(WebAppHostFactory.IndexContent, await response.Content.ReadAsStringAsync(cancellationToken));
            Assert.Equal("no-cache", response.Headers.CacheControl?.ToString());
        }

        [Fact]
        public async Task Get_WhenPathIsApiEndpoint_ReturnsJson()
        {
            var response = await _client.GetAsync("/api/accounts", TestContext.Current.CancellationToken);

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);
        }

        [Theory]
        [InlineData("/api")]
        [InlineData("/api/unknown")]
        [InlineData("/API/unknown")]
        [InlineData("/assets/unknown.js")]
        public async Task Get_WhenApiRouteOrFileDoesNotExist_ReturnsNotFound(string path)
        {
            var response = await _client.GetAsync(path, TestContext.Current.CancellationToken);

            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        }

        [Fact]
        public async Task GetOpenApi_InDevelopment_UsesApiPrefixInServerUrl()
        {
            using var factory = _factory.WithWebHostBuilder(x => x.UseEnvironment(Environments.Development));

            var document = await factory.CreateClient().GetFromJsonAsync<JsonElement>(
                "/api/openapi/v1.json", TestContext.Current.CancellationToken);

            Assert.EndsWith("/api", document.GetProperty("servers")[0].GetProperty("url").GetString());
        }

        [Fact]
        public async Task Get_WhenFileIsVersionedAsset_AllowsLongCache()
        {
            var response = await _client.GetAsync("/assets/index-abc123.js", TestContext.Current.CancellationToken);

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.True(response.Headers.CacheControl?.MaxAge > TimeSpan.FromDays(300));
        }
    }
}
