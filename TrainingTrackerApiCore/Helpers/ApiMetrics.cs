// Module Name: ApiMetrics.cs
// Purpose: Custom application metrics tracker using System.Diagnostics.Metrics.Meter.
// Description: Registered as a Singleton in DI to record HTTP request counts, login attempts,
//              and request duration histograms compatible with OpenTelemetry and dotnet-counters.
// Author: Milan Bhadarka

using System.Diagnostics.Metrics;

namespace TrainingTrackerApiCore.Helpers
{
    /// <summary>
    /// Exposes built-in .NET Core counters and latency histograms for API observability.
    /// </summary>
    public class ApiMetrics
    {
        public const string MeterName = "TrainingTrackerApiCore.Metrics";

        private readonly Counter<long> _requestCounter;
        private readonly Counter<long> _loginSuccessCounter;
        private readonly Counter<long> _reconcileCounter;
        private readonly Histogram<double> _requestDurationMs;

        /// <summary>
        /// Initializes the Meter and instruments.
        /// </summary>
        public ApiMetrics(IMeterFactory meterFactory)
        {
            Meter meter = meterFactory.Create(MeterName);
            _requestCounter = meter.CreateCounter<long>("api.requests.total", description: "Total HTTP requests processed");
            _loginSuccessCounter = meter.CreateCounter<long>("auth.logins.success", description: "Successful user logins");
            _reconcileCounter = meter.CreateCounter<long>("progress.reconciliations.total", description: "Completed reconciliation reviews");
            _requestDurationMs = meter.CreateHistogram<double>("api.request.duration.ms", unit: "ms", description: "Request latency histogram");
        }

        /// <summary>
        /// Records a completed HTTP request count and duration.
        /// </summary>
        public void RecordRequest(string method, int statusCode, double elapsedMs)
        {
            _requestCounter.Add(1, new KeyValuePair<string, object?>("method", method), new KeyValuePair<string, object?>("status", statusCode));
            _requestDurationMs.Record(elapsedMs, new KeyValuePair<string, object?>("method", method));
        }

        /// <summary>
        /// Increments the successful login metric counter.
        /// </summary>
        public void RecordLoginSuccess(string roleName)
        {
            _loginSuccessCounter.Add(1, new KeyValuePair<string, object?>("role", roleName));
        }

        /// <summary>
        /// Increments the reconciliation review counter.
        /// </summary>
        public void RecordReconciliation(string tier, string decision)
        {
            _reconcileCounter.Add(1, new KeyValuePair<string, object?>("tier", tier), new KeyValuePair<string, object?>("decision", decision));
        }
    }
}
