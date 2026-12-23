// Module Name: CLDiscussionController.cs
// Purpose: Thin ASP.NET Core controller for threaded batch/topic doubt discussions.
// Description: Allows authenticated members to view/post/reply and Admins to soft-delete messages.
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
    /// Manages batch discussion threads and replies.
    /// </summary>
    [ApiController]
    [Route("api/v1/discussions")]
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
        /// Retrieves active discussion threads and replies, optionally filtered by batch.
        /// </summary>
        /// <remarks>
        /// Called from: Client HTTP GET /api/v1/discussions
        /// </remarks>
        /// <param name="batchId">Optional batch ID filter.</param>
        /// <returns>HTTP 200 OK with ordered discussion messages.</returns>
        [HttpGet]
        [Authorize]
        public async Task<IActionResult> GetThreads([FromQuery] int? batchId = null)
        {
            var list = await _blDiscussion.GetThreadsAsync(batchId);
            return Ok(Models.Response.Success(list, $"Loaded {list.Count} discussion message(s)."));
        }

        /// <summary>
        /// Posts a new discussion thread or reply authored by the authenticated caller.
        /// </summary>
        /// <remarks>
        /// Called from: Client HTTP POST /api/v1/discussions
        /// Process Logic:
        /// 1. Extracts caller MemberId from JWT NameIdentifier claim.
        /// 2. Saves message via BLDiscussion.PostMessage().
        /// </remarks>
        /// <param name="dto">Discussion post or reply payload.</param>
        /// <returns>HTTP 201 Created with saved Discussion entity.</returns>
        [HttpPost]
        [Authorize]
        public IActionResult PostMessage([FromBody] dtoDiscussion dto)
        {
            int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out int authorId);
            var saved = _blDiscussion.PostMessage(dto, authorId);
            return StatusCode(StatusCodes.Status201Created, Models.Response.Success(saved, "Discussion post saved."));
        }

        /// <summary>
        /// Soft-deletes a discussion message (AdminOnly policy).
        /// </summary>
        /// <remarks>
        /// Called from: Client HTTP DELETE /api/v1/discussions/{id}
        /// </remarks>
        /// <param name="id">Target discussion ID.</param>
        /// <returns>HTTP 200 OK confirming deactivation.</returns>
        [HttpDelete("{id:int:min(1)}")]
        [Authorize(Policy = "AdminOnly")]
        public IActionResult DeleteMessage([FromRoute] int id)
        {
            _blDiscussion.Delete(id);
            return Ok(Models.Response.Success(new { DiscussionId = id, IsActive = false }, $"Discussion #{id} deleted."));
        }
    }
}
