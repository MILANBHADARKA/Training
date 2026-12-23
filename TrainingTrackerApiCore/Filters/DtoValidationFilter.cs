// Module Name: DtoValidationFilter.cs
// Purpose: Minimal API Endpoint Filter (IEndpointFilter) executing DataAnnotations validation.
// Description: Compensates for Minimal APIs not automatically enforcing [ApiController] model
//              validation, returning standardized HTTP 400 Response.Error payloads on invalid DTOs.
// Author: Milan Bhadarka

using TrainingTrackerApiCore.Helpers;
using TrainingTrackerApiCore.Models;

namespace TrainingTrackerApiCore.Filters
{
    /// <summary>
    /// Validates Minimal API DTO arguments before the route handler executes.
    /// </summary>
    /// <typeparam name="T">DTO model type.</typeparam>
    public class DtoValidationFilter<T> : IEndpointFilter where T : class
    {
        private readonly ValidationHelper _validator;

        /// <summary>
        /// Initializes the filter with a DI-injected ValidationHelper.
        /// </summary>
        /// <param name="validator">DataAnnotations DTO validator.</param>
        public DtoValidationFilter(ValidationHelper validator)
        {
            _validator = validator;
        }

        /// <summary>
        /// Inspects incoming DTO argument and short-circuits with HTTP 400 if validation fails.
        /// </summary>
        /// <remarks>
        /// Called from: ASP.NET Core Minimal API endpoint filter pipeline
        /// Process Logic:
        /// 1. Extracts first argument matching type T.
        /// 2. Validates via ValidationHelper.GetErrors().
        /// 3. Returns 400 BadRequest Response.Error when invalid; otherwise invokes next delegate.
        /// </remarks>
        /// <param name="context">Current endpoint invocation context.</param>
        /// <param name="next">Next filter or route handler delegate.</param>
        /// <returns>Validation error result or downstream handler result.</returns>
        public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
        {
            var dto = context.Arguments.OfType<T>().FirstOrDefault();
            List<string> errors = _validator.GetErrors(dto);

            if (errors.Count > 0)
            {
                return Results.BadRequest(Response.Error(string.Join(" | ", errors)));
            }

            return await next(context);
        }
    }
}
