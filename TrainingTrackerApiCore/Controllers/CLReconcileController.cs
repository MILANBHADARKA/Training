// Module Name: CLReconcileController.cs
// Purpose: Thin ASP.NET Core controller serving dedicated Junior and Senior review queues & history.
// Description: Enforces JrReconcilerOrAdmin and SrReconcilerOrAdmin policies so each reviewer role
//              receives only its own pending queue and personal review history (Admins see all).
// Author: Milan Bhadarka

using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TrainingTrackerApiCore.BL;

namespace TrainingTrackerApiCore.Controllers
{
    /// <summary>
    /// Provides role-scoped pending queues and review histories for Junior and Senior reconcilers.
    /// </summary>
    [ApiController]
    [Route("api/reconcile")]
    public class CLReconcileController : ControllerBase
    {
        private readonly BLProgress _blProgress;

        /// <summary>
        /// Initializes CLReconcileController with DI-injected BLProgress service.
        /// </summary>
        /// <param name="blProgress">Progress and reconciliation business logic.</param>
        public CLReconcileController(BLProgress blProgress)
        {
            _blProgress = blProgress;
        }

        /// <summary>
        /// Lists completed topics awaiting Junior reconciliation (JrReconcilerOrAdmin policy).
        /// </summary>
        /// <remarks>
        /// Called from: Client HTTP GET /api/reconcile/junior/pending
        /// </remarks>
        /// <returns>HTTP 200 OK with pending Junior queue.</returns>
        [HttpGet("junior/pending")]
        [Authorize(Policy = "JrReconcilerOrAdmin")]
        public async Task<IActionResult> GetJuniorPending()
        {
            var list = await _blProgress.GetJuniorPendingAsync();
            return Ok(Models.Response.Success(list, $"Found {list.Count} item(s) awaiting Junior review."));
        }

        /// <summary>
        /// Lists Junior reconciliation history (scoped to caller unless Admin).
        /// </summary>
        /// <remarks>
        /// Called from: Client HTTP GET /api/reconcile/junior/history
        /// </remarks>
        /// <returns>HTTP 200 OK with Junior review history.</returns>
        [HttpGet("junior/history")]
        [Authorize(Policy = "JrReconcilerOrAdmin")]
        public async Task<IActionResult> GetJuniorHistory()
        {
            int? filterId = GetHistoryReconcilerFilter();
            var list = await _blProgress.GetJuniorHistoryAsync(filterId);
            return Ok(Models.Response.Success(list, $"Loaded {list.Count} Junior review record(s)."));
        }

        /// <summary>
        /// Lists Junior-approved topics awaiting Senior reconciliation (SrReconcilerOrAdmin policy).
        /// </summary>
        /// <remarks>
        /// Called from: Client HTTP GET /api/reconcile/senior/pending
        /// </remarks>
        /// <returns>HTTP 200 OK with pending Senior queue.</returns>
        [HttpGet("senior/pending")]
        [Authorize(Policy = "SrReconcilerOrAdmin")]
        public async Task<IActionResult> GetSeniorPending()
        {
            var list = await _blProgress.GetSeniorPendingAsync();
            return Ok(Models.Response.Success(list, $"Found {list.Count} item(s) awaiting Senior review."));
        }

        /// <summary>
        /// Lists Senior reconciliation history (scoped to caller unless Admin).
        /// </summary>
        /// <remarks>
        /// Called from: Client HTTP GET /api/reconcile/senior/history
        /// </remarks>
        /// <returns>HTTP 200 OK with Senior review history.</returns>
        [HttpGet("senior/history")]
        [Authorize(Policy = "SrReconcilerOrAdmin")]
        public async Task<IActionResult> GetSeniorHistory()
        {
            int? filterId = GetHistoryReconcilerFilter();
            var list = await _blProgress.GetSeniorHistoryAsync(filterId);
            return Ok(Models.Response.Success(list, $"Loaded {list.Count} Senior review record(s)."));
        }

        /// <summary>
        /// Returns null for Admins (all history) or caller MemberId for reconcilers.
        /// </summary>
        /// <returns>Optional reconciler member ID filter.</returns>
        private int? GetHistoryReconcilerFilter()
        {
            string role = User.FindFirstValue(ClaimTypes.Role) ?? string.Empty;
            if (string.Equals(role, "Admin", StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }
            int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out int memberId);
            return memberId;
        }
    }
}
