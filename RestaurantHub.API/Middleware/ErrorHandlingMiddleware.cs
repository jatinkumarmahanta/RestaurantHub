using System.Data.Common;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace RestaurantHub.API.Middleware;

public sealed class ErrorHandlingMiddleware(RequestDelegate next, ILogger<ErrorHandlingMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
        {
            // The caller disconnected. There is no response left to send.
            if (!context.Response.HasStarted)
                context.Response.StatusCode = StatusCodes.Status499ClientClosedRequest;
        }
        catch (Exception error) when (!context.Response.HasStarted)
        {
            var (status, message) = error switch
            {
                BadHttpRequestException bad => (bad.StatusCode, "The request could not be processed."),
                DbUpdateConcurrencyException => (409, "This record has changed. Refresh and try again."),
                RetryLimitExceededException or TimeoutException or DbException { IsTransient: true }
                    => (503, "The service is temporarily unavailable. Please check your request status shortly."),
                _ => (500, "Something went wrong. Please contact support if the problem continues.")
            };

            var traceId = context.TraceIdentifier;
            logger.Log(status >= 500 ? LogLevel.Error : LogLevel.Warning, error,
                "Request {Method} {Path} failed with {StatusCode}. Trace ID {TraceId}",
                context.Request.Method, context.Request.Path, status, traceId);

            var response = context.Response;
            response.Clear();
            response.StatusCode = status;
            response.Headers.CacheControl = "no-store";
            var problem = new ProblemDetails
            {
                Status = status,
                Title = Microsoft.AspNetCore.WebUtilities.ReasonPhrases.GetReasonPhrase(status),
                Detail = message,
                Extensions =
                {
                    ["traceId"] = traceId,
                    // The React client reads message for API errors.
                    ["message"] = message
                }
            };

            await response.WriteAsJsonAsync(problem, options: null,
                contentType: "application/problem+json", cancellationToken: context.RequestAborted);
        }
    }
}
