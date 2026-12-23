// Module Name: CorrelationIdMiddleware.cs
// Purpose: Custom ASP.NET Core middleware for Correlation IDs, latency logging, and Metrics.
// Description: Stamps X-Correlation-Id and X-Elapsed-Ms headers, attaches ILogger BeginScope with
//              CorrelationId across every layer, and records latency metrics in ApiMetrics.
// Author: Milan Bhadarka

using System.Diagnostics;
using TrainingTrackerApiCore.Helpers;

namespace TrainingTrackerApiCore.Middleware
{
    /// <summary>
    /// Custom middleware correlating logs and recording execution metrics for every HTTP request.
    /// </summary>
    public class CorrelationIdMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<CorrelationIdMiddleware> _logger;
        private readonly ApiMetrics _metrics;

        /// <summary>
        /// Initializes CorrelationIdMiddleware with next delegate, structured logger, and ApiMetrics.
        /// </summary>
        /// <param name="next">Next middleware in the HTTP request pipeline.</param>
        /// <param name="logger">Structured logger for HTTP summary entries.</param>
        /// <param name="metrics">Application metrics recorder.</param>
        public CorrelationIdMiddleware(
            RequestDelegate next,
            ILogger<CorrelationIdMiddleware> logger,
            ApiMetrics metrics)
        {
            _next = next;
            _logger = logger;
            _metrics = metrics;
        }

        /// <summary>
        /// Executes before and after downstream middlewares/endpoints.
        /// </summary>
        /// <remarks>
        /// Called from: ASP.NET Core HTTP request pipeline (Program.cs)
        /// Process Logic:
        /// 1. Reads incoming X-Correlation-Id header or generates a 12-char ID.
        /// 2. Registers OnStarting callback to stamp X-Correlation-Id and X-Elapsed-Ms response headers.
        /// 3. Opens ILogger BeginScope with CorrelationId, awaits next middleware, then records metrics and log.
        /// </remarks>
        /// <param name="context">Current HTTP context.</param>
        public async Task InvokeAsync(HttpContext context)
        {
            string correlationId = context.Request.Headers["X-Correlation-Id"].FirstOrDefault()
                                   ?? Guid.NewGuid().ToString("N")[..12];

            context.Items["CorrelationId"] = correlationId;
            context.TraceIdentifier = correlationId;

            var sw = Stopwatch.StartNew();
            context.Response.OnStarting(() =>
            {
                context.Response.Headers["X-Correlation-Id"] = correlationId;
                context.Response.Headers["X-Elapsed-Ms"] = sw.ElapsedMilliseconds.ToString();
                return Task.CompletedTask;
            });

            using (_logger.BeginScope(new Dictionary<string, object> { ["CorrelationId"] = correlationId }))
            {
                await _next(context);
                sw.Stop();

                _metrics.RecordRequest(context.Request.Method, context.Response.StatusCode, sw.Elapsed.TotalMilliseconds);
                _logger.LogInformation("HTTP {Method} {Path} responded {StatusCode} in {ElapsedMs} ms",
                    context.Request.Method,
                    context.Request.Path.Value,
                    context.Response.StatusCode,
                    sw.ElapsedMilliseconds);
            }
        }
    }
}
