// Module Name: MembersController.cs
// Purpose: Web API Controller for querying and managing training members and trainees.
// Description: Provides role-protected endpoints for listing trainees, inspecting member details,
//              and filtering members by training batch.
// Author: Milan Bhadarka

using System.Collections.Generic;
using System.Linq;
using System.Web.Http;
using BasicApiDemoFramework.Data;
using BasicApiDemoFramework.Models;
using ServiceStack.OrmLite;

namespace BasicApiDemoFramework.Controllers
{
    /// <summary>
    /// Manages member and trainee profile data.
    /// </summary>
    [RoutePrefix("api/v1/members")]
    public class MembersController : ApiController
    {
        /// <summary>
        /// Retrieves all registered members. Accessible to Admins and Reconcilers.
        /// </summary>
        /// <remarks>
        /// Called from: Member Roster Admin Grid
        /// Process Logic:
        /// 1. Queries 'members' table from MySQL database.
        /// 2. Sanitizes results (strips password hashes before returning).
        /// 3. Returns list of members.
        /// </remarks>
        /// <returns>ApiResponse containing list of Member profiles.</returns>
        [HttpGet]
        [Route("")]
        [Authorize(Roles = "Admin,Reconciler")]
        public IHttpActionResult GetAllMembers()
        {
            using (var db = DatabaseConfig.OpenDbConnection())
            {
                var members = db.Select<Member>();
                foreach (var m in members)
                {
                    m.Password = "********"; // Protect sensitive credential field
                }

                return Ok(ApiResponse<List<Member>>.Ok(members, "Members retrieved successfully."));
            }
        }

        /// <summary>
        /// Retrieves member profile by member identifier.
        /// </summary>
        /// <remarks>
        /// Called from: Member Details Modal
        /// Process Logic:
        /// 1. Queries database for member with specified ID.
        /// 2. If not found, throws KeyNotFoundException.
        /// 3. Hides password hash and returns Member object.
        /// </remarks>
        /// <param name="id">Member ID.</param>
        /// <returns>ApiResponse with Member profile.</returns>
        [HttpGet]
        [Route("{id:int}")]
        [Authorize]
        public IHttpActionResult GetMemberById(int id)
        {
            using (var db = DatabaseConfig.OpenDbConnection())
            {
                var member = db.SingleById<Member>(id);
                if (member == null)
                {
                    throw new KeyNotFoundException($"Member with ID {id} was not found.");
                }

                member.Password = "********";
                return Ok(ApiResponse<Member>.Ok(member, $"Member {id} profile loaded successfully."));
            }
        }

        /// <summary>
        /// Retrieves all trainees enrolled in a specific batch.
        /// </summary>
        /// <remarks>
        /// Called from: Batch Trainee List Tab
        /// Process Logic:
        /// 1. Queries members where BatchId matches input parameter.
        /// 2. Masks password fields.
        /// 3. Returns matching member collection.
        /// </remarks>
        /// <param name="batchId">Batch identifier.</param>
        /// <returns>ApiResponse with list of enrolled members.</returns>
        [HttpGet]
        [Route("by-batch/{batchId:int}")]
        [Authorize]
        public IHttpActionResult GetMembersByBatch(int batchId)
        {
            using (var db = DatabaseConfig.OpenDbConnection())
            {
                var batchMembers = db.Select<Member>(m => m.BatchId == batchId);
                foreach (var m in batchMembers)
                {
                    m.Password = "********";
                }

                return Ok(ApiResponse<List<Member>>.Ok(
                    batchMembers,
                    $"Retrieved {batchMembers.Count} members for batch {batchId}."));
            }
        }
    }
}
