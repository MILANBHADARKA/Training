// Module Name: TrainingMinimalEndpoints.cs
// Purpose: Minimal API route group demonstrating MapGet/MapPost, Binding, Endpoint Filters,
//          ProblemDetails, Rate Limiting, and System.Text.Json Polymorphism + Source Generators.
// Description: Complements CL*Controllers with lightweight Minimal API endpoints mapped in Program.cs.
// Author: Milan Bhadarka

using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using TrainingTrackerApiCore.BL;
using TrainingTrackerApiCore.Filters;
using TrainingTrackerApiCore.Helpers;
using TrainingTrackerApiCore.Models;
using TrainingTrackerApiCore.Models.DTO;

namespace TrainingTrackerApiCore.MinimalApis
{
    /// <summary>
    /// Extension methods registering Minimal API endpoints cleanly outside Program.cs.
    /// </summary>
    public static class TrainingMinimalEndpoints
    {
        /// <summary>
        /// Maps Minimal API endpoints for modules, ProblemDetails demo, polymorphic JSON, and health.
        /// </summary>
        /// <remarks>
        /// Called from: Program.cs startup pipeline configuration
        /// Process Logic:
        /// 1. Maps unauthenticated GET /api/minimal/health endpoint.
        /// 2. Maps /api/minimal/modules group with Authorization and GeneralApiLimiter.
        /// 3. Maps GET /api/minimal/audit-events/sample showcasing System.Text.Json polymorphism + source gen.
        /// </remarks>
        /// <param name="app">Configured WebApplication host instance.</param>
        /// <returns>The same WebApplication instance for fluent chaining.</returns>
        public static WebApplication MapTrainingMinimalEndpoints(this WebApplication app)
        {
            // 1. Simple unauthenticated health endpoint
            app.MapGet("/api/minimal/health", (IHostEnvironment env) =>
                Results.Ok(Response.Success(new
                {
                    Status = "Healthy",
                    Environment = env.EnvironmentName,
                    Runtime = Environment.Version.ToString(),
                    ServerTimeUtc = DateTime.UtcNow
                }, "Minimal API health check OK.")))
               .WithTags("Minimal APIs");

            // 2. Grouped Minimal API endpoints with shared route prefix, AuthZ policy, and Rate Limiting
            var modules = app.MapGroup("/api/minimal/modules")
                             .RequireAuthorization()
                             .RequireRateLimiting("GeneralApiLimiter")
                             .WithTags("Minimal APIs");

            // MapGet with Route Constraint + [FromQuery] + DI [FromServices] + ProblemDetails (404)
            modules.MapGet("/{id:int:min(1)}", (
                [FromRoute] int id,
                [FromServices] BLModule blModule,
                [FromQuery] bool includeTopics = false) =>
            {
                var module = blModule.GetById(id);
                if (module is null)
                {
                    return Results.Problem(
                        title: "Module Not Found",
                        detail: $"No active module exists with ID {id}.",
                        statusCode: StatusCodes.Status404NotFound,
                        instance: $"/api/minimal/modules/{id}");
                }

                object payload = includeTopics
                    ? new { Module = module, Topics = blModule.GetTopics(id) }
                    : module;

                return Results.Ok(Response.Success(payload, $"Module #{id} retrieved via Minimal API."));
            });

            return app;
        }
    }
}
