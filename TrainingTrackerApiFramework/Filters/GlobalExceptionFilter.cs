// Module Name: GlobalExceptionFilter.cs
// Purpose: Translates controller action exceptions into clean HTTP status codes and Response JSON.
// Description: Maps domain exceptions (ArgumentException -> 400, AuthenticationException -> 401,
//              UnauthorizedAccessException -> 403, KeyNotFoundException -> 404, InvalidOperationException -> 409)
//              into standardized Response { IsError = true, Message, Data }.
// Author: Milan Bhadarka

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Net;
using System.Net.Http;
using System.Security.Authentication;
using System.Web.Http.Filters;
using TrainingTrackerApiFramework.Models;

namespace TrainingTrackerApiFramework.Filters
{
    /// <summary>
    /// Captures unhandled controller exceptions and produces standardized Response error envelopes.
    /// </summary>
    public class GlobalExceptionFilter : ExceptionFilterAttribute
    {
        /// <summary>
        /// Maps controller exceptions to REST status codes without leaking internal stack traces.
        /// </summary>
        /// <remarks>
        /// Called from: ASP.NET Web API exception filter stage
        /// Process Logic:
        /// 1. Logs full exception details internally via Diagnostics Trace.
        /// 2. Maps known exception classes to 400/401/403/404/409 status codes.
        /// 3. Falls back to 500 Internal Server Error for unexpected runtime bugs.
        /// 4. Wraps failure message inside Response { IsError = true, Message, Data = null }.
        /// </remarks>
        /// <param name="context">Executed action context carrying thrown exception.</param>
        public override void OnException(HttpActionExecutedContext context)
        {
            Exception? ex = context.Exception;
            if (ex == null)
            {
                base.OnException(context);
                return;
            }

            Trace.TraceError($"[API EXCEPTION] {context.Request.Method} {context.Request.RequestUri} -> {ex}");

            HttpStatusCode statusCode = HttpStatusCode.InternalServerError;
            string message = "An unexpected server error occurred. Please contact the system administrator.";

            if (ex is ArgumentException || ex is FormatException)
            {
                statusCode = HttpStatusCode.BadRequest;
                message = ex.Message;
            }
            else if (ex is AuthenticationException)
            {
                statusCode = HttpStatusCode.Unauthorized;
                message = ex.Message;
            }
            else if (ex is UnauthorizedAccessException)
            {
                statusCode = HttpStatusCode.Forbidden;
                message = ex.Message;
            }
            else if (ex is KeyNotFoundException)
            {
                statusCode = HttpStatusCode.NotFound;
                message = ex.Message;
            }
            else if (ex is InvalidOperationException)
            {
                statusCode = HttpStatusCode.Conflict;
                message = ex.Message;
            }

            Response payload = Response.Error(message);
            context.Response = context.Request.CreateResponse(statusCode, payload);
        }
    }
}
