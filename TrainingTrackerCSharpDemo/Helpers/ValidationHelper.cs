// Module Name: ValidationHelper.cs
// Purpose: Shared DataAnnotations validator helper and BL lifecycle trace logger.
// Description: Executes recursive/property DataAnnotation validation on DTO objects inside
//              ValidateBeforePresave() and prints optional educational lifecycle traces.
// Author: Milan Bhadarka

using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace TrainingTrackerCSharpDemo.Helpers
{
    /// <summary>
    /// Provides centralized DTO validation and console lifecycle tracing helpers.
    /// </summary>
    public static class ValidationHelper
    {
        /// <summary>
        /// Validates an input DTO using System.ComponentModel.DataAnnotations attributes.
        /// </summary>
        /// <remarks>
        /// Called from: BL*.ValidateBeforePresave()
        /// Process Logic:
        /// 1. Checks if DTO is null.
        /// 2. Runs Validator.TryValidateObject across all decorated properties.
        /// 3. Throws ArgumentException with combined validation error messages if invalid.
        /// </remarks>
        /// <param name="dto">DTO instance to validate.</param>
        public static void ValidateDto(object? dto)
        {
            if (dto == null)
            {
                throw new ArgumentException("Input payload cannot be null.");
            }

            var context = new ValidationContext(dto);
            var results = new List<ValidationResult>();
            bool isValid = Validator.TryValidateObject(dto, context, results, validateAllProperties: true);

            if (!isValid && results.Count > 0)
            {
                var messages = new List<string>();
                foreach (var result in results)
                {
                    if (!string.IsNullOrWhiteSpace(result.ErrorMessage))
                    {
                        messages.Add(result.ErrorMessage);
                    }
                }
                throw new ArgumentException(string.Join(" | ", messages));
            }
        }

        /// <summary>
        /// Prints a subtle trace message showing which BL lifecycle hook is executing.
        /// </summary>
        /// <remarks>
        /// Called from: BLAuth, BLBatch, BLModule, BLProgress, BLDiscussion
        /// Process Logic:
        /// 1. Checks AppConfigHelper.IsLifecycleTraceEnabled().
        /// 2. Writes formatted stage name to console when tracing is enabled.
        /// </remarks>
        /// <param name="blClassName">Business logic class name (e.g. BLProgress).</param>
        /// <param name="stage">Lifecycle step name (e.g. ValidateBeforePresave, Presave, Save).</param>
        /// <param name="detail">Short summary of what the stage is checking or doing.</param>
        public static void TraceStage(string blClassName, string stage, string detail)
        {
            if (!AppConfigHelper.IsLifecycleTraceEnabled())
            {
                return;
            }

            Console.ForegroundColor = ConsoleColor.DarkGray;
            Console.WriteLine($"  [TRACE] {blClassName}.{stage}() -> {detail}");
            Console.ResetColor();
        }
    }
}
