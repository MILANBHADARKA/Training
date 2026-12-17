// Module Name: Startup.cs
// Purpose: OWIN pipeline startup and ASP.NET Web API 2 configuration bootstrap.
// Description: Initializes the isolated MySQL schema, mounts App.config-driven CORS, registers
//              RequestLoggingHandler, GlobalExceptionHandler/Logger, JWT authentication, global
//              exception filter, camelCase JSON serialization, API Versioning, and Swagger UI.
// Author: Milan Bhadarka

using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using System.Web.Cors;
using System.Web.Http;
using System.Web.Http.ExceptionHandling;
using Microsoft.Owin;
using Microsoft.Owin.Cors;
using Microsoft.Web.Http;
using Microsoft.Web.Http.Routing;
using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;
using Owin;
using Swashbuckle.Application;
using TrainingTrackerApiFramework.DB;
using TrainingTrackerApiFramework.Filters;
using TrainingTrackerApiFramework.Handlers;
using TrainingTrackerApiFramework.Helpers;

[assembly: OwinStartup(typeof(TrainingTrackerApiFramework.Startup))]

namespace TrainingTrackerApiFramework
{
    /// <summary>
    /// Configures the OWIN middleware pipeline and Web API services.
    /// </summary>
    public class Startup
    {
        /// <summary>
        /// Configures database bootstrap, CORS, routing, versioning, security, exception handling, and Swagger.
        /// </summary>
        /// <remarks>
        /// Called from: Microsoft.Owin.Hosting.WebApp.Start()
        /// Process Logic:
        /// 1. Bootstraps isolated MySQL schema 'training_tracker_api_demo'.
        /// 2. Configures OWIN CORS policy from App.config.
        /// 3. Configures Web API routing + ApiVersionRouteConstraint + API Versioning (v1 / v2).
        /// 4. Registers DelegatingHandler (RequestLoggingHandler), Global Filters, and IExceptionHandler/Logger.
        /// 5. Enforces camelCase indented JSON output.
        /// 6. Enables Swashbuckle Swagger docs + XML comments + Bearer token support.
        /// </remarks>
        /// <param name="app">OWIN application builder.</param>
        public void Configuration(IAppBuilder app)
        {
            // 1. Initialize database schema & baseline PBKDF2 seed users
            DbSchemaInitializer.Initialize();

            // 2. Enable CORS from App.config BEFORE Web API handles requests (handles OPTIONS preflight)
            ConfigureCors(app);

            // 3. Configure Web API
            var config = new HttpConfiguration();

            // 4. Configure API Versioning + Route Constraint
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

            config.Routes.MapHttpRoute(
                name: "DefaultApi",
                routeTemplate: "api/{controller}/{id}",
                defaults: new { id = RouteParameter.Optional }
            );

            // 5. Outer Message Handler + Pipeline-wide Exception Safety Net + Action/Auth Filters
            config.MessageHandlers.Add(new RequestLoggingHandler());
            config.Services.Add(typeof(IExceptionLogger), new GlobalExceptionLogger());
            config.Services.Replace(typeof(IExceptionHandler), new GlobalExceptionHandler());

            config.Filters.Add(new JwtAuthenticationFilter());
            config.Filters.Add(new GlobalExceptionFilter());

            // 6. Force clean camelCase JSON output
            config.Formatters.Remove(config.Formatters.XmlFormatter);
            config.Formatters.JsonFormatter.SerializerSettings.Formatting = Formatting.Indented;
            config.Formatters.JsonFormatter.SerializerSettings.ContractResolver = new CamelCasePropertyNamesContractResolver();
            config.Formatters.JsonFormatter.SerializerSettings.NullValueHandling = NullValueHandling.Include;

            // 7. Enable Swashbuckle OpenAPI Docs + Interactive Swagger UI
            config.EnableSwagger(c =>
            {
                c.SingleApiVersion("v1", "Training & Reconcile Tracker API (.NET Framework 4.8)")
                 .Description("Enterprise N-Tier Web API (CL*Controller -> BL* Lifecycle -> Db* MySQL + App.config + PBKDF2 + JWT + DevExtreme Paging).")
                 .Contact(cc => cc.Name("Milan Bhadarka"));

                c.ResolveConflictingActions(apiDescriptions => apiDescriptions.First());

                string xmlFile = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
                string xmlPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, xmlFile);
                if (File.Exists(xmlPath))
                {
                    c.IncludeXmlComments(xmlPath);
                }

                c.ApiKey("Bearer")
                 .Description("Enter: Bearer {your JWT token}")
                 .Name("Authorization")
                 .In("header");
            })
            .EnableSwaggerUi(c =>
            {
                c.EnableApiKeySupport("Authorization", "header");
            });

            // 8. Mount Web API onto OWIN pipeline
            app.UseWebApi(config);
        }

        /// <summary>
        /// Applies wildcard or origin-restricted CORS policy configured in App.config.
        /// </summary>
        private static void ConfigureCors(IAppBuilder app)
        {
            string originsSetting = AppConfigHelper.GetCorsAllowedOrigins().Trim();
            if (originsSetting == "*")
            {
                app.UseCors(CorsOptions.AllowAll);
                return;
            }

            var policy = new CorsPolicy
            {
                AllowAnyHeader = true,
                AllowAnyMethod = true,
                SupportsCredentials = true
            };

            foreach (string origin in originsSetting.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
            {
                policy.Origins.Add(origin.Trim());
            }

            app.UseCors(new CorsOptions
            {
                PolicyProvider = new CorsPolicyProvider
                {
                    PolicyResolver = _ => Task.FromResult(policy)
                }
            });
        }
    }
}
