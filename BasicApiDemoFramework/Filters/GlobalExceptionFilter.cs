// Module Name: GlobalExceptionFilter.cs
// Purpose: Centralized exception filter for capturing unhandled controller exceptions.
// Description: Converts unhandled exceptions into standardized ApiResponse JSON payloads with
//              appropriate HTTP status codes (400, 403, 404, 500), preventing raw runtime
//              stack traces from leaking to API consumers.
// Author: Milan Bhadarka

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Net;
using System.Net.Http;
using System.Web.Http.Filters;
using BasicApiDemoFramework.Models;

namespace BasicApiDemoFramework.Filters
{
    /// <summary>
    /// Global exception filter that catches unhandled exceptions in controller action pipelines.
    /// </summary>
    public class GlobalExceptionFilter : ExceptionFilterAttribute
    {
        /// <summary>
        /// Handles exceptions thrown during action execution.
        /// </summary>
        /// <remarks>
        /// Called from: ASP.NET Web API pipeline when an unhandled exception occurs.
        /// Process Logic:
        /// 1. Intercepts the unhandled Exception from actionExecutedContext.
        /// 2. Logs the exception to diagnostics trace.
        /// 3. Maps exception type to corresponding HTTP status code (400, 404, 403, 500).
        /// 4. Generates a standardized ApiResponse JSON error envelope.
        /// 5. Assigns response to context, completing the request gracefully.
        /// </remarks>
        /// <param name="actionExecutedContext">Context containing the request and thrown exception.</param>
        public override void OnException(HttpActionExecutedContext actionExecutedContext)
        {
            var exception = actionExecutedContext.Exception;
            if (exception == null)
            {
                base.OnException(actionExecutedContext);
                return;
            }

            // Log the exception internally for developer diagnosis
            Trace.TraceError($"[API ERROR] {actionExecutedContext.Request.Method} {actionExecutedContext.Request.RequestUri} - {exception}");

            HttpStatusCode statusCode = HttpStatusCode.InternalServerError;
            string userMessage = "An unexpected server error occurred. Please contact the administrator.";

            if (exception is ArgumentException || exception is FormatException)
            {
                statusCode = HttpStatusCode.BadRequest;
                userMessage = exception.Message;
            }
            else if (exception is KeyNotFoundException)
            {
                statusCode = HttpStatusCode.NotFound;
                userMessage = exception.Message;
            }
            else if (exception is UnauthorizedAccessException)
            {
                statusCode = HttpStatusCode.Forbidden;
                userMessage = "Access is denied for this resource.";
            }

            var errorResponse = ApiResponse<object>.Fail(
                userMessage,
                (int)statusCode,
                new List<string> { exception.Message }
            );

            actionExecutedContext.Response = actionExecutedContext.Request.CreateResponse(statusCode, errorResponse);
        }
    }
}
