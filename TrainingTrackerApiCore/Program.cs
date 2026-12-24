// Module Name: Program.cs
// Purpose: Minimal Hosting Model entry point for TrainingTrackerApiCore (.NET 8).
// Description: Configures Options Pattern, DI lifetimes (Singleton/Scoped/Transient), System.Text.Json
//              Source Generators, CORS, JWT Bearer Auth, Authorization Policies, Sliding/Fixed Window
//              Rate Limiting, ProblemDetails + GlobalExceptionHandler, CorrelationIdMiddleware, Swagger,
//              Controllers, and Minimal APIs.
// Author: Milan Bhadarka

using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using TrainingTrackerApiCore.BL;
using TrainingTrackerApiCore.DB;
using TrainingTrackerApiCore.Helpers;
using TrainingTrackerApiCore.Middleware;
using TrainingTrackerApiCore.MinimalApis;
using TrainingTrackerApiCore.Models;
using TrainingTrackerApiCore.Models.Options;

// PHASE 1: BUILDER (Services & Config) 
var builder = WebApplication.CreateBuilder(args);

// 1. Options Pattern (strongly typed binding from appsettings.json)
builder.Services.Configure<JwtOptions>(builder.Configuration.GetSection(JwtOptions.SectionName));
builder.Services.Configure<DatabaseOptions>(builder.Configuration.GetSection(DatabaseOptions.SectionName));
builder.Services.Configure<CorsOptionsConfig>(builder.Configuration.GetSection(CorsOptionsConfig.SectionName));

JwtOptions jwtOptions = builder.Configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>() 
    ?? throw new InvalidOperationException("JwtSettings section is missing in appsettings.json.");       
CorsOptionsConfig corsConfig = builder.Configuration.GetSection(CorsOptionsConfig.SectionName).Get<CorsOptionsConfig>()
    ?? new CorsOptionsConfig();

// 2. Built-in Dependency Injection (Demonstrating all 3 lifetimes!)
builder.Services.AddMemoryCache();                                  // Singleton built-in cache
builder.Services.AddSingleton<DbConnectionHelper>();              // Singleton connection factory
builder.Services.AddSingleton<ApiMetrics>();                      // Singleton metrics collector
builder.Services.AddSingleton<JwtHelper>();                       // Singleton stateless JWT generator
builder.Services.AddTransient<PasswordHelper>();                  // Transient stateless crypto helper
builder.Services.AddTransient<ValidationHelper>();                // Transient stateless DTO validator

builder.Services.AddScoped<DbSchemaInitializer>();                // Scoped DB initializer
builder.Services.AddScoped<DbBatch>();                            // Scoped SQL query helpers
builder.Services.AddScoped<DbProgress>();
builder.Services.AddScoped<DbDiscussion>();
builder.Services.AddScoped<DbAnalytics>();

builder.Services.AddScoped<BLAuth>();                             // Scoped Business Logic (once per HTTP request)
builder.Services.AddScoped<BLRole>();
builder.Services.AddScoped<BLBatch>();
builder.Services.AddScoped<BLModule>();
builder.Services.AddScoped<BLProgress>();
builder.Services.AddScoped<BLDiscussion>();
builder.Services.AddScoped<BLAnalytics>();

// 3. System.Text.Json + Compile-Time Source Generator
builder.Services.ConfigureHttpJsonOptions(options =>           
{
    options.SerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
    options.SerializerOptions.TypeInfoResolverChain.Insert(0, AppJsonSerializerContext.Default);
});    


builder.Services.AddControllers() 
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
        options.JsonSerializerOptions.TypeInfoResolverChain.Insert(0, AppJsonSerializerContext.Default);
    });  

// 4. ProblemDetails & Global IExceptionHandler
builder.Services.AddProblemDetails();     
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

// 5. Named CORS Policy (loaded from appsettings.json)
builder.Services.AddCors(options =>
{
    options.AddPolicy("FrontendPolicy", policy =>
    {
        if (corsConfig.AllowedOrigins.Length > 0)
        {
            policy.WithOrigins(corsConfig.AllowedOrigins)
                  .AllowAnyHeader()
                  .AllowAnyMethod();
        }
        else
        {
            policy.AllowAnyOrigin()
                  .AllowAnyHeader()
                  .AllowAnyMethod();
        }
    });
});

