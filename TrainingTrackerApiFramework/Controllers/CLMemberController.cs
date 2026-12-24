// Module Name: CLMemberController.cs
// Purpose: Request/Response Web API controller for Admin-only member CRUD management.
// Description: Centralizes user creation, listing, detail lookup, update, and soft-deletion under
//              Admin RBAC, returning password-free dtoMemberProfile objects.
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
    /// Admin-only controller managing members and batch/role assignments.
    /// </summary>
    [RoutePrefix("api/v1/members")]
    [RoleAuthorize(Roles = "Admin")]
    public class CLMemberController : ApiController
    {
        private readonly BLAuth _blAuth = new BLAuth();

        /// <summary>
        /// Lists members with optional role, batch, and inactive filters.
        /// </summary>
        [HttpGet]
        [Route("")]
        public IHttpActionResult GetAll(bool includeInactive = false, int? roleId = null, int? batchId = null)
        {
            var members = _blAuth.GetMembers(includeInactive, roleId, batchId);
            return Ok(Response.Success(members, $"Loaded {members.Count} member(s)."));
        }

        /// <summary>
        /// Retrieves a single member profile by ID (including inactive accounts for Admin review).
        /// </summary>
        [HttpGet]
        [Route("{id:int}")]
        public IHttpActionResult GetById(int id)
        {
            var member = _blAuth.GetProfile(id, includeInactive: true);
            return Ok(Response.Success(member, $"Member #{id} retrieved."));
        }

        /// <summary>
        /// Creates a new member account and seeds Progress rows atomically when assigned Trainee role.
        /// </summary>
        [HttpPost]
        [Route("")]
        public IHttpActionResult Create([FromBody] dtoCreateMember dto)
        {
            var created = _blAuth.CreateMember(dto);
            return Content(HttpStatusCode.Created, Response.Success(created, $"Member '{created.MemberName}' created."));
        }

        /// <summary>
        /// Updates an existing member's details, role, batch, and active status.
        /// </summary>
        [HttpPut]
        [Route("{id:int}")]
        public IHttpActionResult Update(int id, [FromBody] dtoUpdateMember dto)
        {
            var identity = User.Identity as ClaimsIdentity;
            int.TryParse(identity?.FindFirst(ClaimTypes.NameIdentifier)?.Value, out int adminId);
            var updated = _blAuth.UpdateMember(id, dto, adminId);
            return Ok(Response.Success(updated, $"Member #{id} updated."));
        }

        /// <summary>
        /// Soft-deletes an active member account (Admin cannot delete self).
        /// </summary>
        [HttpDelete]
        [Route("{id:int}")]
        public IHttpActionResult Delete(int id)
        {
            var identity = User.Identity as ClaimsIdentity;
            int.TryParse(identity?.FindFirst(ClaimTypes.NameIdentifier)?.Value, out int adminId);
            _blAuth.Delete(id, adminId);
            return Ok(Response.Success(new { MemberId = id, IsActive = false }, $"Member #{id} deactivated."));
        }
    }
}
