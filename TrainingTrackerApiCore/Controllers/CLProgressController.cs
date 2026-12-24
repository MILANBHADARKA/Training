// Module Name: CLProgressController.cs
// Purpose: Thin ASP.NET Core controller for progress CRUD, dual-tier reconciliation, and dashboards.
// Description: Enforces strict separation of duties between Trainee status updates, Junior review,
//              Senior review, and Admin/Reconciler CRUD + batch sync utility.
// Author: Milan Bhadarka

using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TrainingTrackerApiCore.BL;
using TrainingTrackerApiCore.Models.DTO;

namespace TrainingTrackerApiCore.Controllers
{
    /// <summary>
    /// Manages topic progress CRUD, dual-tier Jr/Sr reconciliation, and Member x Module dashboards.
    /// </summary>
    [ApiController]
    [Route("api/progress")]
    [Authorize]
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
        /// Retrieves active progress records with optional filters (auto-scoped for Trainees).
        /// </summary>
        /// <remarks>
        /// Called from: Client HTTP GET /api/progress
        /// </remarks>
        /// <param name="memberId">Optional member filter (overridden for Trainees).</param>
        /// <param name="status">Optional status filter.</param>
        /// <param name="search">Optional text search filter.</param>
        /// <returns>HTTP 200 OK with dtoProgressView list.</returns>
        [HttpGet]
        public async Task<IActionResult> GetAll(
            [FromQuery] int? memberId = null,
            [FromQuery] string? status = null,
            [FromQuery] string? search = null)
        {
            var (callerId, callerRole) = GetCallerIdentity();
            int? effectiveMemberId = string.Equals(callerRole, "Trainee", StringComparison.OrdinalIgnoreCase)
                ? callerId
                : memberId;

            var list = await _blProgress.GetProgressListAsync(effectiveMemberId, status, search);
            return Ok(Models.Response.Success(list, $"Loaded {list.Count} progress record(s)."));
        }

        /// <summary>
        /// Retrieves a single active joined progress record (Trainees restricted to own records).
        /// </summary>
        /// <remarks>
        /// Called from: Client HTTP GET /api/progress/{id}
        /// </remarks>
        /// <param name="id">Target progress record ID.</param>
        /// <returns>HTTP 200 OK with dtoProgressView.</returns>
        [HttpGet("{id:int:min(1)}")]
        public async Task<IActionResult> GetById([FromRoute] int id)
        {
            var (callerId, callerRole) = GetCallerIdentity();
            var view = await _blProgress.GetProgressViewByIdAsync(id, callerId, callerRole);
            return Ok(Models.Response.Success(view, $"Progress #{id} retrieved."));
        }

        /// <summary>
        /// Lists completed topics awaiting Junior or Senior reconciliation (ReconcilerOrAdmin policy).
        /// </summary>
        /// <remarks>
        /// Called from: Client HTTP GET /api/progress/pending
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
        /// Returns 2-dimensional GROUP BY completion dashboard (ReconcilerOrAdmin policy).
        /// </summary>
        /// <remarks>
        /// Called from: Client HTTP GET /api/progress/dashboard
        /// </remarks>
        /// <returns>HTTP 200 OK with dtoDashboardSummary list.</returns>
        [HttpGet("dashboard")]
        [Authorize(Policy = "ReconcilerOrAdmin")]
        public async Task<IActionResult> GetDashboard()
        {
            var summary = await _blProgress.GetDashboardReportAsync();
            return Ok(Models.Response.Success(summary, $"Generated {summary.Count} Member x Module analytics row(s)."));
        }

        /// <summary>
        /// Manually adds a progress record for a trainee and topic (ReconcilerOrAdmin policy).
        /// </summary>
        /// <remarks>
        /// Called from: Client HTTP POST /api/progress
        /// </remarks>
        /// <param name="dto">Progress creation payload.</param>
        /// <returns>HTTP 201 Created with saved Progress entity.</returns>
        [HttpPost]
        [Authorize(Policy = "ReconcilerOrAdmin")]
        public IActionResult CreateProgress([FromBody] dtoCreateProgress dto)
        {
            var created = _blProgress.CreateProgress(dto);
            return StatusCode(StatusCodes.Status201Created,
                Models.Response.Success(created, $"Progress #{created.ProgressId} saved."));
        }

