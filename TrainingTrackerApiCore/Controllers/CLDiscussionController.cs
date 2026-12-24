// Module Name: CLDiscussionController.cs
// Purpose: Thin ASP.NET Core controller for threaded batch/topic doubt discussions.
// Description: Scopes Trainees strictly to their own batch, restricts edits to the original author,
//              and allows author, Admin, or SrReconciler soft-deletion (preserving reply threads).
// Author: Milan Bhadarka

using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TrainingTrackerApiCore.BL;
using TrainingTrackerApiCore.Models.DTO;

namespace TrainingTrackerApiCore.Controllers
{
    /// <summary>
    /// Manages batch discussion threads, edits, and soft-deletes.
    /// </summary>
    [ApiController]
    [Route("api/discussions")]
    [Authorize]
    public class CLDiscussionController : ControllerBase
    {
        private readonly BLDiscussion _blDiscussion;

        /// <summary>
        /// Initializes CLDiscussionController with DI-injected BLDiscussion service.
        /// </summary>
        /// <param name="blDiscussion">Discussion thread business logic.</param>
        public CLDiscussionController(BLDiscussion blDiscussion)
        {
            _blDiscussion = blDiscussion;
        }

        /// <summary>
        /// Retrieves discussion threads (Trainees automatically scoped to their own batch).
        /// </summary>
        /// <remarks>
        /// Called from: Client HTTP GET /api/discussions
        /// </remarks>
        /// <param name="batchId">Optional batch ID filter (overridden for Trainees).</param>
        /// <param name="topicId">Optional topic ID filter.</param>
        /// <returns>HTTP 200 OK with ordered discussion messages.</returns>
        [HttpGet]
        public async Task<IActionResult> GetThreads([FromQuery] int? batchId = null, [FromQuery] int? topicId = null)
        {
            var (callerId, callerRole) = GetCallerIdentity();
            var list = await _blDiscussion.GetThreadsAsync(callerId, callerRole, batchId, topicId);
            return Ok(Models.Response.Success(list, $"Loaded {list.Count} discussion message(s)."));
        }

        /// <summary>
        /// Posts a new discussion thread or reply (Trainees forced to their own batch).
        /// </summary>
        /// <remarks>
        /// Called from: Client HTTP POST /api/discussions
        /// </remarks>
        /// <param name="dto">Discussion post or reply payload.</param>
        /// <returns>HTTP 201 Created with saved Discussion entity.</returns>
        [HttpPost]
        public IActionResult PostMessage([FromBody] dtoDiscussion dto)
        {
            var (authorId, authorRole) = GetCallerIdentity();
            var saved = _blDiscussion.PostMessage(dto, authorId, authorRole);
            return StatusCode(StatusCodes.Status201Created, Models.Response.Success(saved, "Discussion post saved."));
        }

        /// <summary>
        /// Edits an existing discussion message (original author only).
        /// </summary>
        /// <remarks>
        /// Called from: Client HTTP PUT /api/discussions/{id}
        /// </remarks>
        /// <param name="id">Target discussion ID.</param>
        /// <param name="dto">Updated message content DTO.</param>
        /// <returns>HTTP 200 OK with updated Discussion entity.</returns>
        [HttpPut("{id:int:min(1)}")]
        public IActionResult UpdateMessage([FromRoute] int id, [FromBody] dtoUpdateDiscussion dto)
        {
            var (callerId, _) = GetCallerIdentity();
            var updated = _blDiscussion.UpdateMessage(id, dto, callerId);
            return Ok(Models.Response.Success(updated, $"Discussion #{id} updated."));
        }

        /// <summary>
        /// Soft-deletes a discussion message (author, Admin, or SrReconciler only).
        /// </summary>
        /// <remarks>
        /// Called from: Client HTTP DELETE /api/discussions/{id}
        /// </remarks>
        /// <param name="id">Target discussion ID.</param>
        /// <returns>HTTP 200 OK confirming deactivation.</returns>
        [HttpDelete("{id:int:min(1)}")]
        public IActionResult DeleteMessage([FromRoute] int id)
        {
            var (callerId, callerRole) = GetCallerIdentity();
            _blDiscussion.Delete(id, callerId, callerRole);
            return Ok(Models.Response.Success(new { DiscussionId = id, IsActive = false }, $"Discussion #{id} deleted."));
        }

        /// <summary>
        /// Extracts caller MemberId and RoleName from verified JWT claims.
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
