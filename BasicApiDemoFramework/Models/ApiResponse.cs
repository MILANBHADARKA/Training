// Module Name: ApiResponse.cs
// Purpose: Standardized API response envelope for all endpoint responses.
// Description: Defines a uniform response structure across the entire Web API, encapsulating
//              success status, HTTP status code, user-friendly message, payload data, timestamp,
//              and any validation or error details.
// Author: Milan Bhadarka

using System;
using System.Collections.Generic;

namespace BasicApiDemoFramework.Models
{
    /// <summary>
    /// Generic API response wrapper ensuring consistent JSON payloads across all REST endpoints.
    /// </summary>
    /// <typeparam name="T">The type of the payload data returned by the endpoint.</typeparam>
    public class ApiResponse<T>
    {
        /// <summary>
        /// Gets or sets a value indicating whether the request succeeded.
        /// </summary>
        public bool Success { get; set; }

        /// <summary>
        /// Gets or sets the HTTP status code representing the outcome.
        /// </summary>
        public int StatusCode { get; set; }

        /// <summary>
        /// Gets or sets the human-readable summary message.
        /// </summary>
        public string Message { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the payload data returned to the caller.
        /// </summary>
        public T? Data { get; set; }

        /// <summary>
        /// Gets or sets the collection of error messages when the request fails.
        /// </summary>
        public List<string>? Errors { get; set; }

        /// <summary>
        /// Gets or sets the UTC timestamp when the response was generated.
        /// </summary>
        public DateTime Timestamp { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Creates a successful API response envelope.
        /// </summary>
        /// <remarks>
        /// Called from: API Controllers
        /// Process Logic:
        /// 1. Instantiates an ApiResponse with Success = true.
        /// 2. Sets HTTP status code and user-friendly message.
        /// 3. Attaches payload data.
        /// </remarks>
        /// <param name="data">The payload object.</param>
        /// <param name="message">Informational message.</param>
        /// <param name="statusCode">HTTP status code (default 200).</param>
        /// <returns>Populated ApiResponse object.</returns>
        public static ApiResponse<T> Ok(T data, string message = "Request processed successfully.", int statusCode = 200)
        {
            return new ApiResponse<T>
            {
                Success = true,
                StatusCode = statusCode,
                Message = message,
                Data = data,
                Timestamp = DateTime.UtcNow
            };
        }

        /// <summary>
        /// Creates a failed API response envelope.
        /// </summary>
        /// <remarks>
        /// Called from: API Controllers, GlobalExceptionFilter
        /// Process Logic:
        /// 1. Instantiates an ApiResponse with Success = false.
        /// 2. Sets error HTTP status code and descriptive error message.
        /// 3. Attaches list of error details if provided.
        /// </remarks>
        /// <param name="message">High-level failure message.</param>
        /// <param name="statusCode">Error HTTP status code.</param>
        /// <param name="errors">Optional list of specific validation or operational errors.</param>
        /// <returns>Populated error ApiResponse object.</returns>
        public static ApiResponse<T> Fail(string message, int statusCode = 400, List<string>? errors = null)
        {
            return new ApiResponse<T>
            {
                Success = false,
                StatusCode = statusCode,
                Message = message,
                Errors = errors ?? new List<string> { message },
                Data = default,
                Timestamp = DateTime.UtcNow
            };
        }
    }
}
