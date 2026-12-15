// Module Name: ProgressController.cs
// Purpose: Web API Controller for topic progress tracking and reconciliation workflow.
// Description: Implements endpoints for updating trainee progress logs and managing multi-tier
//              reconciler reviews (Junior / Senior approval workflows).
// Author: Milan Bhadarka

using System;
using System.Collections.Generic;
using System.Security.Claims;
using System.Web.Http;
using BasicApiDemoFramework.Data;
using BasicApiDemoFramework.Models;
using ServiceStack.OrmLite;

namespace BasicApiDemoFramework.Controllers
{
    /// <summary>
    /// Manages trainee topic progress entries and reconciliation workflow states.
    /// </summary>
    [RoutePrefix("api/v1/progress")]
    public class ProgressController : ApiController
    {
        /// <summary>
        /// Retrieves all topic progress records for a specified member.
        /// </summary>
        /// <remarks>
        /// Called from: Trainee Dashboard, Reconciler Review Grid
        /// Process Logic:
        /// 1. Queries 'progress' table in MySQL for records matching memberId.
        /// 2. Returns progress list wrapped in ApiResponse.
        /// </remarks>
        /// <param name="memberId">Trainee member ID.</param>
        /// <returns>ApiResponse containing list of Progress entities.</returns>
        [HttpGet]
        [Route("member/{memberId:int}")]
        [Authorize]
        public IHttpActionResult GetProgressByMember(int memberId)
        {
            using (var db = DatabaseConfig.OpenDbConnection())
            {
                var progressList = db.Select<Progress>(p => p.MemberId == memberId);
                return Ok(ApiResponse<List<Progress>>.Ok(
                    progressList,
                    $"Found {progressList.Count} progress records for member {memberId}."));
            }
        }

        /// <summary>
        /// Updates hours spent and progress status. Accessible to Trainees and Admins.
        /// </summary>
        /// <remarks>
        /// Called from: Trainee Daily Log Modal
        /// Process Logic:
        /// 1. Validates model state.
        /// 2. Fetches existing progress record by ID.
        /// 3. Updates HoursSpent and Status ('Not Started', 'In Progress', 'Completed').
        /// 4. If Status is 'Completed', assigns CompletedOn to today's date.
        /// 5. Resets reconciliation status to 'Pending' upon edits.
        /// 6. Saves to MySQL and returns updated record.
        /// </remarks>
        /// <param name="id">Progress record primary key ID.</param>
        /// <param name="dto">Progress update payload.</param>
        /// <returns>ApiResponse with updated Progress entity.</returns>
        [HttpPut]
        [Route("{id:int}/status")]
        [Authorize(Roles = "Trainee,Admin")]
        public IHttpActionResult UpdateProgressStatus(int id, [FromBody] UpdateProgressDto dto)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            using (var db = DatabaseConfig.OpenDbConnection())
            {
                var record = db.SingleById<Progress>(id);
                if (record == null)
                {
                    throw new KeyNotFoundException($"Progress record with ID {id} was not found.");
                }

                record.HoursSpent = dto.HoursSpent;
                record.Status = dto.Status;
                record.UpdatedAt = DateTime.UtcNow;

                if (string.Equals(dto.Status, "Completed", StringComparison.OrdinalIgnoreCase))
                {
                    record.CompletedOn = DateTime.Today;
                }

                // Any modification resets reconciliation to Pending review
                record.JrReconcile = "Pending";
                record.SrReconcile = "Pending";

                db.Update(record);

                return Ok(ApiResponse<Progress>.Ok(record, "Progress updated successfully. Ready for reconciliation."));
            }
        }

        /// <summary>
        /// Records a reconciliation decision (Approved/Rejected) by a Reconciler or Admin.
        /// </summary>
        /// <remarks>
        /// Called from: Reconciler Review Grid Action Buttons
        /// Process Logic:
        /// 1. Validates model input.
        /// 2. Resolves caller's MemberId from ClaimsPrincipal.
        /// 3. Updates JrReconcile or SrReconcile field based on specified review tier.
        /// 4. Records reconciler member ID and approval timestamp.
        /// 5. Saves changes to database.
        /// </remarks>
        /// <param name="id">Progress record primary key ID.</param>
        /// <param name="dto">Reconciliation decision payload.</param>
        /// <returns>ApiResponse confirming reconciliation decision.</returns>
        [HttpPut]
        [Route("{id:int}/reconcile")]
        [Authorize(Roles = "Reconciler,Admin")]
        public IHttpActionResult ReconcileProgress(int id, [FromBody] ReconcileProgressDto dto)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var identity = User.Identity as ClaimsIdentity;
            int reconcilerId = 0;
            int.TryParse(identity?.FindFirst(ClaimTypes.NameIdentifier)?.Value, out reconcilerId);

            using (var db = DatabaseConfig.OpenDbConnection())
            {
                var record = db.SingleById<Progress>(id);
                if (record == null)
                {
                    throw new KeyNotFoundException($"Progress record with ID {id} was not found.");
                }

                if (string.Equals(dto.Tier, "Junior", StringComparison.OrdinalIgnoreCase))
                {
                    record.JrReconcile = dto.Decision;
                    record.JrReconcilerId = reconcilerId;
                    record.JrApprovedOn = DateTime.UtcNow;
                }
                else
                {
                    record.SrReconcile = dto.Decision;
                    record.SrReconcilerId = reconcilerId;
                    record.SrApprovedOn = DateTime.UtcNow;
                }

                record.UpdatedAt = DateTime.UtcNow;
                db.Update(record);

                return Ok(ApiResponse<Progress>.Ok(
                    record,
                    $"{dto.Tier} reconciliation decision ({dto.Decision}) recorded successfully."));
            }
        }
    }
}
