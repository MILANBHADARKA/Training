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

        public CLProgressController(BLProgress blProgress)
        {
            _blProgress = blProgress;
        }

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

        [HttpGet("pending")]
        [Authorize(Policy = "ReconcilerOrAdmin")]
        public async Task<IActionResult> GetPending()
        {
            var list = await _blProgress.GetPendingReconciliationsAsync();
            return Ok(Models.Response.Success(list, $"Found {list.Count} item(s) awaiting reconciliation."));
        }

        [HttpGet("dashboard")]
        [Authorize]
        public async Task<IActionResult> GetDashboard()
        {
            var summary = await _blProgress.GetDashboardReportAsync();
            return Ok(Models.Response.Success(summary, $"Generated {summary.Count} Member x Module analytics row(s)."));
        }

        [HttpPut("{id:int:min(1)}/status")]
        [Authorize(Roles = "Trainee,Admin")]
        public IActionResult UpdateStatus([FromRoute] int id, [FromBody] dtoProgressUpdate dto)
        {
            var (callerId, callerRole) = GetCallerIdentity();
            var updated = _blProgress.UpdateProgressStatus(id, dto, callerId, callerRole);
            return Ok(Models.Response.Success(updated, $"Progress #{id} updated to '{updated.Status}'."));
        }

        [HttpPut("{id:int:min(1)}/reconcile")]
        [Authorize(Policy = "ReconcilerOrAdmin")]
        public IActionResult Reconcile([FromRoute] int id, [FromBody] dtoReconcileProgress dto)
        {
            var (reconcilerId, _) = GetCallerIdentity();
            var updated = _blProgress.Reconcile(id, dto, reconcilerId);
            return Ok(Models.Response.Success(updated, $"{dto.Tier} reconciliation marked '{dto.Decision}'."));
        }

        private (int MemberId, string RoleName) GetCallerIdentity()
        {
            int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out int memberId);
            string role = User.FindFirstValue(ClaimTypes.Role) ?? "Trainee";
            return (memberId, role);
        }
    }
}
