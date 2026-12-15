// Module Name: HttpCacheFilter.cs
// Purpose: HTTP Caching Action Filter for client-side and CDN response caching.
// Description: Adds Cache-Control max-age headers, generates cryptographic MD5 ETags,
//              and evaluates conditional 'If-None-Match' requests to return HTTP 304 Not Modified.
// Author: Milan Bhadarka

using System;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Web.Http.Controllers;
using System.Web.Http.Filters;

namespace BasicApiDemoFramework.Filters
{
    /// <summary>
    /// Action filter that applies HTTP Cache-Control and ETag headers to successful GET responses.
    /// </summary>
    public class HttpCacheAttribute : ActionFilterAttribute
    {
        /// <summary>
        /// Gets or sets cache expiration duration in seconds.
        /// </summary>
        public int DurationSeconds { get; set; } = 60;

        /// <summary>
        /// Gets or sets whether cache is public (shared across proxies) or private to the caller.
        /// </summary>
        public bool IsPublic { get; set; } = false;

        /// <summary>
        /// Executes after action method completes and attaches HTTP caching headers.
        /// </summary>
        /// <remarks>
        /// Called from: Web API pipeline after action method returns response.
        /// Process Logic:
        /// 1. Verifies request method is GET and response returned success (200 OK).
        /// 2. Sets Cache-Control header with MaxAge and Public/Private directive.
        /// 3. Computes MD5 hash from response body to form an ETag.
        /// 4. Inspects incoming 'If-None-Match' header; if matched, replaces response with 304 Not Modified.
        /// </remarks>
        /// <param name="actionExecutedContext">Context containing request and executed response.</param>
        public override void OnActionExecuted(HttpActionExecutedContext actionExecutedContext)
        {
            var request = actionExecutedContext.Request;
            var response = actionExecutedContext.Response;

            if (request.Method != HttpMethod.Get || response == null || !response.IsSuccessStatusCode)
            {
                base.OnActionExecuted(actionExecutedContext);
                return;
            }

            // 1. Set Cache-Control header
            response.Headers.CacheControl = new CacheControlHeaderValue
            {
                MaxAge = TimeSpan.FromSeconds(DurationSeconds),
                Public = IsPublic,
                Private = !IsPublic,
                MustRevalidate = true
            };

            // 2. Generate MD5 ETag from response content
            if (response.Content != null)
            {
                byte[] contentBytes = response.Content.ReadAsByteArrayAsync().Result;
                using (var md5 = MD5.Create())
                {
                    byte[] hash = md5.ComputeHash(contentBytes);
                    string etagValue = $"\"{Convert.ToBase64String(hash)}\"";
                    response.Headers.ETag = new EntityTagHeaderValue(etagValue);

                    // 3. Evaluate conditional If-None-Match request
                    var ifNoneMatch = request.Headers.IfNoneMatch.FirstOrDefault();
                    if (ifNoneMatch != null)
                    {
                        string clientTag = ifNoneMatch.Tag?.Trim('\"', ' ') ?? string.Empty;
                        string serverTag = etagValue.Trim('\"', ' ');

                        if (string.Equals(clientTag, serverTag, StringComparison.OrdinalIgnoreCase))
                        {
                            // Content hasn't changed: return 304 Not Modified with zero content bytes
                            var notModifiedResponse = request.CreateResponse(HttpStatusCode.NotModified);
                            notModifiedResponse.Headers.ETag = response.Headers.ETag;
                            notModifiedResponse.Headers.CacheControl = response.Headers.CacheControl;
                            actionExecutedContext.Response = notModifiedResponse;
                        }
                    }
                }
            }

            base.OnActionExecuted(actionExecutedContext);
        }
    }
}
