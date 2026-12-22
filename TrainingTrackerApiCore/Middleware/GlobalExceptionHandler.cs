// Module Name: GlobalExceptionHandler.cs
// Purpose: Modern .NET 8 IExceptionHandler translating exceptions into standardized Response JSON.
// Description: Maps domain exceptions (400/401/403/404/409/500) cleanly across both Controllers
//              and Minimal APIs, while preserving CorrelationId diagnostics in structured logs.
// Author: Milan Bhadarka

using System.Security.Authentication;
using Microsoft.AspNetCore.Diagnostics;
using TrainingTrackerApiCore.Models;

namespace TrainingTrackerApiCore.Middleware
{
    /// <summary>
    /// Centralized exception handler registered via builder.Services.AddExceptionHandler&lt;T&gt;().
    /// </summary>
    public class GlobalExceptionHandler : IExceptionHandler
    {
        private readonly ILogger<GlobalExceptionHandler> _logger;

        public GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger)
        {
            _logger = logger;
        }

        /// <summary>
        /// Attempts to convert any unhandled pipeline or action exception into Response JSON.
        /// </summary>
        public async ValueTask<bool> TryHandleAsync(
            HttpContext httpContext,
            Exception exception,
            CancellationToken cancellationToken)
        {
            (int statusCode, string message) = exception switch
            {
                BadHttpRequestException badReq => (badReq.StatusCode, badReq.Message),
                ArgumentException or FormatException => (StatusCodes.Status400BadRequest, exception.Message),
                AuthenticationException => (StatusCodes.Status401Unauthorized, exception.Message),
                UnauthorizedAccessException => (StatusCodes.Status403Forbidden, exception.Message),
                KeyNotFoundException => (StatusCodes.Status404NotFound, exception.Message),
                InvalidOperationException => (StatusCodes.Status409Conflict, exception.Message),
                _ => (StatusCodes.Status500InternalServerError, "An unexpected server error occurred. Please contact the administrator.")
            };

            _logger.LogError(exception, "Unhandled exception on {Method} {Path} mapped to {StatusCode}",
                httpContext.Request.Method, httpContext.Request.Path.Value, statusCode);

            httpContext.Response.StatusCode = statusCode;
            await httpContext.Response.WriteAsJsonAsync(Response.Error(message), cancellationToken);
            return true;
        }
    }
}
