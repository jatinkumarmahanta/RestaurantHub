using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using RestaurantHub.API.Middleware;
using Xunit;

namespace RestaurantHub.API.Tests;

public class ErrorHandlingMiddlewareTests
{
    private static ErrorHandlingMiddleware Handler(RequestDelegate next) =>
        new(next, NullLogger<ErrorHandlingMiddleware>.Instance);

    [Theory]
    [InlineData(413)]
    [InlineData(409)]
    [InlineData(503)]
    [InlineData(500)]
    public async Task ReturnsSafeProblemDetails(int status)
    {
        var context = new DefaultHttpContext();
        using var body = new MemoryStream();
        context.Response.Body = body;
        context.Response.ContentLength = 42;
        const string secret = "internal database details";
        Exception error = status switch
        {
            413 => new BadHttpRequestException(secret, 413),
            409 => new DbUpdateConcurrencyException(secret),
            503 => new TimeoutException(secret),
            _ => new InvalidOperationException(secret)
        };

        await Handler(_ => throw error).InvokeAsync(context);

        Assert.Equal(status, context.Response.StatusCode);
        Assert.Null(context.Response.ContentLength);
        Assert.StartsWith("application/problem+json", context.Response.ContentType);
        Assert.Equal("no-store", context.Response.Headers.CacheControl.ToString());
        using var json = JsonDocument.Parse(body.ToArray());
        var problem = json.RootElement;
        Assert.Equal(status, problem.GetProperty("status").GetInt32());
        Assert.Equal(context.TraceIdentifier, problem.GetProperty("traceId").GetString());
        Assert.Equal(problem.GetProperty("detail").GetString(), problem.GetProperty("message").GetString());
        Assert.DoesNotContain(secret, problem.GetRawText());
    }

    [Fact]
    public async Task PreservesHandledErrors()
    {
        var context = new DefaultHttpContext();
        await Handler(c =>
        {
            c.Response.StatusCode = 422;
            return Task.CompletedTask;
        }).InvokeAsync(context);
        Assert.Equal(422, context.Response.StatusCode);
    }

    [Fact]
    public async Task DisconnectDoesNotWriteAnErrorBody()
    {
        var context = new DefaultHttpContext { RequestAborted = new CancellationToken(true) };
        using var body = new MemoryStream();
        context.Response.Body = body;
        await Handler(_ => throw new OperationCanceledException()).InvokeAsync(context);
        Assert.Equal(499, context.Response.StatusCode);
        Assert.Equal(0, body.Length);
    }

    private sealed class StartedResponse : HttpResponseFeature
    {
        public override bool HasStarted => true;
    }

    [Fact]
    public async Task DoesNotReplaceAnInProgressResponse()
    {
        var context = new DefaultHttpContext();
        context.Features.Set<IHttpResponseFeature>(new StartedResponse());
        var handler = Handler(_ => throw new IOException());
        await Assert.ThrowsAsync<IOException>(() => handler.InvokeAsync(context));
    }
}
