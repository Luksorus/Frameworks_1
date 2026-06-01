using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Logging;
using Pr1.MinWebService.Domain;
using Pr1.MinWebService.Services;
using Xunit;

namespace Pr1.MinWebService.Tests;

public sealed class ApiTests
{
    [Fact]
    public async Task PostCreatesItemAndGetReturnsItBack()
    {
        await using var factory = new TestApiFactory();
        using var client = factory.CreateClient();

        var createResponse = await client.PostAsJsonAsync(
            "/api/items",
            new CreateItemRequest("  Осциллограф Rigol DS1054Z  ", 31500m));

        await AssertStatus(createResponse, HttpStatusCode.Created, factory);

        var created = await createResponse.Content.ReadFromJsonAsync<Item>();
        Assert.NotNull(created);
        Assert.Equal("Осциллограф Rigol DS1054Z", created!.Name);
        Assert.Equal(31500m, created.Price);
        Assert.Equal($"/api/items/{created.Id}", createResponse.Headers.Location?.OriginalString);

        var getResponse = await client.GetAsync($"/api/items/{created.Id}");

        await AssertStatus(getResponse, HttpStatusCode.OK, factory);

        var loaded = await getResponse.Content.ReadFromJsonAsync<Item>();
        Assert.Equal(created, loaded);
    }

    [Fact]
    public async Task GetUnknownItemReturnsUnifiedError()
    {
        await using var factory = new TestApiFactory();
        using var client = factory.CreateClient();

        var response = await client.GetAsync($"/api/items/{Guid.NewGuid()}");

        await AssertStatus(response, HttpStatusCode.NotFound, factory);
        var error = await response.Content.ReadFromJsonAsync<ErrorResponse>();

        Assert.NotNull(error);
        Assert.Equal("not_found", error!.Code);
        Assert.Equal("Элемент не найден", error.Message);
        Assert.False(string.IsNullOrWhiteSpace(error.RequestId));
        Assert.Equal(error.RequestId, response.Headers.GetValues(RequestId.HeaderName).Single());
    }

    [Fact]
    public async Task PostInvalidItemReturnsUnifiedError()
    {
        await using var factory = new TestApiFactory();
        using var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/items", new CreateItemRequest("", -10m));

        await AssertStatus(response, HttpStatusCode.BadRequest, factory);
        var error = await response.Content.ReadFromJsonAsync<ErrorResponse>();

        Assert.NotNull(error);
        Assert.Equal("validation", error!.Code);
        Assert.False(string.IsNullOrWhiteSpace(error.Message));
        Assert.False(string.IsNullOrWhiteSpace(error.RequestId));
    }

    [Fact]
    public async Task LogsContainRequestIdAndElapsedTime()
    {
        await using var factory = new TestApiFactory();
        using var client = factory.CreateClient();

        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/items");
        request.Headers.Add(RequestId.HeaderName, "test-request-1");

        var response = await client.SendAsync(request);

        await AssertStatus(response, HttpStatusCode.OK, factory);

        var messages = factory.Logs.Entries.Select(x => x.Message).ToArray();
        Assert.Contains(messages, x => x.Contains("Запрос получен") && x.Contains("requestId=test-request-1"));
        Assert.Contains(messages, x => x.Contains("Ответ сформирован") && x.Contains("requestId=test-request-1"));
        Assert.Contains(messages, x => x.Contains("Время выполнения запроса") && x.Contains("elapsedMs="));
    }

    private static async Task AssertStatus(HttpResponseMessage response, HttpStatusCode expected, TestApiFactory factory)
    {
        if (response.StatusCode == expected)
            return;

        var body = await response.Content.ReadAsStringAsync();
        var logs = string.Join(Environment.NewLine, factory.Logs.Entries.Select(x => x.Message));

        Assert.Fail($"Expected {expected}, got {response.StatusCode}. Body: {body}. Logs: {logs}");
    }
}

internal sealed class TestApiFactory : WebApplicationFactory<Program>
{
    public TestLogSink Logs { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        var projectRoot = Path.GetFullPath(Path.Combine(
            AppContext.BaseDirectory,
            "..",
            "..",
            "..",
            "..",
            ".."));

        builder.UseContentRoot(projectRoot);
        builder.ConfigureLogging(logging =>
        {
            logging.ClearProviders();
            logging.AddProvider(new TestLoggerProvider(Logs));
        });
    }
}

internal sealed class TestLogSink
{
    private readonly ConcurrentQueue<CapturedLog> _entries = new();

    public IReadOnlyCollection<CapturedLog> Entries => _entries.ToArray();

    public void Add(CapturedLog entry) => _entries.Enqueue(entry);
}

internal sealed record CapturedLog(LogLevel Level, string Category, string Message);

internal sealed class TestLoggerProvider : ILoggerProvider
{
    private readonly TestLogSink _sink;

    public TestLoggerProvider(TestLogSink sink) => _sink = sink;

    public ILogger CreateLogger(string categoryName) => new TestLogger(categoryName, _sink);

    public void Dispose()
    {
    }
}

internal sealed class TestLogger : ILogger
{
    private readonly string _category;
    private readonly TestLogSink _sink;

    public TestLogger(string category, TestLogSink sink)
    {
        _category = category;
        _sink = sink;
    }

    public IDisposable BeginScope<TState>(TState state) where TState : notnull => NullScope.Instance;

    public bool IsEnabled(LogLevel logLevel) => true;

    public void Log<TState>(
        LogLevel logLevel,
        EventId eventId,
        TState state,
        Exception? exception,
        Func<TState, Exception?, string> formatter)
    {
        var message = formatter(state, exception);
        if (exception is not null)
            message = $"{message}{Environment.NewLine}{exception}";

        _sink.Add(new CapturedLog(logLevel, _category, message));
    }
}

internal sealed class NullScope : IDisposable
{
    public static NullScope Instance { get; } = new();

    public void Dispose()
    {
    }
}
