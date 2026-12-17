// Module Name: GlobalExceptionHandler.cs
// Purpose: Pipeline-wide IExceptionLogger and IExceptionHandler safety net for Web API 2.
// Description: Catches exceptions thrown outside controller actions (e.g. routing, formatters, or
//              message handlers) and formats them into standardized Response.Error JSON.
// Author: Milan Bhadarka

using System.Diagnostics;
using System.Net;
using System.Net.Http;
using System.Web.Http.ExceptionHandling;
using System.Web.Http.Results;
using TrainingTrackerApiFramework.Models;

namespace TrainingTrackerApiFramework.Filters
{
    /// <summary>
    /// Logs every unhandled pipeline exception across Web API 2.
    /// </summary>
    public class GlobalExceptionLogger : ExceptionLogger
    {
        /// <summary>
        /// Writes diagnostic trace entries for any unhandled pipeline exception.
        /// </summary>
        public override void Log(ExceptionLoggerContext context)
        {
            Trace.TraceError($"[PIPELINE LOGGER] {context.Request?.Method} {context.Request?.RequestUri} -> {context.Exception}");
        }
    }

    /// <summary>
    /// Authoritative fallback handler formatting pipeline-wide errors into standardized Response JSON.
    /// </summary>
    public class GlobalExceptionHandler : ExceptionHandler
    {
        /// <summary>
        /// Builds a standardized HTTP 500 Response envelope for pipeline-level exceptions.
        /// </summary>
        public override void Handle(ExceptionHandlerContext context)
        {
            Response payload = Response.Error("An unexpected pipeline error occurred. Please try again later.");
            HttpResponseMessage response = context.Request.CreateResponse(HttpStatusCode.InternalServerError, payload);
            context.Result = new ResponseMessageResult(response);
        }
    }
}
