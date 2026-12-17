// Module Name: Response.cs
// Purpose: Standardized company API response envelope across all Web API endpoints.
// Description: Defines Response { IsError, Message, Data } matching company architecture rules so
//              every REST endpoint and global exception filter returns a uniform JSON shape.
// Author: Milan Bhadarka

namespace TrainingTrackerApiFramework.Models
{
    /// <summary>
    /// Standardized JSON response envelope containing IsError, Message, and Data.
    /// </summary>
    public class Response
    {
        /// <summary>
        /// Gets or sets a value indicating whether an error occurred.
        /// </summary>
        public bool IsError { get; set; }

        /// <summary>
        /// Gets or sets a human-readable summary or error message.
        /// </summary>
        public string Message { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the response payload object.
        /// </summary>
        public object? Data { get; set; }

        /// <summary>
        /// Creates a standardized success Response envelope.
        /// </summary>
        /// <remarks>
        /// Called from: CL*Controllers
        /// Process Logic:
        /// 1. Sets IsError = false and assigns Data and Message.
        /// </remarks>
        /// <param name="data">Payload object.</param>
        /// <param name="message">Success summary message.</param>
        /// <returns>Success Response instance.</returns>
        public static Response Success(object? data, string message = "Request completed successfully.")
        {
            return new Response
            {
                IsError = false,
                Message = message,
                Data = data
            };
        }

        /// <summary>
        /// Creates a standardized error Response envelope.
        /// </summary>
        /// <remarks>
        /// Called from: GlobalExceptionFilter, GlobalExceptionHandler, AuthenticationFailureResult, CL*Controllers
        /// Process Logic:
        /// 1. Sets IsError = true and attaches error Message and optional diagnostic data.
        /// </remarks>
        /// <param name="message">Failure description.</param>
        /// <param name="data">Optional structured error details.</param>
        /// <returns>Error Response instance.</returns>
        public static Response Error(string message, object? data = null)
        {
            return new Response
            {
                IsError = true,
                Message = message,
                Data = data
            };
        }
    }
}