        /// <summary>
        /// Updates hours spent and status on behalf of a trainee (ReconcilerOrAdmin policy).
        /// </summary>
        /// <remarks>
        /// Called from: Client HTTP PUT /api/progress/{id}
        /// </remarks>
        /// <param name="id">Target progress ID.</param>
        /// <param name="dto">Hours spent and status payload.</param>
        /// <returns>HTTP 200 OK with updated Progress entity.</returns>
        [HttpPut("{id:int:min(1)}")]
        [Authorize(Policy = "ReconcilerOrAdmin")]
        public IActionResult UpdateByStaff([FromRoute] int id, [FromBody] dtoProgressUpdate dto)
        {
            var (callerId, callerRole) = GetCallerIdentity();
            var updated = _blProgress.UpdateProgressStatus(id, dto, callerId, callerRole);
            return Ok(Models.Response.Success(updated, $"Progress #{id} updated by {callerRole}."));
        }

        /// <summary>
        /// Updates trainee's own hours spent and topic completion status (Trainee or Admin).
        /// </summary>
        /// <remarks>
        /// Called from: Client HTTP PUT /api/progress/{id}/status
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
        /// Approves or rejects Junior reconciliation tier with optional remarks (JrReconcilerOrAdmin policy).
        /// </summary>
        /// <remarks>
        /// Called from: Client HTTP PUT /api/progress/{id}/reconcile/junior
        /// </remarks>
        /// <param name="id">Target progress record ID.</param>
        /// <param name="dto">Decision and optional remarks payload.</param>
        /// <returns>HTTP 200 OK with updated Progress entity.</returns>
        [HttpPut("{id:int:min(1)}/reconcile/junior")]
        [Authorize(Policy = "JrReconcilerOrAdmin")]
        public IActionResult ReconcileJunior([FromRoute] int id, [FromBody] dtoReconcileDecision dto)
        {
            var (reconcilerId, _) = GetCallerIdentity();
            var updated = _blProgress.ReconcileJunior(id, dto, reconcilerId);
            return Ok(Models.Response.Success(updated, $"Junior reconciliation marked '{dto.Decision}'."));
        }

        /// <summary>
        /// Approves or rejects Senior reconciliation tier with optional remarks (SrReconcilerOrAdmin policy).
        /// </summary>
        /// <remarks>
        /// Called from: Client HTTP PUT /api/progress/{id}/reconcile/senior
        /// </remarks>
        /// <param name="id">Target progress record ID.</param>
        /// <param name="dto">Decision and optional remarks payload.</param>
        /// <returns>HTTP 200 OK with updated Progress entity.</returns>
        [HttpPut("{id:int:min(1)}/reconcile/senior")]
        [Authorize(Policy = "SrReconcilerOrAdmin")]
        public IActionResult ReconcileSenior([FromRoute] int id, [FromBody] dtoReconcileDecision dto)
        {
            var (reconcilerId, _) = GetCallerIdentity();
            var updated = _blProgress.ReconcileSenior(id, dto, reconcilerId);
            return Ok(Models.Response.Success(updated, $"Senior reconciliation marked '{dto.Decision}'."));
        }

        /// <summary>
        /// Soft-deletes a progress record (ReconcilerOrAdmin policy).
        /// </summary>
        /// <remarks>
        /// Called from: Client HTTP DELETE /api/progress/{id}
        /// </remarks>
        /// <param name="id">Target progress ID.</param>
        /// <returns>HTTP 200 OK confirming deactivation.</returns>
        [HttpDelete("{id:int:min(1)}")]
        [Authorize(Policy = "ReconcilerOrAdmin")]
        public IActionResult Delete([FromRoute] int id)
        {
            _blProgress.DeleteProgress(id);
            return Ok(Models.Response.Success(new { ProgressId = id, IsActive = false }, $"Progress #{id} deactivated."));
        }

        /// <summary>
        /// Admin utility seeding any missing Progress rows across a batch's assigned modules.
        /// </summary>
        /// <remarks>
        /// Called from: Client HTTP POST /api/progress/sync-batch/{batchId}
        /// </remarks>
        /// <param name="batchId">Target batch ID.</param>
        /// <returns>HTTP 200 OK reporting inserted row count.</returns>
        [HttpPost("sync-batch/{batchId:int:min(1)}")]
        [Authorize(Policy = "AdminOnly")]
        public IActionResult SyncBatch([FromRoute] int batchId)
        {
            int inserted = _blProgress.SyncBatchProgress(batchId);
            return Ok(Models.Response.Success(new { BatchId = batchId, InsertedRows = inserted },
                $"Batch #{batchId} synced. Inserted {inserted} missing progress row(s)."));
        }

        /// <summary>
        /// Extracts caller MemberId and RoleName from verified JWT ClaimsPrincipal.
        /// </summary>
        /// <returns>Tuple of caller MemberId and RoleName.</returns>
        private (int MemberId, string RoleName) GetCallerIdentity()
        {
            int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out int memberId);
            string role = User.FindFirstValue(ClaimTypes.Role) ?? "Trainee";
            return (memberId, role);
        }
    }
}
