// Module Name: JwtAuthenticationFilter.cs
// Purpose: Web API Authentication Filter for validating JWT Bearer tokens.
// Description: Intercepts incoming HTTP requests, extracts the 'Authorization: Bearer <token>' header,
//              cryptographically validates the token, and attaches the resulting ClaimsPrincipal
//              to the request context for downstream role-based authorization.
// Author: Milan Bhadarka

using System;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Security.Claims;
using System.Security.Principal;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Http;
using System.Web.Http.Filters;
using BasicApiDemoFramework.Models;
using BasicApiDemoFramework.Services;

namespace BasicApiDemoFramework.Filters
{
    /// <summary>
    /// Authenticates requests by verifying JSON Web Token (JWT) Bearer credentials.
    /// </summary>
    public class JwtAuthenticationFilter : Attribute, IAuthenticationFilter
    {
        /// <summary>
        /// Gets a value indicating whether multiple filter instances are allowed.
        /// </summary>
        public bool AllowMultiple => false;

        /// <summary>
        /// Authenticates the request by examining the Authorization header.
        /// </summary>
        /// <remarks>
        /// Called from: Web API pipeline prior to controller action execution.
        /// Process Logic:
        /// 1. Reads the Authorization header from incoming HTTP request.
        /// 2. If missing or not Bearer scheme, leaves context unauthenticated (public endpoints can proceed).
        /// 3. Extracts JWT string and calls JwtTokenService.ValidateToken().
        /// 4. If token is valid, creates ClaimsPrincipal and sets context.Principal and Thread.CurrentPrincipal.
        /// 5. If token is invalid or expired, sets context.ErrorResult with 401 Unauthorized.
        /// </remarks>
        /// <param name="context">The authentication context.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>Completed asynchronous task.</returns>
        public Task AuthenticateAsync(HttpAuthenticationContext context, CancellationToken cancellationToken)
        {
            var request = context.Request;
            var authHeader = request.Headers.Authorization;

            // If no Authorization header or not Bearer, let request pass through
            // Downstream [Authorize] attributes will challenge if authentication is required.
            if (authHeader == null || !string.Equals(authHeader.Scheme, "Bearer", StringComparison.OrdinalIgnoreCase))
            {
                return Task.FromResult(0);
            }

            string token = authHeader.Parameter;
            if (string.IsNullOrWhiteSpace(token))
            {
                context.ErrorResult = new AuthenticationFailureResult("Missing Bearer token parameter.", request);
                return Task.FromResult(0);
            }

            ClaimsPrincipal? principal = JwtTokenService.ValidateToken(token);
            if (principal == null)
            {
                context.ErrorResult = new AuthenticationFailureResult("Invalid or expired JWT token.", request);
                return Task.FromResult(0);
            }

            // Successfully authenticated: attach ClaimsPrincipal to request context
            context.Principal = principal;
            Thread.CurrentPrincipal = principal;

            return Task.FromResult(0);
        }

        /// <summary>
        /// Adds authentication challenges to the response when unauthorized.
        /// </summary>
        /// <remarks>
        /// Called from: Web API pipeline after action execution.
        /// Process Logic:
        /// 1. Checks if response status code is 401 Unauthorized.
        /// 2. Attaches 'Www-Authenticate: Bearer' response header.
        /// </remarks>
        /// <param name="context">The authentication challenge context.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>Completed asynchronous task.</returns>
        public Task ChallengeAsync(HttpAuthenticationChallengeContext context, CancellationToken cancellationToken)
        {
            return Task.FromResult(0);
        }
    }

    /// <summary>
    /// Custom IHttpActionResult returning a standardized 401 JSON error envelope.
    /// </summary>
    public class AuthenticationFailureResult : IHttpActionResult
    {
        private readonly string _reasonPhrase;
        private readonly HttpRequestMessage _request;

        /// <summary>
        /// Initializes a new instance of the AuthenticationFailureResult class.
        /// </summary>
        /// <param name="reasonPhrase">Explanation for authentication failure.</param>
        /// <param name="request">Original HTTP request message.</param>
        public AuthenticationFailureResult(string reasonPhrase, HttpRequestMessage request)
        {
            _reasonPhrase = reasonPhrase;
            _request = request;
        }

        /// <summary>
        /// Generates the HTTP 401 Unauthorized response message.
        /// </summary>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>HttpResponseMessage containing standardized ApiResponse failure payload.</returns>
        public Task<HttpResponseMessage> ExecuteAsync(CancellationToken cancellationToken)
        {
            var errorPayload = ApiResponse<object>.Fail(_reasonPhrase, (int)HttpStatusCode.Unauthorized);
            var response = _request.CreateResponse(HttpStatusCode.Unauthorized, errorPayload);
            response.Headers.WwwAuthenticate.Add(new AuthenticationHeaderValue("Bearer"));
            return Task.FromResult(response);
        }
    }
}
