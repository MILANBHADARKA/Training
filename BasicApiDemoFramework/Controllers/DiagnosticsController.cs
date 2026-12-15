// Module Name: DiagnosticsController.cs
// Purpose: Web API Controller for testing diagnostics, global exception filters, and HTTP caching.
// Description: Exposes specialized endpoints for evaluating API behavior under fault conditions,
//              simulating unhandled exceptions, testing HTTP 304 conditional caching, and inspecting
//              build environment metadata.
// Author: Milan Bhadarka

using System;
using System.Collections.Generic;
using System.Web.Http;
using BasicApiDemoFramework.Data;
using BasicApiDemoFramework.Filters;
using BasicApiDemoFramework.Models;
using BasicApiDemoFramework.Services;

namespace BasicApiDemoFramework.Controllers
{
    /// <summary>
    /// Provides diagnostic utility endpoints for verifying exception handling, caching, and runtime configuration.
    /// </summary>
    [RoutePrefix("api/v1/diagnostics")]
    public class DiagnosticsController : ApiController
    {
        /// <summary>
        /// Intentionally throws an unhandled InvalidOperationException to test GlobalExceptionFilter.
        /// </summary>
        /// <remarks>
        /// Called from: Postman, Browser
        /// Process Logic:
        /// 1. Immediately throws an InvalidOperationException.
        /// 2. Bypasses standard return; caught by GlobalExceptionFilter.
        /// 3. Filter outputs a standardized JSON ApiResponse with status 400/500 instead of crashing.
        /// </remarks>
        /// <returns>Never returns; throws exception.</returns>
        [HttpGet]
        [Route("throw-exception")]
        [AllowAnonymous]
        public IHttpActionResult ThrowUnhandledException()
        {
            throw new InvalidOperationException("Simulated unhandled operational exception for GlobalExceptionFilter testing.");
        }

        /// <summary>
        /// Intentionally throws a KeyNotFoundException to verify 404 JSON translation.
        /// </summary>
        /// <remarks>
        /// Called from: Postman, Browser
        /// Process Logic:
        /// 1. Throws KeyNotFoundException.
        /// 2. GlobalExceptionFilter intercepts and maps to HTTP 404 Not Found.
        /// </remarks>
        /// <returns>Never returns; throws exception.</returns>
        [HttpGet]
        [Route("not-found-exception")]
        [AllowAnonymous]
        public IHttpActionResult ThrowNotFoundException()
        {
            throw new KeyNotFoundException("Simulated missing resource exception for 404 filter test.");
        }

        /// <summary>
        /// Returns cached payload with Cache-Control and MD5 ETag headers.
        /// </summary>
        /// <remarks>
        /// Called from: Postman, Browser
        /// Process Logic:
        /// 1. Decorated with [HttpCache(DurationSeconds = 45)].
        /// 2. Returns current server time and random payload.
        /// 3. Filter attaches Cache-Control: max-age=45 and ETag header.
        /// 4. Sending subsequent request with 'If-None-Match' will return HTTP 304 Not Modified.
        /// </remarks>
        /// <returns>ApiResponse containing cached payload and timestamps.</returns>
        [HttpGet]
        [Route("cached-data")]
        [AllowAnonymous]
        [HttpCache(DurationSeconds = 45, IsPublic = true)]
        public IHttpActionResult GetCachedData()
        {
            var cachedEnvelope = CacheService.GetOrSet("diag_cached_data", () =>
            {
                var data = new
                {
                    Title = "HTTP Caching & ETag Demonstration",
                    GeneratedAt = DateTime.UtcNow,
                    Explanation = "First call returns 200 OK + ETag. Subsequent calls with 'If-None-Match' return 304 Not Modified."
                };
                return ApiResponse<object>.Ok(data, "Data returned with HTTP Cache-Control and ETag headers.");
            }, durationSeconds: 45);

            return Ok(cachedEnvelope);
        }

        /// <summary>
        /// Returns system diagnostic and runtime compilation details.
        /// </summary>
        /// <remarks>
        /// Called from: Admin diagnostics dashboard
        /// Process Logic:
        /// 1. Gathers environment machine name, OS version, and CLR runtime version.
        /// 2. Uses conditional compilation (#if DEBUG) to report active build configuration.
        /// 3. Returns system info in ApiResponse envelope.
        /// </remarks>
        /// <returns>ApiResponse with server diagnostic details.</returns>
        [HttpGet]
        [Route("info")]
        [AllowAnonymous]
        public IHttpActionResult GetSystemInfo()
        {
            string buildConfiguration = "Unknown";
#if DEBUG
            buildConfiguration = "DEBUG (Compiler optimizations disabled, symbols included)";
#else
            buildConfiguration = "RELEASE (Compiler optimizations enabled for production)";
#endif

            var info = new
            {
                Application = "Basic API (.NET Framework 4.8 Training Demo)",
                Author = "Milan Bhadarka",
                BuildConfiguration = buildConfiguration,
                ClrVersion = Environment.Version.ToString(),
                OperatingSystem = Environment.OSVersion.ToString(),
                Database = "training_demo_api_db (MySQL)",
                ServerTime = DateTime.UtcNow
            };

            return Ok(ApiResponse<object>.Ok(info, "Server diagnostic details loaded successfully."));
        }
    }
}
