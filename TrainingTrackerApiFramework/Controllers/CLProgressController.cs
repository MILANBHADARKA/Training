// Module Name: CLProgressController.cs
// Purpose: Request/Response controller for progress CRUD, dual-tier Jr/Sr reconciliation, and dashboards.
// Description: Enforces separation of duties (Trainee status update vs JrReconciler vs SrReconciler
//              vs Admin), with non-paged filtered reads (paged API removed).
// Author: Milan Bhadarka

using System;
using System.Net;
using System.Security.Claims;
using System.Web.Http;
using TrainingTrackerApiFramework.BL;
using TrainingTrackerApiFramework.Filters;
using TrainingTrackerApiFramework.Models;
using TrainingTrackerApiFramework.Models.DTO;

namespace TrainingTrackerApiFramework.Controllers
{
    /// <summary>
    /// Manages trainee progress CRUD, dual-tier reconciliation approvals, and completion analytics.
    /// </summary>
    [RoutePrefix("api/v1/progress")]
    [RoleAuthorize]
    public class CLProgressController : ApiController
    {
        private readonly BLProgress _blProgress = new BLProgress();

        /// <summary>
        /// Retrieves active progress records with optional filters (auto-scoped for Trainees).
        /// </summary>
        [HttpGet]
        [Route("")]
        public IHttpActionResult GetAll(int? memberId = null, string? status = null, string? search = null)
        {
            var (callerId, callerRole) = GetCallerIdentity();
            int? effectiveMemberId = string.Equals(callerRole, "Trainee", StringComparison.OrdinalIgnoreCase)
                ? callerId
                : memberId;

            var list = _blProgress.GetProgressList(effectiveMemberId, status, search);
            return Ok(Response.Success(list, $"Loaded {list.Count} progress record(s)."));
        }

        /// <summary>
        /// Retrieves a single active progress record by ID (Trainees restricted to own records).
        /// </summary>
        [HttpGet]
        [Route("{id:int}")]
        public IHttpActionResult GetById(int id)
        {
            var (callerId, callerRole) = GetCallerIdentity();
            var view = _blProgress.GetProgressViewById(id, callerId, callerRole);
            return Ok(Response.Success(view, $"Progress #{id} retrieved."));
        }

        /// <summary>
        /// Lists completed topics awaiting Junior or Senior reconciliation (JrReconciler/SrReconciler/Admin).
        /// </summary>
        [HttpGet]
        [Route("pending")]
        [RoleAuthorize(Roles = "JrReconciler,SrReconciler,Admin")]
        public IHttpActionResult GetPendingReconciliations()
        {
            var pending = _blProgress.GetPendingReconciliations();
            return Ok(Response.Success(pending, $"Found {pending.Count} item(s) awaiting reconciliation."));
        }

        /// <summary>
        /// Returns 2-dimensional GROUP BY completion dashboard (JrReconciler/SrReconciler/Admin).
        /// </summary>
        [HttpGet]
        [Route("dashboard")]
        [RoleAuthorize(Roles = "JrReconciler,SrReconciler,Admin")]
        public IHttpActionResult GetDashboard()
        {
            var summary = _blProgress.GetDashboardReport();
            return Ok(Response.Success(summary, $"Generated {summary.Count} Member x Module analytics row(s)."));
        }

        /// <summary>
        /// Manually adds a progress record for a trainee and topic (JrReconciler/SrReconciler/Admin).
        /// </summary>
        [HttpPost]
        [Route("")]
        [RoleAuthorize(Roles = "JrReconciler,SrReconciler,Admin")]
        public IHttpActionResult CreateProgress([FromBody] dtoCreateProgress dto)
        {
            var created = _blProgress.CreateProgress(dto);
            return Content(HttpStatusCode.Created, Response.Success(created, $"Progress #{created.ProgressId} saved."));
        }

        /// <summary>
        /// Updates hours spent and status on behalf of a trainee (JrReconciler/SrReconciler/Admin).
        /// </summary>
        [HttpPut]
        [Route("{id:int}")]
        [RoleAuthorize(Roles = "JrReconciler,SrReconciler,Admin")]
        public IHttpActionResult UpdateByStaff(int id, [FromBody] dtoProgressUpdate dto)
        {
            var (callerId, callerRole) = GetCallerIdentity();
            var updated = _blProgress.UpdateProgressStatus(id, dto, callerId, callerRole);
            return Ok(Response.Success(updated, $"Progress #{id} updated by {callerRole}."));
        }

        /// <summary>
        /// Updates trainee's own hours spent and topic completion status (Trainee or Admin).
        /// </summary>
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
        /// Approves or rejects Junior reconciliation tier with optional remarks (JrReconciler/Admin).
        /// </summary>
        [HttpPut]
        [Route("{id:int}/reconcile/junior")]
        [RoleAuthorize(Roles = "JrReconciler,Admin")]
        public IHttpActionResult ReconcileJunior(int id, [FromBody] dtoReconcileDecision dto)
        {
            var (reconcilerId, _) = GetCallerIdentity();
            var updated = _blProgress.ReconcileJunior(id, dto, reconcilerId);
            return Ok(Response.Success(updated, $"Junior reconciliation marked '{dto.Decision}'."));
        }

        /// <summary>
        /// Approves or rejects Senior reconciliation tier with optional remarks (SrReconciler/Admin).
        /// </summary>
        [HttpPut]
        [Route("{id:int}/reconcile/senior")]
        [RoleAuthorize(Roles = "SrReconciler,Admin")]
        public IHttpActionResult ReconcileSenior(int id, [FromBody] dtoReconcileDecision dto)
        {
            var (reconcilerId, _) = GetCallerIdentity();
            var updated = _blProgress.ReconcileSenior(id, dto, reconcilerId);
            return Ok(Response.Success(updated, $"Senior reconciliation marked '{dto.Decision}'."));
        }

        /// <summary>
        /// Soft-deletes a progress record (JrReconciler/SrReconciler/Admin).
        /// </summary>
        [HttpDelete]
        [Route("{id:int}")]
        [RoleAuthorize(Roles = "JrReconciler,SrReconciler,Admin")]
        public IHttpActionResult Delete(int id)
        {
            _blProgress.DeleteProgress(id);
            return Ok(Response.Success(new { ProgressId = id, IsActive = false }, $"Progress #{id} deactivated."));
        }

        private (int MemberId, string RoleName) GetCallerIdentity()
        {
            var identity = User.Identity as ClaimsIdentity;
            int.TryParse(identity?.FindFirst(ClaimTypes.NameIdentifier)?.Value, out int memberId);
            string role = identity?.FindFirst(ClaimTypes.Role)?.Value ?? "Trainee";
            return (memberId, role);
        }
    }
}
