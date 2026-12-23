// Module Name: CLProgressController.cs
// Purpose: Thin ASP.NET Core controller for progress tracking, reconciliation, and 2D analytics.
// Description: Extracts caller identity from HttpContext.User claims, auto-scopes Trainee reads,
//              and enforces ReconcilerOrAdmin policy on reconciliation endpoints.
// Author: Milan Bhadarka

using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TrainingTrackerApiCore.BL;
using TrainingTrackerApiCore.Models;
using TrainingTrackerApiCore.Models.DTO;

namespace TrainingTrackerApiCore.Controllers
{
    /// <summary>
    /// Manages topic progress logging, Jr/Sr reconciliation, and Member x Module dashboards.
    /// </summary>
    [ApiController]
    [Route("api/v1/progress")]
    public class CLProgressController : ControllerBase
    {
        private readonly BLProgress _blProgress;

        /// <summary>
        /// Initializes CLProgressController with DI-injected BLProgress service.
        /// </summary>
        /// <param name="blProgress">Progress tracking, reconciliation, and analytics business logic.</param>
        public CLProgressController(BLProgress blProgress)
        {
            _blProgress = blProgress;
        }

        /// <summary>
        /// Retrieves server-side paged, filtered, and sorted progress records (auto-scoped for Trainees).
        /// </summary>
        /// <remarks>
        /// Called from: Client HTTP GET /api/v1/progress/paged
        /// Process Logic:
        /// 1. Extracts caller identity from JWT claims.
        /// 2. Forces memberId filter to caller ID when caller role is Trainee.
        /// 3. Delegates query to BLProgress.GetPagedProgressAsync().
        /// </remarks>
        /// <param name="page">1-based page number.</param>
        /// <param name="pageSize">Records per page.</param>
        /// <param name="memberId">Optional member filter (overridden for Trainees).</param>
        /// <param name="status">Optional status filter ('Not Started', 'In Progress', 'Completed').</param>
        /// <param name="search">Optional text filter across member, module, or topic.</param>
        /// <param name="sortBy">Sort key (progressId, memberName, moduleName, topicName, hoursSpent, status).</param>
        /// <param name="sortDesc">Sort descending flag.</param>
        /// <returns>HTTP 200 OK with paged progress result.</returns>
        [HttpGet("paged")]
        [Authorize]
        public async Task<IActionResult> GetPaged(
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 10,
            [FromQuery] int? memberId = null,
            [FromQuery] string? status = null,
            [FromQuery] string? search = null,
            [FromQuery] string? sortBy = "progressId",
            [FromQuery] bool sortDesc = false)
        {
            var (callerId, callerRole) = GetCallerIdentity();
            int? effectiveMemberId = string.Equals(callerRole, "Trainee", StringComparison.OrdinalIgnoreCase)
                ? callerId
                : memberId;

            var paged = await _blProgress.GetPagedProgressAsync(page, pageSize, effectiveMemberId, status, search, sortBy, sortDesc);
            return Ok(Models.Response.Success(paged, "Paged progress records loaded."));
        }

        /// <summary>
        /// Lists completed topics awaiting Junior or Senior reconciliation (ReconcilerOrAdmin policy).
        /// </summary>
        /// <remarks>
        /// Called from: Client HTTP GET /api/v1/progress/pending
        /// </remarks>
        /// <returns>HTTP 200 OK with pending reconciliation list.</returns>
        [HttpGet("pending")]
        [Authorize(Policy = "ReconcilerOrAdmin")]
        public async Task<IActionResult> GetPending()
        {
            var list = await _blProgress.GetPendingReconciliationsAsync();
            return Ok(Models.Response.Success(list, $"Found {list.Count} item(s) awaiting reconciliation."));
        }

        /// <summary>
        /// Returns 2-dimensional GROUP BY completion dashboard (Member x Module).
        /// </summary>
        /// <remarks>
        /// Called from: Client HTTP GET /api/v1/progress/dashboard
        /// </remarks>
        /// <returns>HTTP 200 OK with dtoDashboardSummary list.</returns>
        [HttpGet("dashboard")]
        [Authorize]
        public async Task<IActionResult> GetDashboard()
        {
            var summary = await _blProgress.GetDashboardReportAsync();
            return Ok(Models.Response.Success(summary, $"Generated {summary.Count} Member x Module analytics row(s)."));
        }

        /// <summary>
        /// Updates trainee hours spent and topic completion status (Trainee or Admin role).
        /// </summary>
        /// <remarks>
        /// Called from: Client HTTP PUT /api/v1/progress/{id}/status
        /// Process Logic:
        /// 1. Reads caller ID and role from JWT claims.
        /// 2. Delegates ownership check, validation, and transactional save to BLProgress.UpdateProgressStatus().
        /// </remarks>
        /// <param name="id">Target progress record ID.</param>
        /// <param name="dto">Hours spent and status payload.</param>
        /// <returns>HTTP 200 OK with updated Progress entity.</returns>
        [HttpPut("{id:int:min(1)}/status")]
        [Authorize(Roles = "Trainee,Admin")]
        public IActionResult UpdateStatus([FromRoute] int id, [FromBody] dtoProgressUpdate dto)
        {
            var (callerId, callerRole) = GetCallerIdentity();
            var updated = _blProgress.UpdateProgressStatus(id, dto, callerId, callerRole);
            return Ok(Models.Response.Success(updated, $"Progress #{id} updated to '{updated.Status}'."));
        }

        /// <summary>
        /// Approves or rejects Junior/Senior reconciliation enforcing Completed -&gt; Jr -&gt; Sr order.
        /// </summary>
        /// <remarks>
        /// Called from: Client HTTP PUT /api/v1/progress/{id}/reconcile
        /// Process Logic:
        /// 1. Restricted by 'ReconcilerOrAdmin' policy.
        /// 2. Extracts reconciler ID from JWT claims and invokes BLProgress.Reconcile().
        /// </remarks>
        /// <param name="id">Target progress record ID.</param>
        /// <param name="dto">Reconciliation tier and decision payload.</param>
        /// <returns>HTTP 200 OK with updated Progress entity.</returns>
        [HttpPut("{id:int:min(1)}/reconcile")]
        [Authorize(Policy = "ReconcilerOrAdmin")]
        public IActionResult Reconcile([FromRoute] int id, [FromBody] dtoReconcileProgress dto)
        {
            var (reconcilerId, _) = GetCallerIdentity();
            var updated = _blProgress.Reconcile(id, dto, reconcilerId);
            return Ok(Models.Response.Success(updated, $"{dto.Tier} reconciliation marked '{dto.Decision}'."));
        }

        /// <summary>
        /// Extracts caller MemberId and RoleName from verified JWT ClaimsPrincipal.
        /// </summary>
        /// <remarks>
        /// Called from: CLProgressController.GetPaged(), UpdateStatus(), Reconcile()
        /// </remarks>
        /// <returns>Tuple of caller MemberId and RoleName.</returns>
        private (int MemberId, string RoleName) GetCallerIdentity()
        {
            int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out int memberId);
            string role = User.FindFirstValue(ClaimTypes.Role) ?? "Trainee";
            return (memberId, role);
        }
    }
}
