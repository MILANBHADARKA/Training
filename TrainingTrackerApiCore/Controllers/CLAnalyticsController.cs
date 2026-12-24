// Module Name: CLAnalyticsController.cs
// Purpose: Thin ASP.NET Core controller serving Admin and Reconciler KPI & chart analytics endpoints.
// Description: Exposes system-wide overview KPIs, per-batch completion summaries, and individual
//              member report cards (with Trainee self-only enforcement).
// Author: Milan Bhadarka

using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TrainingTrackerApiCore.BL;

namespace TrainingTrackerApiCore.Controllers
{
    /// <summary>
    /// Serves Admin/Reconciler overview KPIs, batch charts, and member report cards.
    /// </summary>
    [ApiController]
    [Route("api/analytics")]
    public class CLAnalyticsController : ControllerBase
    {
        private readonly BLAnalytics _blAnalytics;

        /// <summary>
        /// Initializes CLAnalyticsController with DI-injected BLAnalytics service.
        /// </summary>
        /// <param name="blAnalytics">Analytics business logic.</param>
        public CLAnalyticsController(BLAnalytics blAnalytics)
        {
            _blAnalytics = blAnalytics;
        }

        /// <summary>
        /// Returns top-level KPI summary counts and overall completion percentage (ReconcilerOrAdmin).
        /// </summary>
        /// <remarks>
        /// Called from: Client HTTP GET /api/analytics/overview
        /// </remarks>
        /// <returns>HTTP 200 OK with dtoAnalyticsOverview.</returns>
        [HttpGet("overview")]
        [Authorize(Policy = "ReconcilerOrAdmin")]
        public async Task<IActionResult> GetOverview()
        {
            var overview = await _blAnalytics.GetOverviewAsync();
            return Ok(Models.Response.Success(overview, "Analytics overview loaded."));
        }

        /// <summary>
        /// Returns per-batch completion summaries for chart visualizations (ReconcilerOrAdmin).
        /// </summary>
        /// <remarks>
        /// Called from: Client HTTP GET /api/analytics/batch-summary
        /// </remarks>
        /// <returns>HTTP 200 OK with dtoBatchSummary list.</returns>
        [HttpGet("batch-summary")]
        [Authorize(Policy = "ReconcilerOrAdmin")]
        public async Task<IActionResult> GetBatchSummary()
        {
            var list = await _blAnalytics.GetBatchSummaryAsync();
            return Ok(Models.Response.Success(list, $"Generated {list.Count} batch summary row(s)."));
        }

        /// <summary>
        /// Returns an individual member report card (Trainees restricted strictly to their own ID).
        /// </summary>
        /// <remarks>
        /// Called from: Client HTTP GET /api/analytics/members/{memberId}/report
        /// </remarks>
        /// <param name="memberId">Target member ID.</param>
        /// <returns>HTTP 200 OK with dtoTraineeDashboard.</returns>
        [HttpGet("members/{memberId:int:min(1)}/report")]
        [Authorize]
        public async Task<IActionResult> GetMemberReport([FromRoute] int memberId)
        {
            string role = User.FindFirstValue(ClaimTypes.Role) ?? "Trainee";
            int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out int callerId);

            if (string.Equals(role, "Trainee", StringComparison.OrdinalIgnoreCase) && memberId != callerId)
            {
                throw new UnauthorizedAccessException("Trainees can only view their own report card.");
            }

            var report = await _blAnalytics.GetMemberReportAsync(memberId);
            return Ok(Models.Response.Success(report, $"Report card loaded for Member #{memberId}."));
        }
    }
}
