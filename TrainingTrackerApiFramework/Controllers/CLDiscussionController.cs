// Module Name: CLDiscussionController.cs
// Purpose: Request/Response controller for threaded batch/topic doubt discussions.
// Description: Scopes Trainees strictly to their own batch, restricts edits to the original author,
//              and allows author, Admin, or SrReconciler soft-deletion.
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
    /// Manages batch doubt discussions, edits, and soft-deletes.
    /// </summary>
    [RoutePrefix("api/v1/discussions")]
    [RoleAuthorize]
    public class CLDiscussionController : ApiController
    {
        private readonly BLDiscussion _blDiscussion = new BLDiscussion();

        /// <summary>
        /// Lists discussion threads and replies (Trainees automatically scoped to own batch).
        /// </summary>
        [HttpGet]
        [Route("")]
        public IHttpActionResult GetThreads(int? batchId = null, int? topicId = null)
        {
            var (callerId, callerRole) = GetCallerIdentity();
            var threads = _blDiscussion.GetThreads(callerId, callerRole, batchId, topicId);
            return Ok(Response.Success(threads, $"Loaded {threads.Count} discussion message(s)."));
        }

        /// <summary>
        /// Posts a new doubt question or reply (Trainees forced to own batch).
        /// </summary>
        [HttpPost]
        [Route("")]
        public IHttpActionResult PostMessage([FromBody] dtoDiscussion dto)
        {
            var (authorId, authorRole) = GetCallerIdentity();
            var created = _blDiscussion.PostMessage(dto, authorId, authorRole);
            return Content(HttpStatusCode.Created, Response.Success(created, "Discussion post saved."));
        }

        /// <summary>
        /// Edits an existing discussion message (original author only).
        /// </summary>
        [HttpPut]
        [Route("{id:int}")]
        public IHttpActionResult UpdateMessage(int id, [FromBody] dtoUpdateDiscussion dto)
        {
            var (callerId, _) = GetCallerIdentity();
            var updated = _blDiscussion.UpdateMessage(id, dto, callerId);
            return Ok(Response.Success(updated, $"Discussion #{id} updated."));
        }

        /// <summary>
        /// Soft-deletes a discussion message (author, Admin, or SrReconciler only).
        /// </summary>
        [HttpDelete]
        [Route("{id:int}")]
        public IHttpActionResult DeleteMessage(int id)
        {
            var (callerId, callerRole) = GetCallerIdentity();
            _blDiscussion.Delete(id, callerId, callerRole);
            return Ok(Response.Success(new { DiscussionId = id, IsActive = false }, $"Discussion #{id} deleted."));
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
