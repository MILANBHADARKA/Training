// Module Name: CLMemberController.cs
// Purpose: Thin ASP.NET Core controller for Admin-only member CRUD management.
// Description: Centralizes user creation, listing, detail lookup, update, and soft-deletion under
//              AdminOnly policy, returning password-free dtoMemberProfile objects.
// Author: Milan Bhadarka

using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TrainingTrackerApiCore.BL;
using TrainingTrackerApiCore.Models.DTO;

namespace TrainingTrackerApiCore.Controllers
{
    /// <summary>
    /// Admin-only controller managing members and batch/role assignments.
    /// </summary>
    [ApiController]
    [Route("api/members")]
    [Authorize(Policy = "AdminOnly")]
    public class CLMemberController : ControllerBase
    {
        private readonly BLAuth _blAuth;

        /// <summary>
        /// Initializes CLMemberController with DI-injected BLAuth service.
        /// </summary>
        /// <param name="blAuth">Member and auth business logic.</param>
        public CLMemberController(BLAuth blAuth)
        {
            _blAuth = blAuth;
        }

        /// <summary>
        /// Lists members with optional role, batch, and inactive filters.
        /// </summary>
        /// <remarks>
        /// Called from: Client HTTP GET /api/members
        /// </remarks>
        /// <param name="includeInactive">Include soft-deleted accounts.</param>
        /// <param name="roleId">Optional role filter.</param>
        /// <param name="batchId">Optional batch filter.</param>
        /// <returns>HTTP 200 OK with dtoMemberProfile list.</returns>
        [HttpGet]
        public IActionResult GetAll(
            [FromQuery] bool includeInactive = false,
            [FromQuery] int? roleId = null,
            [FromQuery] int? batchId = null)
        {
            var members = _blAuth.GetMembers(includeInactive, roleId, batchId);
            return Ok(Models.Response.Success(members, $"Loaded {members.Count} member(s)."));
        }

        /// <summary>
        /// Retrieves a single member profile by ID (including inactive accounts for Admin review).
        /// </summary>
        /// <remarks>
        /// Called from: Client HTTP GET /api/members/{id}
        /// </remarks>
        /// <param name="id">Target member ID.</param>
        /// <returns>HTTP 200 OK with dtoMemberProfile.</returns>
        [HttpGet("{id:int:min(1)}")]
        public IActionResult GetById([FromRoute] int id)
        {
            var member = _blAuth.GetProfile(id, includeInactive: true);
            return Ok(Models.Response.Success(member, $"Member #{id} retrieved."));
        }

        /// <summary>
        /// Creates a new member account and atomically seeds Progress rows if assigned Trainee role.
        /// </summary>
        /// <remarks>
        /// Called from: Client HTTP POST /api/members
        /// </remarks>
        /// <param name="dto">New member creation payload.</param>
        /// <returns>HTTP 201 Created with dtoMemberProfile.</returns>
        [HttpPost]
        public IActionResult Create([FromBody] dtoCreateMember dto)
        {
            var created = _blAuth.CreateMember(dto);
            return StatusCode(StatusCodes.Status201Created,
                Models.Response.Success(created, $"Member '{created.MemberName}' created."));
        }

        /// <summary>
        /// Updates an existing member's details, role, batch, and active status.
        /// </summary>
        /// <remarks>
        /// Called from: Client HTTP PUT /api/members/{id}
        /// </remarks>
        /// <param name="id">Target member ID.</param>
        /// <param name="dto">Member update payload.</param>
        /// <returns>HTTP 200 OK with updated dtoMemberProfile.</returns>
        [HttpPut("{id:int:min(1)}")]
        public IActionResult Update([FromRoute] int id, [FromBody] dtoUpdateMember dto)
        {
            int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out int adminId);
            var updated = _blAuth.UpdateMember(id, dto, adminId);
            return Ok(Models.Response.Success(updated, $"Member #{id} updated."));
        }

        /// <summary>
        /// Soft-deletes an active member account (Admin cannot delete self).
        /// </summary>
        /// <remarks>
        /// Called from: Client HTTP DELETE /api/members/{id}
        /// </remarks>
        /// <param name="id">Target member ID.</param>
        /// <returns>HTTP 200 OK confirming deactivation.</returns>
        [HttpDelete("{id:int:min(1)}")]
        public IActionResult Delete([FromRoute] int id)
        {
            int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out int adminId);
            _blAuth.Delete(id, adminId);
            return Ok(Models.Response.Success(new { MemberId = id, IsActive = false }, $"Member #{id} deactivated."));
        }
    }
}
