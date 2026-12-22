// Module Name: Response.cs
// Purpose: Standardized company API response envelope for all controllers and Minimal APIs.
// Description: Matches the required RKIT Response contract containing IsError, Message, and Data.
// Author: Milan Bhadarka

namespace TrainingTrackerApiCore.Models
{
    /// <summary>
    /// Uniform response wrapper returned by every endpoint and exception handler.
    /// </summary>
    public class Response
    {
        /// <summary>
        /// Gets or sets a value indicating whether the operation failed.
        /// </summary>
        public bool IsError { get; set; }

        /// <summary>
        /// Gets or sets a human-readable message describing the outcome.
        /// </summary>
        public string Message { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the optional data payload.
        /// </summary>
        public object? Data { get; set; }

        /// <summary>
        /// Builds a success Response object.
        /// </summary>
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
        /// Builds an error Response object.
        /// </summary>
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
