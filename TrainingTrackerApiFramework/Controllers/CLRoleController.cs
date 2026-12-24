// Module Name: CLRoleController.cs
// Purpose: Request/Response Web API controller for Admin-only role CRUD management.
// Description: Allows Admins to list, view, create, update, and soft-delete custom roles while
//              protecting core system roles (Admin, JrReconciler, SrReconciler, Trainee).
// Author: Milan Bhadarka

using System.Net;
using System.Web.Http;
using TrainingTrackerApiFramework.BL;
using TrainingTrackerApiFramework.Filters;
using TrainingTrackerApiFramework.Models;
using TrainingTrackerApiFramework.Models.DTO;

namespace TrainingTrackerApiFramework.Controllers
{
    /// <summary>
    /// Admin-only controller managing application roles.
    /// </summary>
    [RoutePrefix("api/v1/roles")]
    [RoleAuthorize(Roles = "Admin")]
    public class CLRoleController : ApiController
    {
        private readonly BLRole _blRole = new BLRole();

        /// <summary>
        /// Lists all active roles (or includes inactive when includeInactive=true).
        /// </summary>
        [HttpGet]
        [Route("")]
        public IHttpActionResult GetAll(bool includeInactive = false)
        {
            var roles = _blRole.GetAll(includeInactive);
            return Ok(Response.Success(roles, $"Loaded {roles.Count} role(s)."));
        }

        /// <summary>
        /// Retrieves a single role by ID.
        /// </summary>
        [HttpGet]
        [Route("{id:int}")]
        public IHttpActionResult GetById(int id)
        {
            var role = _blRole.GetById(id);
            return Ok(Response.Success(role, $"Role #{id} retrieved."));
        }

        /// <summary>
        /// Creates a new custom role.
        /// </summary>
        [HttpPost]
        [Route("")]
        public IHttpActionResult Create([FromBody] dtoRole dto)
        {
            var created = _blRole.CreateRole(dto);
            return Content(HttpStatusCode.Created, Response.Success(created, $"Role '{created.RoleName}' created."));
        }

        /// <summary>
        /// Updates an existing custom role (system roles cannot be renamed).
        /// </summary>
        [HttpPut]
        [Route("{id:int}")]
        public IHttpActionResult Update(int id, [FromBody] dtoRole dto)
        {
            var updated = _blRole.UpdateRole(id, dto);
            return Ok(Response.Success(updated, $"Role #{id} updated."));
        }

        /// <summary>
        /// Soft-deletes a custom role if not assigned to active members.
        /// </summary>
        [HttpDelete]
        [Route("{id:int}")]
        public IHttpActionResult Delete(int id)
        {
            _blRole.Delete(id);
            return Ok(Response.Success(new { RoleId = id, IsActive = false }, $"Role #{id} deactivated."));
        }
    }
}
