// Module Name: Startup.cs
// Purpose: OWIN pipeline startup and Web API configuration bootstrap.
// Description: Configures global CORS policies, Web API routing, JWT authentication filter,
//              global exception filter, JSON formatting, API Versioning, and Swashbuckle Swagger.
// Author: Milan Bhadarka

using System;
using System.IO;
using System.Reflection;
using System.Web.Http;
using BasicApiDemoFramework.Data;
using BasicApiDemoFramework.Filters;
using Microsoft.Owin;
using Microsoft.Owin.Cors;
using Microsoft.Web.Http;
using Microsoft.Web.Http.Routing;
using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;
using Owin;
using Swashbuckle.Application;

[assembly: OwinStartup(typeof(BasicApiDemoFramework.Startup))]

namespace BasicApiDemoFramework
{
    /// <summary>
    /// OWIN bootstrap class that orchestrates HTTP middleware, security, and Web API configuration.
    /// </summary>
    public class Startup
    {
        /// <summary>
        /// Configures the OWIN application pipeline and Web API services.
        /// </summary>
        /// <remarks>
        /// Called from: Microsoft.Owin.Hosting.WebApp.Start()
        /// Process Logic:
        /// 1. Initializes database tables and seed records.
        /// 2. Enables global cross-origin resource sharing (CORS).
        /// 3. Registers JWT authentication and global exception filters.
        /// 4. Configures JSON serialization with camelCase property formatting.
        /// 5. Configures API Versioning supporting V1 and V2 endpoints.
        /// 6. Configures Swashbuckle Swagger specification and interactive UI.
        /// 7. Mounts Web API into the OWIN pipeline.
        /// </remarks>
        /// <param name="app">OWIN application builder.</param>
        public void Configuration(IAppBuilder app)
        {
            // 1. Ensure MySQL database and seed data are ready
            DatabaseInitializer.Initialize(); 

            // 2. Enable Cross-Origin Resource Sharing (CORS) across the OWIN pipeline
            app.UseCors(CorsOptions.AllowAll);      // if i want to add specific origins, use CorsOptions with a custom policy instead of AllowAll like this: app.UseCors(new CorsOptions { PolicyProvider = new CorsPolicyProvider { PolicyResolver = context => Task.FromResult(new CorsPolicy { Origins = { "http://example.com" }, Methods = { "GET", "POST" }, Headers = { "*" } }) } });

            // 3. Configure Web API
            var config = new HttpConfiguration();   

            // 4. Configure API Versioning and Route Constraint Resolver
            var constraintResolver = new System.Web.Http.Routing.DefaultInlineConstraintResolver()
            {
                ConstraintMap =
                {
                    ["apiVersion"] = typeof(ApiVersionRouteConstraint)
                }
            };

            config.MapHttpAttributeRoutes(constraintResolver);

            config.AddApiVersioning(options =>
            {
                options.ReportApiVersions = true;
                options.AssumeDefaultVersionWhenUnspecified = true;
                options.DefaultApiVersion = new ApiVersion(1, 0);
            });

            // Fallback convention-based route
            config.Routes.MapHttpRoute(
                name: "DefaultApi",
                routeTemplate: "api/{controller}/{id}",
                defaults: new { id = RouteParameter.Optional }
            );

            // 5. Register Global Filters
            config.Filters.Add(new JwtAuthenticationFilter());   
            config.Filters.Add(new GlobalExceptionFilter());

            // 6. Configure JSON Formatter
            config.Formatters.Remove(config.Formatters.XmlFormatter);
            config.Formatters.JsonFormatter.SerializerSettings.Formatting = Formatting.Indented;
            config.Formatters.JsonFormatter.SerializerSettings.ContractResolver = new CamelCasePropertyNamesContractResolver();
            config.Formatters.JsonFormatter.SerializerSettings.NullValueHandling = NullValueHandling.Include;

            // 7. Configure Swashbuckle Swagger Documentation & UI
            config.EnableSwagger(c =>
            {
                c.SingleApiVersion("v1", "Training & Reconcile Tracker API")
                 .Description("Basic API Demo (.NET Framework 4.8) featuring JWT Authentication, CORS, HTTP Caching, Exception Handling, API Versioning, and OrmLite MySQL.")
                 .Contact(cc => cc.Name("Milan Bhadarka"));

                string xmlFile = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
                string xmlPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, xmlFile);
                if (File.Exists(xmlPath))
                {
                    c.IncludeXmlComments(xmlPath);
                }

                c.ApiKey("Bearer")
                 .Description("Enter into the text box: 'Bearer {your JWT token}'")
                 .Name("Authorization")
                 .In("header");
            })
            .EnableSwaggerUi(c =>
            {
                c.EnableApiKeySupport("Authorization", "header");
            });

            // 8. Mount Web API
            app.UseWebApi(config);
        }
    }
}
