// Module Name: CLProgressController.cs
// Purpose: Request/Response controller for progress logging, Jr/Sr reconciliation, and dashboards.
// Description: Enforces server-side RBAC, reads authenticated MemberId from JWT claims, supports
//              DevExtreme server-side paging, 2D GROUP BY analytics, and stage-locked reconciliation.
// Author: Milan Bhadarka

using System;
using System.Security.Claims;
using System.Web.Http;
using TrainingTrackerApiFramework.BL;
using TrainingTrackerApiFramework.Filters;
using TrainingTrackerApiFramework.Models;
using TrainingTrackerApiFramework.Models.DTO;

namespace TrainingTrackerApiFramework.Controllers
{
    /// <summary>
    /// Manages trainee progress logs, reconciliation approvals, and completion analytics.
    /// </summary>
    [RoutePrefix("api/v1/progress")]
    public class CLProgressController : ApiController
    {
        private readonly BLProgress _blProgress = new BLProgress();

        /// <summary>
        /// Retrieves server-side paged, filtered, and sorted progress records (auto-scoped for Trainees).
        /// </summary>
        /// <param name="page">1-based page number.</param>
        /// <param name="pageSize">Records per page.</param>
        /// <param name="memberId">Optional member filter (ignored/overridden for Trainees).</param>
        /// <param name="status">Optional status filter ('Not Started', 'In Progress', 'Completed').</param>
        /// <param name="search">Optional text filter across member, module, or topic.</param>
        /// <param name="sortBy">Sort key (progressId, memberName, moduleName, topicName, hoursSpent, status).</param>
        /// <param name="sortDesc">Sort descending flag.</param>
        [HttpGet]
        [Route("paged")]
        [RoleAuthorize]
        public IHttpActionResult GetPaged(
            int page = 1,
            int pageSize = 10,
            int? memberId = null,
            string? status = null,
            string? search = null,
            string? sortBy = "progressId",
            bool sortDesc = false)
        {
            var (callerId, callerRole) = GetCallerIdentity();
            int? effectiveMemberId = string.Equals(callerRole, "Trainee", StringComparison.OrdinalIgnoreCase)
                ? callerId
                : memberId;

            var paged = _blProgress.GetPagedProgress(page, pageSize, effectiveMemberId, status, search, sortBy, sortDesc);
            return Ok(Response.Success(paged, "Paged progress records loaded successfully."));
        }

        /// <summary>
        /// Lists completed topics awaiting Junior or Senior reconciliation. Restricted to Reconciler/Admin.
        /// </summary>
        [HttpGet]
        [Route("pending")]
        [RoleAuthorize(Roles = "Reconciler,Admin")]
        public IHttpActionResult GetPendingReconciliations()
        {
            var pending = _blProgress.GetPendingReconciliations();
            return Ok(Response.Success(pending, $"Found {pending.Count} item(s) awaiting reconciliation."));
        }

        /// <summary>
        /// Returns 2-dimensional GROUP BY completion dashboard (Member x Module).
        /// </summary>
        [HttpGet]
        [Route("dashboard")]
        [RoleAuthorize]
        public IHttpActionResult GetDashboard()
        {
            var summary = _blProgress.GetDashboardReport();
            return Ok(Response.Success(summary, $"Generated {summary.Count} Member x Module analytics row(s)."));
        }

        /// <summary>
        /// Updates trainee hours spent and topic completion status.
        /// </summary>
        /// <param name="id">Progress record ID.</param>
        /// <param name="dto">Hours spent and status payload.</param>
        [HttpPut]
        [Route("{id:int}/status")]
        [RoleAuthorize(Roles = "Trainee,Admin")]
        public IHttpActionResult UpdateStatus(int id, [FromBody] dtoProgressUpdate dto)
        {
            var (callerId, callerRole) = GetCallerIdentity();
            var updated = _blProgress.UpdateProgressStatus(id, dto, callerId, callerRole);
            return Ok(Response.Success(updated, $"Progress #{id} updated to '{updated.Status}'."));
        }

        /// <summary>
        /// Approves or rejects Junior/Senior reconciliation stage, enforcing Completed -> Jr -> Sr order.
        /// </summary>
        /// <param name="id">Progress record ID.</param>
        /// <param name="dto">Reconciliation tier and decision payload.</param>
        [HttpPut]
        [Route("{id:int}/reconcile")]
        [RoleAuthorize(Roles = "Reconciler,Admin")]
        public IHttpActionResult Reconcile(int id, [FromBody] dtoReconcileProgress dto)
        {
            var (reconcilerId, _) = GetCallerIdentity();
            var updated = _blProgress.Reconcile(id, dto, reconcilerId);
            return Ok(Response.Success(updated, $"{dto.Tier} reconciliation marked '{dto.Decision}'."));
        }

        /// <summary>
        /// Extracts caller MemberId and RoleName from verified JWT ClaimsPrincipal.
        /// </summary>
        private (int MemberId, string RoleName) GetCallerIdentity()
        {
            var identity = User.Identity as ClaimsIdentity;
            int.TryParse(identity?.FindFirst(ClaimTypes.NameIdentifier)?.Value, out int memberId);
            string role = identity?.FindFirst(ClaimTypes.Role)?.Value ?? "Trainee";
            return (memberId, role);
        }
    }
}
