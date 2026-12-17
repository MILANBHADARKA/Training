// Module Name: RoleAuthorizeAttribute.cs
// Purpose: Custom Web API Authorization filter distinguishing HTTP 401 Unauthorized vs 403 Forbidden.
// Description: Overrides AuthorizeAttribute.HandleUnauthorizedRequest so unauthenticated callers
//              receive 401 Unauthorized and authenticated callers lacking the required role receive
//              403 Forbidden, formatted inside standardized Response { IsError = true, Message, Data }.
// Author: Milan Bhadarka

using System.Net;
using System.Net.Http;
using System.Security.Principal;
using System.Web.Http;
using System.Web.Http.Controllers;
using TrainingTrackerApiFramework.Models;

namespace TrainingTrackerApiFramework.Filters
{
    /// <summary>
    /// Enforces authentication (401) and role-based authorization (403) with standardized Response JSON.
    /// </summary>
    public class RoleAuthorizeAttribute : AuthorizeAttribute
    {
        /// <summary>
        /// Handles authorization failures by returning 401 for unauthenticated requests or 403 for role denials.
        /// </summary>
        /// <remarks>
        /// Called from: ASP.NET Web API authorization filter stage when IsAuthorized() returns false.
        /// Process Logic:
        /// 1. Checks if caller Principal is already authenticated.
        /// 2. If authenticated, returns 403 Forbidden with required roles message.
        /// 3. If unauthenticated, returns 401 Unauthorized.
        /// </remarks>
        /// <param name="actionContext">Active action execution context.</param>
        protected override void HandleUnauthorizedRequest(HttpActionContext actionContext)
        {
            IPrincipal? principal = actionContext.RequestContext?.Principal;
            bool isAuthenticated = principal?.Identity != null && principal.Identity.IsAuthenticated;

            if (isAuthenticated)
            {
                string message = string.IsNullOrWhiteSpace(Roles)
                    ? "Forbidden (403): You do not have permission to access this resource."
                    : $"Forbidden (403): Access denied. Required role(s): {Roles}.";

                actionContext.Response = actionContext.Request.CreateResponse(
                    HttpStatusCode.Forbidden,
                    Response.Error(message));
                return;
            }

            actionContext.Response = actionContext.Request.CreateResponse(
                HttpStatusCode.Unauthorized,
                Response.Error("Unauthorized (401): Valid JWT Bearer token is required."));
        }
    }
}
