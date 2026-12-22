// Module Name: ValidationHelper.cs
// Purpose: Reusable DataAnnotations validator used inside BL ValidateBeforePresave methods.
// Description: Runs Validator.TryValidateObject across DTO instances and throws ArgumentException
//              with aggregated messages translated to HTTP 400 by GlobalExceptionHandler.
// Author: Milan Bhadarka

using System.ComponentModel.DataAnnotations;

namespace TrainingTrackerApiCore.Helpers
{
    /// <summary>
    /// Validates DTO models against DataAnnotations rules.
    /// </summary>
    public class ValidationHelper
    {
        /// <summary>
        /// Validates all annotated properties on a DTO object.
        /// </summary>
        /// <remarks>
        /// Called from: BL*.ValidateBeforePresave(), DtoValidationFilter&lt;T&gt;
        /// Process Logic:
        /// 1. Guards against null DTO payloads.
        /// 2. Evaluates all DataAnnotations properties and aggregates error messages.
        /// </remarks>
        /// <param name="dto">DTO object to validate.</param>
        /// <returns>List of error strings (empty when valid).</returns>
        public List<string> GetErrors(object? dto)
        {
            if (dto == null)
            {
                return new List<string> { "Request payload cannot be null." };
            }

            var context = new ValidationContext(dto);
            var results = new List<ValidationResult>();
            Validator.TryValidateObject(dto, context, results, validateAllProperties: true);

            return results
                .Where(r => !string.IsNullOrWhiteSpace(r.ErrorMessage))
                .Select(r => r.ErrorMessage!)
                .ToList();
        }

        /// <summary>
        /// Validates a DTO and throws ArgumentException when any rule fails.
        /// </summary>
        /// <param name="dto">DTO instance.</param>
        public void ValidateOrThrow(object? dto)
        {
            List<string> errors = GetErrors(dto);
            if (errors.Count > 0)
            {
                throw new ArgumentException(string.Join(" | ", errors));
            }
        }
    }
}
