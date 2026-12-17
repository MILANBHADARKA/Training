// Module Name: CLDiagnosticsController.cs
// Purpose: Diagnostic endpoints verifying conditional compilation, HTTP caching, and exception filters.
// Description: Demonstrates #if DEBUG build inspection, GlobalExceptionFilter mappings (404 / 409 / 500),
//              and MD5 ETag conditional GET (304 Not Modified) behavior.
// Author: Milan Bhadarka

using System;
using System.Collections.Generic;
using System.Web.Http;
using TrainingTrackerApiFramework.Filters;
using TrainingTrackerApiFramework.Helpers;
using TrainingTrackerApiFramework.Models;

namespace TrainingTrackerApiFramework.Controllers
{
    /// <summary>
    /// Diagnostic utility controller for health checks, cache verification, and exception filter demos.
    /// </summary>
    [RoutePrefix("api/v1/diagnostics")]
    public class CLDiagnosticsController : ApiController
    {
        /// <summary>
        /// Returns active build configuration (#if DEBUG), database target, and CLR info.
        /// </summary>
        [HttpGet]
        [Route("info")]
        [AllowAnonymous]
        public IHttpActionResult GetInfo()
        {
#if DEBUG
            string configMode = "DEBUG (Symbols loaded, optimizations disabled)";
#else
            string configMode = "RELEASE (Optimizations enabled for production)";
#endif

            var info = new
            {
                Application = "TrainingTrackerApiFramework (.NET Framework 4.8)",
                Architecture = "Company N-Tier (CL*Controller -> BL* -> Db* + App.config + PBKDF2)",
                Author = "Milan Bhadarka",
                BuildConfiguration = configMode,
                Database = AppConfigHelper.GetTargetDatabaseName(),
                ServerTimeUtc = DateTime.UtcNow
            };

            return Ok(Response.Success(info, "Diagnostic details loaded successfully."));
        }

        /// <summary>
        /// Returns cached payload with Cache-Control and MD5 ETag headers for 304 Not Modified tests.
        /// </summary>
        [HttpGet]
        [Route("cached-data")]
        [AllowAnonymous]
        [HttpCache(DurationSeconds = 45, IsPublic = true)]
        public IHttpActionResult GetCachedPayload()
        {
            var payload = CacheHelper.GetOrSet("diagnostics_cached_sample", () => new
            {
                Message = "Send the returned ETag header back in 'If-None-Match' to receive HTTP 304 Not Modified.",
                GeneratedAtUtc = DateTime.UtcNow
            }, durationSeconds: 45);

            return Ok(Response.Success(payload, "Cached response generated."));
        }

        /// <summary>
        /// Simulates KeyNotFoundException translated to HTTP 404 by GlobalExceptionFilter.
        /// </summary>
        [HttpGet]
        [Route("not-found-exception")]
        [AllowAnonymous]
        public IHttpActionResult ThrowNotFound()
        {
            throw new KeyNotFoundException("Simulated missing entity translated to 404 Not Found.");
        }

        /// <summary>
        /// Simulates an unhandled System.Exception translated to HTTP 500 without leaking stack traces.
        /// </summary>
        [HttpGet]
        [Route("unhandled-exception")]
        [AllowAnonymous]
        public IHttpActionResult ThrowServerException()
        {
            throw new Exception("Simulated unexpected failure captured safely by GlobalExceptionFilter.");
        }
    }
}
