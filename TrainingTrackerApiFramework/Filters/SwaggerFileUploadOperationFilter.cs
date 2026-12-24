// Module Name: SwaggerFileUploadOperationFilter.cs
// Purpose: Swashbuckle 5.6 IOperationFilter adding a file-picker button to Swagger UI.
// Description: Web API 2 does not automatically advertise multipart/form-data file inputs in
//              Swagger 2.0 specs. Applying [SwaggerFileUpload] instructs Swashbuckle to render
//              an interactive file selector and optional description field in Swagger UI.
// Author: Milan Bhadarka

using System;
using System.Collections.Generic;
using System.Linq;
using System.Web.Http.Description;
using Swashbuckle.Swagger;

namespace TrainingTrackerApiFramework.Filters
{
    /// <summary>
    /// Marks a Web API action to display a multipart file-upload input in Swagger UI.
    /// </summary>
    [AttributeUsage(AttributeTargets.Method)]
    public class SwaggerFileUploadAttribute : Attribute
    {
        /// <summary>
        /// Gets or sets the form-data field name for the uploaded file.
        /// </summary>
        public string FieldName { get; set; } = "file";

        /// <summary>
        /// Gets or sets whether an optional text description field is shown.
        /// </summary>
        public bool IncludeDescription { get; set; } = true;
    }

    /// <summary>
    /// Injects Swagger 2.0 'multipart/form-data' file parameters for actions decorated with [SwaggerFileUpload].
    /// </summary>
    public class SwaggerFileUploadOperationFilter : IOperationFilter
    {
        /// <summary>
        /// Modifies the generated Swagger operation metadata to expose a file upload control.
        /// </summary>
        /// <remarks>
        /// Called from: Swashbuckle during Swagger JSON generation
        /// Process Logic:
        /// 1. Checks if the action is decorated with SwaggerFileUploadAttribute.
        /// 2. Adds 'multipart/form-data' to operation.consumes.
        /// 3. Appends the 'file' (type: file) and optional 'description' formData parameters.
        /// </remarks>
        /// <param name="operation">Swagger operation definition.</param>
        /// <param name="schemaRegistry">Schema registry.</param>
        /// <param name="apiDescription">Web API endpoint description.</param>
        public void Apply(Operation operation, SchemaRegistry schemaRegistry, ApiDescription apiDescription)
        {
            var attr = apiDescription.ActionDescriptor
                .GetCustomAttributes<SwaggerFileUploadAttribute>()
                .FirstOrDefault();

            if (attr == null)
            {
                return;
            }

            operation.consumes = operation.consumes ?? new List<string>();
            if (!operation.consumes.Contains("multipart/form-data"))
            {
                operation.consumes.Add("multipart/form-data");
            }

            operation.parameters = operation.parameters ?? new List<Parameter>();
            operation.parameters.Add(new Parameter
            {
                name = attr.FieldName,
                @in = "formData",
                description = "Select a file to upload (.txt).",
                required = true,
                type = "file"
            });

            if (attr.IncludeDescription)
            {
                operation.parameters.Add(new Parameter
                {
                    name = "description",
                    @in = "formData",
                    description = "Optional note about the uploaded file.",
                    required = false,
                    type = "string"
                });
            }
        }
    }
}
