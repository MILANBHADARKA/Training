// Module Name: ValidationHelper.cs
// Purpose: Centralized DataAnnotations validation helper for BL ValidateBeforePresave methods.
// Description: Runs Validator.TryValidateObject across DTO instances and raises descriptive
//              ArgumentException messages caught by GlobalExceptionFilter as HTTP 400 Bad Request.
// Author: Milan Bhadarka

using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace TrainingTrackerApiFramework.Helpers
{
    /// <summary>
    /// Provides shared DTO validation routines used in BL ValidateBeforePresave stages.
    /// </summary>
    public static class ValidationHelper
    {
        /// <summary>
        /// Validates all DataAnnotation attributes on a DTO object.
        /// </summary>
        /// <remarks>
        /// Called from: BL*.ValidateBeforePresave()
        /// Process Logic:
        /// 1. Rejects null DTO payloads.
        /// 2. Evaluates Validator.TryValidateObject on all properties.
        /// 3. Throws ArgumentException aggregating all validation errors if invalid.
        /// </remarks>
        /// <param name="dto">DTO object to validate.</param>
        public static void ValidateDto(object? dto)
        {
            if (dto == null)
            {
                throw new ArgumentException("Request payload cannot be null.");
            }

            var context = new ValidationContext(dto);
            var results = new List<ValidationResult>();
            bool valid = Validator.TryValidateObject(dto, context, results, validateAllProperties: true);

            if (!valid && results.Count > 0)
            {
                var errors = new List<string>();
                foreach (var r in results)
                {
                    if (!string.IsNullOrWhiteSpace(r.ErrorMessage))
                    {
                        errors.Add(r.ErrorMessage!);
                    }
                }

                throw new ArgumentException(string.Join(" | ", errors));
            }
        }
    }
}
