// Module Name: CLBaseController.cs
// Purpose: Shared request/response execution and RBAC enforcement helper for CL Controllers.
// Description: Centralizes role authorization checks and exception-to-Response translation so
//              every CL*Controller stays thin and consistently returns Response { IsError, Message, Data }.
// Author: Milan Bhadarka

using System;
using System.Linq;
using TrainingTrackerCSharpDemo.Models;
using TrainingTrackerCSharpDemo.Models.DTO;

namespace TrainingTrackerCSharpDemo.Controllers
{
    /// <summary>
    /// Base controller providing unified RBAC authorization and Response error wrapping.
    /// </summary>
    public abstract class CLBaseController
    {
        /// <summary>
        /// Executes an anonymous action (e.g. Login or Register) and wraps outcomes in Response.
        /// </summary>
        /// <remarks>
        /// Called from: CLAuthController
        /// Process Logic:
        /// 1. Invokes controller action delegate.
        /// 2. Catches exceptions and translates them into Response.Error().
        /// </remarks>
        /// <param name="action">Delegate returning Response.</param>
        /// <returns>Standardized Response envelope.</returns>
        protected Response ExecuteAnonymous(Func<Response> action)
        {
            try
            {
                return action();
            }
            catch (Exception ex)
            {
                return Response.Error(ex.Message);
            }
        }

        /// <summary>
        /// Enforces authentication and role-based access control before executing controller action.
        /// </summary>
        /// <remarks>
        /// Called from: CLBatchController, CLModuleController, CLProgressController, CLDiscussionController
        /// Process Logic:
        /// 1. Verifies caller session is present (authenticated).
        /// 2. Verifies caller RoleName matches at least one allowed role (if specified).
        /// 3. Executes action and translates any thrown exception into Response.Error().
        /// </remarks>
        /// <param name="session">Current authenticated caller session.</param>
        /// <param name="allowedRoles">Permitted roles (empty allows any authenticated role).</param>
        /// <param name="action">Delegate returning standardized Response.</param>
        /// <returns>Standardized Response envelope.</returns>
        protected Response ExecuteAuthorized(dtoUserSession? session, string[] allowedRoles, Func<Response> action)
        {
            if (session == null)
            {
                return Response.Error("Unauthorized (401): Please login before performing this action.");
            }

            if (allowedRoles.Length > 0 &&
                !allowedRoles.Any(r => string.Equals(r, session.RoleName, StringComparison.OrdinalIgnoreCase)))
            {
                string required = string.Join(", ", allowedRoles);
                return Response.Error($"Forbidden (403): Role '{session.RoleName}' cannot access this endpoint. Required: {required}.");
            }

            try
            {
                return action();
            }
            catch (Exception ex)
            {
                return Response.Error(ex.Message);
            }
        }
    }
}
