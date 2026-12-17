// Module Name: CLDiscussionController.cs
// Purpose: Request/Response controller for threaded batch/topic doubt discussions.
// Description: Exposes authenticated endpoints for viewing discussion threads, posting new doubts,
//              replying to existing threads, and Admin moderation soft-deletes.
// Author: Milan Bhadarka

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
    /// Manages batch doubt discussions and threaded replies.
    /// </summary>
    [RoutePrefix("api/v1/discussions")]
    public class CLDiscussionController : ApiController
    {
        private readonly BLDiscussion _blDiscussion = new BLDiscussion();

        /// <summary>
        /// Lists active discussion threads and nested replies optionally filtered by batchId.
        /// </summary>
        /// <param name="batchId">Optional batch ID filter.</param>
        [HttpGet]
        [Route("")]
        [RoleAuthorize]
        public IHttpActionResult GetThreads(int? batchId = null)
        {
            var threads = _blDiscussion.GetThreads(batchId);
            return Ok(Response.Success(threads, $"Loaded {threads.Count} discussion message(s)."));
        }

        /// <summary>
        /// Posts a new doubt question or reply referencing a ParentId.
        /// </summary>
        /// <param name="dto">Discussion payload.</param>
        [HttpPost]
        [Route("")]
        [RoleAuthorize]
        public IHttpActionResult PostMessage([FromBody] dtoDiscussion dto)
        {
            var identity = User.Identity as ClaimsIdentity;
            int.TryParse(identity?.FindFirst(ClaimTypes.NameIdentifier)?.Value, out int authorId);

            var created = _blDiscussion.PostMessage(dto, authorId);
            return Content(HttpStatusCode.Created, Response.Success(created, "Discussion post saved."));
        }

        /// <summary>
        /// Soft-deletes a discussion message. Restricted to Admin role.
        /// </summary>
        /// <param name="id">Discussion ID.</param>
        [HttpDelete]
        [Route("{id:int}")]
        [RoleAuthorize(Roles = "Admin")]
        public IHttpActionResult DeleteMessage(int id)
        {
            _blDiscussion.Delete(id);
            return Ok(Response.Success(new { DiscussionId = id, IsActive = false }, $"Discussion #{id} deleted."));
        }
    }
}
