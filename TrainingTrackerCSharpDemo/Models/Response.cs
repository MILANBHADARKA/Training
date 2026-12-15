// Module Name: Response.cs
// Purpose: Standardized company response wrapper for all controller and service operations.
// Description: Follows the RKIT standard Response structure containing IsError, Message, and Data
//              so every controller endpoint returns a consistent contract to callers.
// Author: Milan Bhadarka

namespace TrainingTrackerCSharpDemo.Models
{
    /// <summary>
    /// Represents the standardized operation response envelope across all Controllers and BL classes.
    /// </summary>
    public class Response
    {
        /// <summary>
        /// Gets or sets a value indicating whether an error or validation failure occurred.
        /// </summary>
        public bool IsError { get; set; }

        /// <summary>
        /// Gets or sets a human-readable status or error message.
        /// </summary>
        public string Message { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the payload data returned by the operation.
        /// </summary>
        public object? Data { get; set; }

        /// <summary>
        /// Builds a successful Response object.
        /// </summary>
        /// <remarks>
        /// Called from: CL Controllers and BL classes
        /// Process Logic:
        /// 1. Sets IsError = false.
        /// 2. Populates Message and Data payload.
        /// </remarks>
        /// <param name="data">Payload object returned to caller.</param>
        /// <param name="message">Success message.</param>
        /// <returns>Initialized success Response instance.</returns>
        public static Response Success(object? data, string message = "Operation completed successfully.")
        {
            return new Response
            {
                IsError = false,
                Message = message,
                Data = data
            };
        }

        /// <summary>
        /// Builds a failure Response object.
        /// </summary>
        /// <remarks>
        /// Called from: CL Controllers and BL exception handlers
        /// Process Logic:
        /// 1. Sets IsError = true.
        /// 2. Populates descriptive error Message and optional error data.
        /// </remarks>
        /// <param name="message">Failure reason or validation message.</param>
        /// <param name="data">Optional extra context.</param>
        /// <returns>Initialized error Response instance.</returns>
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
