// Module Name: CLRoleController.cs
// Purpose: Thin ASP.NET Core controller for Admin-only role CRUD management.
// Description: Allows Admins to list, view, create, update, and soft-delete custom roles while
//              protecting core system roles (Admin, JrReconciler, SrReconciler, Trainee).
// Author: Milan Bhadarka

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TrainingTrackerApiCore.BL;
using TrainingTrackerApiCore.Models.DTO;

namespace TrainingTrackerApiCore.Controllers
{
    /// <summary>
    /// Admin-only controller managing application roles.
    /// </summary>
    [ApiController]
    [Route("api/roles")]
    [Authorize(Policy = "AdminOnly")]
    public class CLRoleController : ControllerBase
    {
        private readonly BLRole _blRole;

        /// <summary>
        /// Initializes CLRoleController with DI-injected BLRole service.
        /// </summary>
        /// <param name="blRole">Role business logic.</param>
        public CLRoleController(BLRole blRole)
        {
            _blRole = blRole;
        }

        /// <summary>
        /// Lists all active roles (or includes inactive when includeInactive=true).
        /// </summary>
        /// <remarks>
        /// Called from: Client HTTP GET /api/roles
        /// </remarks>
        /// <param name="includeInactive">Optional flag to include soft-deleted roles.</param>
        /// <returns>HTTP 200 OK with Role list.</returns>
        [HttpGet]
        public IActionResult GetAll([FromQuery] bool includeInactive = false)
        {
            var roles = _blRole.GetAll(includeInactive);
            return Ok(Models.Response.Success(roles, $"Loaded {roles.Count} role(s)."));
        }

        /// <summary>
        /// Retrieves a single role by ID.
        /// </summary>
        /// <remarks>
        /// Called from: Client HTTP GET /api/roles/{id}
        /// </remarks>
        /// <param name="id">Positive role ID.</param>
        /// <returns>HTTP 200 OK with matching Role entity.</returns>
        [HttpGet("{id:int:min(1)}")]
        public IActionResult GetById([FromRoute] int id)
        {
            var role = _blRole.GetById(id);
            return Ok(Models.Response.Success(role, $"Role #{id} retrieved."));
        }

        /// <summary>
        /// Creates a new custom role.
        /// </summary>
        /// <remarks>
        /// Called from: Client HTTP POST /api/roles
        /// </remarks>
        /// <param name="dto">Role creation payload.</param>
        /// <returns>HTTP 201 Created with saved Role entity.</returns>
        [HttpPost]
        public IActionResult Create([FromBody] dtoRole dto)
        {
            var created = _blRole.CreateRole(dto);
            return StatusCode(StatusCodes.Status201Created,
                Models.Response.Success(created, $"Role '{created.RoleName}' created."));
        }

        /// <summary>
        /// Updates an existing custom role (system roles cannot be renamed).
        /// </summary>
        /// <remarks>
        /// Called from: Client HTTP PUT /api/roles/{id}
        /// </remarks>
        /// <param name="id">Target role ID.</param>
        /// <param name="dto">Updated role payload.</param>
        /// <returns>HTTP 200 OK with updated Role entity.</returns>
        [HttpPut("{id:int:min(1)}")]
        public IActionResult Update([FromRoute] int id, [FromBody] dtoRole dto)
        {
            var updated = _blRole.UpdateRole(id, dto);
            return Ok(Models.Response.Success(updated, $"Role #{id} updated."));
        }

        /// <summary>
        /// Soft-deletes a custom role if not assigned to any active members.
        /// </summary>
        /// <remarks>
        /// Called from: Client HTTP DELETE /api/roles/{id}
        /// </remarks>
        /// <param name="id">Target role ID.</param>
        /// <returns>HTTP 200 OK confirming deactivation.</returns>
        [HttpDelete("{id:int:min(1)}")]
        public IActionResult Delete([FromRoute] int id)
        {
            _blRole.Delete(id);
            return Ok(Models.Response.Success(new { RoleId = id, IsActive = false }, $"Role #{id} deactivated."));
        }
    }
}
