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

        public CLDiscussionController(BLDiscussion blDiscussion)
        {
            _blDiscussion = blDiscussion;
        }

        [HttpGet]
        [Authorize]
        public async Task<IActionResult> GetThreads([FromQuery] int? batchId = null)
        {
            var list = await _blDiscussion.GetThreadsAsync(batchId);
            return Ok(Models.Response.Success(list, $"Loaded {list.Count} discussion message(s)."));
        }

        [HttpPost]
        [Authorize]
        public IActionResult PostMessage([FromBody] dtoDiscussion dto)
        {
            int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out int authorId);
            var saved = _blDiscussion.PostMessage(dto, authorId);
            return StatusCode(StatusCodes.Status201Created, Models.Response.Success(saved, "Discussion post saved."));
        }

        [HttpDelete("{id:int:min(1)}")]
        [Authorize(Policy = "AdminOnly")]
        public IActionResult DeleteMessage([FromRoute] int id)
        {
            _blDiscussion.Delete(id);
            return Ok(Models.Response.Success(new { DiscussionId = id, IsActive = false }, $"Discussion #{id} deleted."));
        }
    }
}
