// Module Name: JwtAuthenticationFilter.cs
// Purpose: Web API authentication filter validating JWT Bearer tokens via JwtHelper.
// Description: Extracts Authorization Bearer headers, validates signatures/claims via App.config-backed
//              JwtHelper, attaches ClaimsPrincipal, and returns standardized Response.Error on 401.
// Author: Milan Bhadarka

using System;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Http;
using System.Web.Http.Filters;
using TrainingTrackerApiFramework.Helpers;
using TrainingTrackerApiFramework.Models;

namespace TrainingTrackerApiFramework.Filters
{
    /// <summary>
    /// Authenticates incoming HTTP requests carrying JWT Bearer tokens.
    /// </summary>
    public class JwtAuthenticationFilter : Attribute, IAuthenticationFilter
    {
        /// <summary>
        /// Gets a value indicating whether multiple filter instances are allowed.
        /// </summary>
        public bool AllowMultiple => false;

        /// <summary>
        /// Validates the Bearer token on the request and populates ClaimsPrincipal.
        /// </summary>
        /// <remarks>
        /// Called from: Web API authentication pipeline stage
        /// Process Logic:
        /// 1. Permits requests without Bearer headers to pass through to [AllowAnonymous] or [Authorize].
        /// 2. Rejects malformed or missing token values with HTTP 401 Response.Error.
        /// 3. Validates token via JwtHelper and sets context.Principal &amp; Thread.CurrentPrincipal.
        /// </remarks>
        public Task AuthenticateAsync(HttpAuthenticationContext context, CancellationToken cancellationToken)
        {
            HttpRequestMessage request = context.Request;
            AuthenticationHeaderValue? authHeader = request.Headers.Authorization;

            if (authHeader == null || !string.Equals(authHeader.Scheme, "Bearer", StringComparison.OrdinalIgnoreCase))
            {
                return Task.FromResult(0);
            }

            string? token = authHeader.Parameter;
            if (string.IsNullOrWhiteSpace(token))
            {
                context.ErrorResult = new AuthenticationFailureResult("Missing Bearer token value.", request);
                return Task.FromResult(0);
            }

            ClaimsPrincipal? principal = JwtHelper.ValidateToken(token!);
            if (principal == null)
            {
                context.ErrorResult = new AuthenticationFailureResult("Invalid or expired JWT token.", request);
                return Task.FromResult(0);
            }

            context.Principal = principal;
            Thread.CurrentPrincipal = principal;
            return Task.FromResult(0);
        }

        /// <summary>
        /// Challenge hook for authentication pipeline.
        /// </summary>
        public Task ChallengeAsync(HttpAuthenticationChallengeContext context, CancellationToken cancellationToken)
        {
            return Task.FromResult(0);
        }
    }

    /// <summary>
    /// Produces a standardized HTTP 401 Response { IsError, Message, Data } result.
    /// </summary>
    public class AuthenticationFailureResult : IHttpActionResult
    {
        private readonly string _reason;
        private readonly HttpRequestMessage _request;

        /// <summary>
        /// Initializes a new AuthenticationFailureResult instance.
        /// </summary>
        public AuthenticationFailureResult(string reason, HttpRequestMessage request)
        {
            _reason = reason;
            _request = request;
        }

        /// <summary>
        /// Builds the HTTP 401 response carrying standardized Response.Error payload.
        /// </summary>
        public Task<HttpResponseMessage> ExecuteAsync(CancellationToken cancellationToken)
        {
            Response payload = Response.Error(_reason);
            HttpResponseMessage response = _request.CreateResponse(HttpStatusCode.Unauthorized, payload);
            response.Headers.WwwAuthenticate.Add(new AuthenticationHeaderValue("Bearer"));
            return Task.FromResult(response);
        }
    }
}
