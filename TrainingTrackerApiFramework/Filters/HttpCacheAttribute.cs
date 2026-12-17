// Module Name: HttpCacheAttribute.cs
// Purpose: HTTP Caching action filter adding Cache-Control headers, MD5 ETags, and 304 Not Modified.
// Description: Emits client/proxy caching directives and compares incoming If-None-Match ETags
//              to avoid redundant payload transfer when data has not changed.
// Author: Milan Bhadarka

using System;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Web.Http.Filters;

namespace TrainingTrackerApiFramework.Filters
{
    /// <summary>
    /// Applies HTTP Cache-Control headers and conditional MD5 ETag revalidation to GET responses.
    /// </summary>
    public class HttpCacheAttribute : ActionFilterAttribute
    {
        /// <summary>
        /// Gets or sets cache freshness lifetime in seconds.
        /// </summary>
        public int DurationSeconds { get; set; } = 60;

        /// <summary>
        /// Gets or sets whether shared proxies/CDNs may cache the response (public vs private).
        /// </summary>
        public bool IsPublic { get; set; } = false;

        /// <summary>
        /// Attaches Cache-Control + ETag headers and returns HTTP 304 Not Modified when If-None-Match matches.
        /// </summary>
        /// <remarks>
        /// Called from: Web API action filter pipeline after action completes
        /// Process Logic:
        /// 1. Guards GET requests with success status codes.
        /// 2. Adds Cache-Control header with MaxAge and Public/Private flags.
        /// 3. Computes MD5 hash of serialized response bytes as EntityTagHeaderValue.
        /// 4. Compares with request If-None-Match header and returns 304 Not Modified on match.
        /// </remarks>
        public override void OnActionExecuted(HttpActionExecutedContext context)
        {
            HttpRequestMessage request = context.Request;
            HttpResponseMessage? response = context.Response;

            if (request.Method != HttpMethod.Get || response == null || !response.IsSuccessStatusCode)
            {
                base.OnActionExecuted(context);
                return;
            }

            response.Headers.CacheControl = new CacheControlHeaderValue
            {
                MaxAge = TimeSpan.FromSeconds(DurationSeconds),
                Public = IsPublic,
                Private = !IsPublic,
                MustRevalidate = true
            };

            if (response.Content != null)
            {
                byte[] bytes = response.Content.ReadAsByteArrayAsync().Result;
                using (var md5 = MD5.Create())
                {
                    byte[] hash = md5.ComputeHash(bytes);
                    string etagValue = $"\"{Convert.ToBase64String(hash)}\"";
                    response.Headers.ETag = new EntityTagHeaderValue(etagValue);

                    EntityTagHeaderValue? clientTag = request.Headers.IfNoneMatch.FirstOrDefault();
                    if (clientTag != null)
                    {
                        string normalizedClient = clientTag.Tag?.Trim('\"', ' ') ?? string.Empty;
                        string normalizedServer = etagValue.Trim('\"', ' ');

                        if (string.Equals(normalizedClient, normalizedServer, StringComparison.OrdinalIgnoreCase))
                        {
                            HttpResponseMessage notModified = request.CreateResponse(HttpStatusCode.NotModified);
                            notModified.Headers.ETag = response.Headers.ETag;
                            notModified.Headers.CacheControl = response.Headers.CacheControl;
                            context.Response = notModified;
                        }
                    }
                }
            }

            base.OnActionExecuted(context);
        }
    }
}
