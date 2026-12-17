// Module Name: RequestLoggingHandler.cs
// Purpose: Outer Web API DelegatingHandler for correlation IDs and execution timing logs.
// Description: Intercepts every incoming HTTP request and outgoing response across the entire
//              pipeline, injecting X-Correlation-Id and X-Elapsed-Ms diagnostic headers.
// Author: Milan Bhadarka

using System;
using System.Diagnostics;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace TrainingTrackerApiFramework.Handlers
{
    /// <summary>
    /// Outer HTTP message handler measuring latency and attaching correlation headers.
    /// </summary>
    public class RequestLoggingHandler : DelegatingHandler
    {
        /// <summary>
        /// Processes each HTTP request asynchronously, timing execution and tagging headers.
        /// </summary>
        /// <remarks>
        /// Called from: ASP.NET Web API message handler pipeline (configured in Startup.cs)
        /// Process Logic:
        /// 1. Generates or preserves a unique X-Correlation-Id identifier.
        /// 2. Starts Stopwatch and forwards request down the Web API pipeline.
        /// 3. Attaches X-Correlation-Id and X-Elapsed-Ms headers onto response and logs trace.
        /// </remarks>
        /// <param name="request">Incoming HTTP request message.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>Outgoing HTTP response message.</returns>
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            string correlationId = Guid.NewGuid().ToString("N").Substring(0, 12);
            var stopwatch = Stopwatch.StartNew();

            HttpResponseMessage response = await base.SendAsync(request, cancellationToken);

            stopwatch.Stop();
            response.Headers.TryAddWithoutValidation("X-Correlation-Id", correlationId);
            response.Headers.TryAddWithoutValidation("X-Elapsed-Ms", stopwatch.ElapsedMilliseconds.ToString());

            Trace.TraceInformation($"[HTTP {correlationId}] {request.Method} {request.RequestUri?.PathAndQuery} -> {(int)response.StatusCode} ({stopwatch.ElapsedMilliseconds} ms)");
            return response;
        }
    }
}