// 6. Native JWT Bearer Authentication (replaces manual JwtAuthenticationFilter!)
byte[] signingKey = Encoding.UTF8.GetBytes(jwtOptions.SecretKey);
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)        
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(signingKey),
            ValidateIssuer = true,
            ValidIssuer = jwtOptions.Issuer,
            ValidateAudience = true,
            ValidAudience = jwtOptions.Audience,
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromMinutes(2) 
        };

        options.Events = new JwtBearerEvents
        {
            OnChallenge = async context =>          // it will be called when the user is not authenticated (401)
            {
                context.HandleResponse();
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                await context.Response.WriteAsJsonAsync(
                    Response.Error("Unauthorized (401): Valid JWT Bearer token is required."));
            },
            OnForbidden = async context =>          // it will be called when the user is authenticated but does not have permission (403)
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                await context.Response.WriteAsJsonAsync(
                    Response.Error("Forbidden (403): You do not have permission for this resource."));
            }
        };
    });

// 7. Policy-Based Authorization (4-role separation of duties!)
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("AdminOnly", policy => policy.RequireRole("Admin"));
    options.AddPolicy("JrReconcilerOrAdmin", policy => policy.RequireRole("JrReconciler", "Admin"));
    options.AddPolicy("SrReconcilerOrAdmin", policy => policy.RequireRole("SrReconciler", "Admin"));
    options.AddPolicy("ReconcilerOrAdmin", policy => policy.RequireRole("JrReconciler", "SrReconciler", "Admin"));
});

// 8. Built-in Rate Limiting (Sliding Window for Login + Fixed Window for general Minimal APIs)
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

    options.AddSlidingWindowLimiter("LoginSlidingLimiter", opt =>
    {
        opt.PermitLimit = 10;
        opt.Window = TimeSpan.FromMinutes(1);
        opt.SegmentsPerWindow = 6;
        opt.QueueLimit = 0;
    });

    options.AddFixedWindowLimiter("GeneralApiLimiter", opt =>
    {
        opt.PermitLimit = 60;
        opt.Window = TimeSpan.FromMinutes(1);
        opt.QueueLimit = 0;
    });

    options.OnRejected = async (ctx, ct) =>
    {
        await ctx.HttpContext.Response.WriteAsJsonAsync(
            Response.Error("Too many requests (429). Please slow down and try again shortly."), ct);
    };
});

// 9. Swagger / OpenAPI with Bearer Authentication & XML Docs
builder.Services.AddEndpointsApiExplorer();  // it is required for Minimal APIs to generate OpenAPI docs
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Training & Reconcile Tracker API (.NET 8 Core)",
        Version = "v1",
        Description = "TrainingTracker",
        Contact = new OpenApiContact { Name = "Milan Bhadarka" }            // we can add more metadata here like License, TermsOfService, etc.
    });

    string xmlFile = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";    
    string xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
    if (File.Exists(xmlPath))
    {
        c.IncludeXmlComments(xmlPath);
    }

    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,    
        Scheme = "Bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Paste ONLY your JWT token here (Swagger adds 'Bearer ' automatically)."
    });

    c.AddSecurityRequirement(new OpenApiSecurityRequirement                 
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
            },
            Array.Empty<string>()
        }
    });
});

// PHASE 2: BUILD & MIDDLEWARE PIPELINE 
var app = builder.Build();

// Ensure isolated training_tracker_core_demo schema, migrations, triggers, view, and seed data exist
using (var scope = app.Services.CreateScope())
{
    var initializer = scope.ServiceProvider.GetRequiredService<DbSchemaInitializer>();
    await initializer.InitializeAsync();
}

// Forwarded headers support when running behind Linux Nginx reverse proxy
app.UseForwardedHeaders(new ForwardedHeadersOptions
{
    ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto
});

app.UseExceptionHandler();                       // 1. Global IExceptionHandler outermost safety net
app.UseMiddleware<CorrelationIdMiddleware>();    // 2. CorrelationId + ILogger BeginScope + Metrics

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseRouting();                                // 3. Endpoint matching
app.UseCors("FrontendPolicy");                   // 4. CORS after UseRouting, before Auth
app.UseRateLimiter();                            // 5. Rate Limiting before heavy auth/DB work
app.UseAuthentication();                         // 6. JWT Bearer authentication -> HttpContext.User
app.UseAuthorization();                          // 7. Role/Policy authorization (native 401 vs 403!)

app.MapControllers();                            // 8a. CL*Controller endpoints
app.MapTrainingMinimalEndpoints();               // 8b. Minimal API endpoints

app.Run();
