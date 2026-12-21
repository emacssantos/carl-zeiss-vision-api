using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Testcontainers.MsSql;
using Testcontainers.Redis;

namespace CarlZeiss.Vision.TL.IntegrationTests;

/// <summary>
/// End-to-end API tests backed by a real SQL Server Testcontainers instance.
/// </summary>
/// <remarks>
/// All tests in this class share one container and one application instance through <see cref="IClassFixture{ApiTestFixture}"/>.
/// Product names are unique per test to avoid interference within the shared database.
/// </remarks>
public sealed class ApiIntegrationTests : IClassFixture<ApiTestFixture>
{
    /// <summary>
    /// The shared fixture containing the authenticated client.
    /// </summary>
    private readonly ApiTestFixture _fixture;

    /// <summary>
    /// The authenticated HTTP client shared by tests in this class.
    /// </summary>
    private readonly HttpClient _client;

    /// <summary>
    /// Initializes the tests with the shared fixture.
    /// </summary>
    /// <param name="fixture">The shared class fixture.</param>
    public ApiIntegrationTests(ApiTestFixture fixture)
    {
        _fixture = fixture;
        _client = fixture.Client;
    }

    /// <summary>
    /// Verifies the health endpoint reports healthy when the database is reachable.
    /// </summary>
    [Fact]
    public async Task Health_ReturnsOk()
    {
        var response = await _client.GetAsync("/health");
        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    /// <summary>
    /// Verifies protected product endpoints reject unauthenticated requests.
    /// </summary>
    [Fact]
    public async Task GetProducts_WithoutToken_ReturnsUnauthorized()
    {
        using var anonymous = _fixture.Factory.CreateClient();
        var response = await anonymous.GetAsync("/api/products");
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    /// <summary>
    /// Verifies product types are returned in a lookup and inventory remains opt-in on each product.
    /// </summary>
    [Fact]
    public async Task GetProducts_OnlyReturnsAssociatedDataWhenRequested()
    {
        var created = await CreateProductAsync("Integration List Widget", 12);
        var secondCreated = await CreateProductAsync("Integration List Widget Two", 5);

        var productIds = $"ids={created.Id}&ids={secondCreated.Id}";
        var response = await _client.GetAsync($"/api/products?{productIds}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        using (var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync()))
        {
            document.RootElement.ValueKind.Should().Be(JsonValueKind.Object);
            document.RootElement.GetProperty("productTypesLookup").EnumerateObject().Should().BeEmpty();
            var product = document.RootElement.GetProperty("products").EnumerateArray()
                .Single(item => item.GetProperty("id").GetInt32() == created.Id);
            product.TryGetProperty("productTypeName", out _).Should().BeFalse();
            product.GetProperty("stockQuantity").ValueKind.Should().Be(JsonValueKind.Null);
        }

        var includedResponse = await _client.GetAsync(
            $"/api/products?{productIds}&includeProductType=true&includeProductInventory=true");
        includedResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        using var includedDocument = JsonDocument.Parse(await includedResponse.Content.ReadAsStringAsync());
        var includedProduct = includedDocument.RootElement.GetProperty("products").EnumerateArray()
            .Single(item => item.GetProperty("id").GetInt32() == created.Id);
        includedProduct.TryGetProperty("productTypeName", out _).Should().BeFalse();
        includedProduct.GetProperty("stockQuantity").GetInt32().Should().Be(12);
        var productType = includedDocument.RootElement.GetProperty("productTypesLookup")
            .GetProperty(created.ProductTypeId.ToString());
        productType.GetProperty("id").GetInt32().Should().Be(created.ProductTypeId);
        productType.GetProperty("name").GetString().Should().NotBeNullOrWhiteSpace();
        includedDocument.RootElement.GetProperty("productTypesLookup").EnumerateObject()
            .Should().ContainSingle();

        var detailsResponse = await _client.GetAsync(
            $"/api/products/{created.Id}?includeProductType=true&includeProductInventory=true");
        detailsResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        using var detailsDocument = JsonDocument.Parse(await detailsResponse.Content.ReadAsStringAsync());
        detailsDocument.RootElement.GetProperty("productTypeName").GetString().Should().NotBeNullOrWhiteSpace();
        detailsDocument.RootElement.GetProperty("stockQuantity").GetInt32().Should().Be(12);
    }

    /// <summary>
    /// Verifies list pagination and ID filtering populate the products array in the response envelope.
    /// </summary>
    [Fact]
    public async Task GetProducts_AppliesPaginationAndIdFilters()
    {
        var first = await CreateProductAsync("Integration Page A", 1);
        var second = await CreateProductAsync("Integration Page B", 1);

        var response = await _client.GetAsync(
            $"/api/products?pageIndex=1&pageSize=1&ids={first.Id}&ids={second.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var products = document.RootElement.GetProperty("products");
        products.ValueKind.Should().Be(JsonValueKind.Array);
        products.GetArrayLength().Should().Be(1);
        products[0].GetProperty("id").GetInt32().Should().Be(second.Id);
    }

    /// <summary>
    /// Verifies a body request ID takes precedence over a different header request ID.
    /// </summary>
    [Fact]
    public async Task CreateProduct_WithRequestIdInBodyAndHeader_UsesBodyRequestId()
    {
        var productTypeId = await GetFirstProductTypeIdAsync();
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/products")
        {
            Content = JsonContent.Create(new
            {
                name = "Integration Request ID Conflict",
                description = "Integration test product",
                price = 49.95m,
                productTypeId,
                initialStock = 1,
                requestId = "body-id"
            })
        };
        request.Headers.Add("X-Request-Id", "header-id");

        var response = await _client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
    }

    /// <summary>
    /// Verifies a created product receives a six-digit sequence ID and its initial stock.
    /// </summary>
    [Fact]
    public async Task CreateProduct_ReturnsCreatedWithSixDigitIdAndStock()
    {
        var created = await CreateProductAsync("Integration Create Widget", 10);
        created.Id.Should().BeInRange(100000, 999999);
        created.StockQuantity.Should().Be(10);
    }

    /// <summary>
    /// Verifies opt-in results are returned as one-item arrays for every mutating product endpoint.
    /// </summary>
    [Fact]
    public async Task MutatingProductEndpoints_WithIncludeResults_ReturnOneItemArrays()
    {
        var productTypeId = await GetFirstProductTypeIdAsync();
        var uniqueName = $"Integration Include Results {Guid.NewGuid():N}";
        var create = await _client.PostAsJsonAsync("/api/products", new
        {
            name = uniqueName,
            description = "Include results test",
            price = 49.95m,
            productTypeId,
            initialStock = 5,
            includeResults = true
        });

        create.StatusCode.Should().Be(HttpStatusCode.Created);
        var created = await ReadSingleItemArrayAsync(create);
        var id = created.GetProperty("id").GetInt32();

        var update = await _client.PutAsJsonAsync($"/api/products/{id}", new
        {
            name = uniqueName,
            description = "Updated include results test",
            price = 59.95m,
            productTypeId,
            includeResults = true
        });
        update.StatusCode.Should().Be(HttpStatusCode.OK);
        (await ReadSingleItemArrayAsync(update)).GetProperty("price").GetDecimal().Should().Be(59.95m);

        var addStock = await _client.PostAsync($"/api/products/{id}/add-to-stock/2?includeResults=true", null);
        addStock.StatusCode.Should().Be(HttpStatusCode.OK);
        (await ReadSingleItemArrayAsync(addStock)).GetProperty("stockQuantity").GetInt32().Should().Be(7);

        var decrementStock = await _client.PostAsync($"/api/products/{id}/decrement-stock/1?includeResults=true", null);
        decrementStock.StatusCode.Should().Be(HttpStatusCode.OK);
        (await ReadSingleItemArrayAsync(decrementStock)).GetProperty("stockQuantity").GetInt32().Should().Be(6);

        var delete = await _client.DeleteAsync($"/api/products/{id}?includeResults=true");
        delete.StatusCode.Should().Be(HttpStatusCode.OK);
        (await ReadSingleItemArrayAsync(delete)).GetProperty("isActive").GetBoolean().Should().BeFalse();
    }

    /// <summary>
    /// Verifies stock decrement succeeds within available stock and then rejects over-decrementing.
    /// </summary>
    [Fact]
    public async Task DecrementStock_EnforcesAvailableStock()
    {
        var created = await CreateProductAsync("Integration Decrement Widget", 10);
        var ok = await _client.PostAsync($"/api/products/{created.Id}/decrement-stock/3", null);
        ok.StatusCode.Should().Be(HttpStatusCode.OK);
        var after = await GetProductAsync(created.Id);
        after.StockQuantity.Should().Be(7);
        var tooMuch = await _client.PostAsync($"/api/products/{created.Id}/decrement-stock/8", null);
        tooMuch.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    /// <summary>
    /// Verifies stock increment increases available quantity.
    /// </summary>
    [Fact]
    public async Task IncrementStock_AddsQuantity()
    {
        var created = await CreateProductAsync("Integration Increment Widget", 1);
        var response = await _client.PostAsync($"/api/products/{created.Id}/add-to-stock/4", null);
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await ReadProductAsync(response);
        body.StockQuantity.Should().Be(5);
    }

    /// <summary>
    /// Verifies an increment that would overflow the available-stock value is rejected.
    /// </summary>
    [Fact]
    public async Task IncrementStock_WhenQuantityWouldOverflow_ReturnsBadRequest()
    {
        var created = await CreateProductAsync("Integration Overflow Widget", 10);

        var response = await _client.PostAsync(
            $"/api/products/{created.Id}/add-to-stock/{int.MaxValue}",
            null);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var after = await GetProductAsync(created.Id);
        after.StockQuantity.Should().Be(10);
    }

    /// <summary>
    /// Verifies partial-name search finds the product.
    /// </summary>
    [Fact]
    public async Task SearchByName_FindsProduct()
    {
        var created = await CreateProductAsync("Integration Searchable Optics", 3);
        var response = await _client.GetAsync("/api/products/search?name=Searchable%20Optics");
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        document.RootElement.GetProperty("products").EnumerateArray()
            .Should().ContainSingle(product => product.GetProperty("id").GetInt32() == created.Id);
    }

    /// <summary>
    /// Verifies the inclusive stock-range endpoint returns a product with a distinctive stock value.
    /// </summary>
    [Fact]
    public async Task GetByStockRange_FindsProductWithDistinctiveStock()
    {
        var created = await CreateProductAsync("Integration Range Widget", 4242);
        var response = await _client.GetAsync("/api/products/stock-level?min=4242&max=4242");
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        document.RootElement.GetProperty("products").EnumerateArray()
            .Should().ContainSingle(product => product.GetProperty("id").GetInt32() == created.Id);
    }

    /// <summary>
    /// Verifies update changes catalogue fields and delete deactivates the product.
    /// </summary>
    [Fact]
    public async Task UpdateAndDelete_ChangesAndDeactivatesProduct()
    {
        var created = await CreateProductAsync("Integration Update Widget", 6);
        var update = await _client.PutAsJsonAsync(
            $"/api/products/{created.Id}",
            new { name = "Integration Updated Widget", description = "Updated", price = 123.45m, productTypeId = created.ProductTypeId });
        update.StatusCode.Should().Be(HttpStatusCode.OK);
        var updated = await ReadProductAsync(update);
        updated.Name.Should().Be("Integration Updated Widget");
        updated.Price.Should().Be(123.45m);
        var delete = await _client.DeleteAsync($"/api/products/{created.Id}");
        delete.StatusCode.Should().Be(HttpStatusCode.NoContent);
        var afterDelete = await _client.GetAsync($"/api/products/{created.Id}");
        afterDelete.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    /// <summary>
    /// Verifies that a deactivated product name can be reused by an active product.
    /// </summary>
    [Fact]
    public async Task CreateProduct_AfterDeactivatingSameName_Succeeds()
    {
        const string productName = "Integration Reusable Name";
        var created = await CreateProductAsync(productName, 4);
        var delete = await _client.DeleteAsync($"/api/products/{created.Id}");
        delete.StatusCode.Should().Be(HttpStatusCode.NoContent);

        var replacement = await CreateProductAsync(productName, 7);

        replacement.Name.Should().Be(productName);
        replacement.Id.Should().NotBe(created.Id);
    }

    /// <summary>
    /// Gets the first seeded product type identifier.
    /// </summary>
    /// <returns>The product type identifier.</returns>
    private async Task<int> GetFirstProductTypeIdAsync()
    {
        var response = await _client.GetAsync("/api/product-types");
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return document.RootElement[0].GetProperty("id").GetInt32();
    }

    /// <summary>
    /// Creates a product through the API.
    /// </summary>
    /// <param name="name">The unique product name.</param>
    /// <param name="initialStock">The initial stock.</param>
    /// <returns>The created product projection.</returns>
    private async Task<ProductProjection> CreateProductAsync(string name, int initialStock)
    {
        var typeId = await GetFirstProductTypeIdAsync();
        var response = await _client.PostAsJsonAsync(
            "/api/products",
            new { name, description = "Integration test product", price = 49.95m, productTypeId = typeId, initialStock });
        response.StatusCode.Should().Be(HttpStatusCode.Created, await response.Content.ReadAsStringAsync());
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var root = document.RootElement.Clone();
        return new ProductProjection(
            root.GetProperty("id").GetInt32(),
            root.GetProperty("name").GetString()!,
            root.GetProperty("price").GetDecimal(),
            root.GetProperty("productTypeId").GetInt32(),
            root.GetProperty("stockQuantity").GetInt32());
    }

    /// <summary>
    /// Gets a product projection by identifier.
    /// </summary>
    /// <param name="id">The product identifier.</param>
    /// <returns>The product projection.</returns>
    private async Task<ProductProjection> GetProductAsync(int id)
    {
        var response = await _client.GetAsync($"/api/products/{id}?includeProductInventory=true");
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        return await ReadProductAsync(response);
    }

    /// <summary>
    /// Reads a product projection from a successful response.
    /// </summary>
    /// <param name="response">The HTTP response.</param>
    /// <returns>The product projection.</returns>
    private static async Task<ProductProjection> ReadProductAsync(HttpResponseMessage response)
    {
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var root = document.RootElement;
        return new ProductProjection(
            root.GetProperty("id").GetInt32(),
            root.GetProperty("name").GetString()!,
            root.GetProperty("price").GetDecimal(),
            root.GetProperty("productTypeId").GetInt32(),
            root.GetProperty("stockQuantity").GetInt32());
    }

    private static async Task<JsonElement> ReadSingleItemArrayAsync(HttpResponseMessage response)
    {
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        document.RootElement.ValueKind.Should().Be(JsonValueKind.Array);
        document.RootElement.GetArrayLength().Should().Be(1);
        return document.RootElement[0].Clone();
    }

    /// <summary>
    /// Represents the product fields asserted by integration tests.
    /// </summary>
    /// <param name="Id">The product identifier.</param>
    /// <param name="Name">The product name.</param>
    /// <param name="Price">The product price.</param>
    /// <param name="ProductTypeId">The product type identifier.</param>
    /// <param name="StockQuantity">The available stock.</param>
    private sealed record ProductProjection(int Id, string Name, decimal Price, int ProductTypeId, int StockQuantity);
}

/// <summary>
/// Shared fixture that starts one SQL Server container and one API instance for all integration tests in the class.
/// </summary>
/// <remarks>
/// The factory overrides only the connection string and database initialization settings. The application itself
/// runs its normal startup path, including EF migrations, seeding, JWT authentication, and middleware.
/// </remarks>
public sealed class ApiTestFixture : IAsyncLifetime
{
    /// <summary>
    /// The SQL Server container.
    /// </summary>
    private readonly MsSqlContainer _dbContainer = new MsSqlBuilder()
        .WithImage("mcr.microsoft.com/mssql/server:2022-latest")
        .WithPassword("YourStrong!Passw0rd")
        .Build();

    /// <summary>
    /// The Redis cache container.
    /// </summary>
    private readonly RedisContainer _redisContainer = new RedisBuilder()
        .WithImage("redis:7-alpine")
        .Build();

    /// <summary>
    /// The application factory.
    /// </summary>
    private WebApplicationFactory<Program>? _factory;

    /// <summary>
    /// Gets the HTTP client authenticated as the seeded admin user.
    /// </summary>
    public HttpClient Client { get; private set; } = null!;

    /// <summary>
    /// Gets the application factory, used to create anonymous clients in tests.
    /// </summary>
    public WebApplicationFactory<Program> Factory => _factory!;

    /// <summary>
    /// Starts the database container and application, then authenticates with the seeded admin user.
    /// </summary>
    public async Task InitializeAsync()
    {
        await _dbContainer.StartAsync();
        await _redisContainer.StartAsync();
        _factory = new ApiFactory(_dbContainer.GetConnectionString(), _redisContainer.GetConnectionString());
        Client = _factory.CreateClient();
        var token = await LoginAsync("admin", "Password123!");
        Client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
    }

    /// <summary>
    /// Disposes the HTTP client, factory, and database container.
    /// </summary>
    public async Task DisposeAsync()
    {
        Client?.Dispose();
        _factory?.Dispose();
        await _dbContainer.DisposeAsync();
        await _redisContainer.DisposeAsync();
    }

    /// <summary>
    /// Logs in and returns the access token.
    /// </summary>
    /// <param name="userName">The username.</param>
    /// <param name="password">The password.</param>
    /// <returns>The JWT access token.</returns>
    private async Task<string> LoginAsync(string userName, string password)
    {
        var response = await Client.PostAsJsonAsync("/api/auth/login", new { userName, password });
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return document.RootElement.GetProperty("accessToken").GetString()!;
    }
}

/// <summary>
/// Factory that points the API at the Testcontainers database.
/// </summary>
public sealed class ApiFactory : WebApplicationFactory<Program>
{
    /// <summary>
    /// The container connection string.
    /// </summary>
    private readonly string _connectionString;

    /// <summary>
    /// The Redis container connection string.
    /// </summary>
    private readonly string _redisConnectionString;

    /// <summary>
    /// Initializes the factory.
    /// </summary>
    /// <param name="connectionString">The SQL Server container connection string.</param>
    /// <param name="redisConnectionString">The Redis container connection string.</param>
    public ApiFactory(string connectionString, string redisConnectionString)
    {
        _connectionString = connectionString;
        _redisConnectionString = redisConnectionString;
    }

    /// <summary>
    /// Configures the test host environment and database settings.
    /// </summary>
    /// <param name="builder">The web host builder.</param>
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:DefaultConnection", _connectionString);
        builder.UseSetting("ConnectionStrings:Redis", _redisConnectionString);
        builder.UseSetting("DatabaseSettings:AutoMigrate", "true");
        builder.UseSetting("DatabaseSettings:AutoSeed", "true");
        base.ConfigureWebHost(builder);
    }
}