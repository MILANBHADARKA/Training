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

        /// <summary>
        /// Initializes GlobalExceptionHandler with structured logger.
        /// </summary>
        /// <param name="logger">Logger used to capture unhandled exceptions with CorrelationId scope.</param>
        public GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger)
        {
            _logger = logger;
        }

        /// <summary>
        /// Attempts to convert any unhandled pipeline or action exception into Response JSON.
        /// </summary>
        /// <remarks>
        /// Called from: ASP.NET Core UseExceptionHandler() middleware
        /// Process Logic:
        /// 1. Maps domain/binding exceptions to 400, 401, 403, 404, 409, or 500 status codes.
        /// 2. Logs structured error entry (including CorrelationId scope from middleware).
        /// 3. Writes standardized Response.Error JSON payload to HttpResponse.
        /// </remarks>
        /// <param name="httpContext">Current HTTP context.</param>
        /// <param name="exception">Unhandled exception instance.</param>
        /// <param name="cancellationToken">Request abort cancellation token.</param>
        /// <returns>True indicating the exception was handled.</returns>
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
