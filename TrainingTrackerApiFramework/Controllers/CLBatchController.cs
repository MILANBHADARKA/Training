// Module Name: CLBatchController.cs
// Purpose: Request/Response Version 1.0 controller for training batches and curriculum assignment.
// Description: Exposes Admin-only batch CRUD, JrReconciler/SrReconciler/Admin batch reads and
//              module assign/unassign, and authenticated my-batch lookup (paged API removed).
// Author: Milan Bhadarka

using System;
using System.Net;
using System.Security.Claims;
using System.Web.Http;
using Microsoft.Web.Http;
using TrainingTrackerApiFramework.BL;
using TrainingTrackerApiFramework.Filters;
using TrainingTrackerApiFramework.Models;
using TrainingTrackerApiFramework.Models.DTO;

namespace TrainingTrackerApiFramework.Controllers
{
    /// <summary>
    /// Version 1.0 controller managing training batches and batch-module assignments.
    /// </summary>
    [ApiVersion("1.0")]
    [System.Web.Http.RoutePrefix("api/v{version:apiVersion}/batches")]
    public class CLBatchController : ApiController
    {
        private readonly BLBatch _blBatch = new BLBatch();

        /// <summary>
        /// Lists all active batches (JrReconciler/SrReconciler/Admin, HTTP Cache-Control + MemoryCache).
        /// </summary>
        [System.Web.Http.HttpGet]
        [System.Web.Http.Route("")]
        [RoleAuthorize(Roles = "JrReconciler,SrReconciler,Admin")]
        [HttpCache(DurationSeconds = 60, IsPublic = true)]
        public IHttpActionResult GetAll()
        {
            var batches = _blBatch.GetAllActive();
            return Ok(Response.Success(batches, $"Found {batches.Count} active batch(es)."));
        }

        /// <summary>
        /// Retrieves the authenticated caller's own assigned batch (Trainee friendly).
        /// </summary>
        [System.Web.Http.HttpGet]
        [System.Web.Http.Route("my-batch")]
        [RoleAuthorize]
        public IHttpActionResult GetMyBatch()
        {
            var identity = User.Identity as ClaimsIdentity;
            int.TryParse(identity?.FindFirst(ClaimTypes.NameIdentifier)?.Value, out int memberId);
            var batch = _blBatch.GetMyBatch(memberId);
            return Ok(Response.Success(batch, batch == null ? "No batch is assigned to your account." : "Assigned batch loaded."));
        }

        /// <summary>
        /// Retrieves a single active batch by primary key ID (JrReconciler/SrReconciler/Admin).
        /// </summary>
        [System.Web.Http.HttpGet]
        [System.Web.Http.Route("{id:int}")]
        [RoleAuthorize(Roles = "JrReconciler,SrReconciler,Admin")]
        public IHttpActionResult GetById(int id)
        {
            var batch = _blBatch.GetById(id);
            return Ok(Response.Success(batch, $"Batch #{id} retrieved successfully."));
        }

        /// <summary>
        /// Lists active modules assigned to a batch (Trainees restricted strictly to their own batch).
        /// </summary>
        [System.Web.Http.HttpGet]
        [System.Web.Http.Route("{id:int}/modules")]
        [RoleAuthorize]
        public IHttpActionResult GetBatchModules(int id)
        {
            var identity = User.Identity as ClaimsIdentity;
            string role = identity?.FindFirst(ClaimTypes.Role)?.Value ?? "Trainee";
            if (string.Equals(role, "Trainee", StringComparison.OrdinalIgnoreCase))
            {
                int.TryParse(identity?.FindFirst("batchId")?.Value, out int ownBatchId);
                if (ownBatchId != id)
                {
                    throw new UnauthorizedAccessException("Trainees can only view modules assigned to their own batch.");
                }
            }

            var modules = _blBatch.GetBatchModules(id);
            return Ok(Response.Success(modules, $"Loaded {modules.Count} assigned module(s) for Batch #{id}."));
        }

        /// <summary>
        /// Creates a new training batch. Restricted to Admin role.
        /// </summary>
        [System.Web.Http.HttpPost]
        [System.Web.Http.Route("")]
        [RoleAuthorize(Roles = "Admin")]
        public IHttpActionResult CreateBatch([FromBody] dtoBatch dto)
        {
            if (dto != null) dto.BatchId = 0;
            var created = _blBatch.SaveBatch(dto!);
            return Content(HttpStatusCode.Created, Response.Success(created, $"Batch '{created.BatchName}' created."));
        }

        /// <summary>
        /// Updates an existing training batch. Restricted to Admin role.
        /// </summary>
        [System.Web.Http.HttpPut]
        [System.Web.Http.Route("{id:int}")]
        [RoleAuthorize(Roles = "Admin")]
        public IHttpActionResult UpdateBatch(int id, [FromBody] dtoBatch dto)
        {
            if (dto != null) dto.BatchId = id;
            var updated = _blBatch.SaveBatch(dto!);
            return Ok(Response.Success(updated, $"Batch #{id} updated successfully."));
        }

        /// <summary>
        /// Assigns a syllabus module to a batch and seeds trainee progress rows (JrReconciler/SrReconciler/Admin).
        /// </summary>
        [System.Web.Http.HttpPost]
        [System.Web.Http.Route("assign-module")]
        [RoleAuthorize(Roles = "JrReconciler,SrReconciler,Admin")]
        public IHttpActionResult AssignModule([FromBody] dtoAssignBatchModule dto)
        {
            var mapping = _blBatch.AssignModule(dto);
            return Content(HttpStatusCode.Created, Response.Success(mapping, $"Module #{mapping.ModuleId} assigned to Batch #{mapping.BatchId}."));
        }

        /// <summary>
        /// Unassigns a module from a batch if no approved history exists (JrReconciler/SrReconciler/Admin).
        /// </summary>
        [System.Web.Http.HttpDelete]
        [System.Web.Http.Route("{id:int}/modules/{moduleId:int}")]
        [RoleAuthorize(Roles = "JrReconciler,SrReconciler,Admin")]
        public IHttpActionResult UnassignModule(int id, int moduleId)
        {
            _blBatch.UnassignModule(id, moduleId);
            return Ok(Response.Success(new { BatchId = id, ModuleId = moduleId, Unassigned = true },
                $"Module #{moduleId} unassigned from Batch #{id}."));
        }

        /// <summary>
        /// Soft-deletes (deactivates) a batch. Restricted to Admin role.
        /// </summary>
        [System.Web.Http.HttpDelete]
        [System.Web.Http.Route("{id:int}")]
        [RoleAuthorize(Roles = "Admin")]
        public IHttpActionResult DeleteBatch(int id)
        {
            _blBatch.Delete(id);
            return Ok(Response.Success(new { BatchId = id, IsActive = false }, $"Batch #{id} deactivated."));
        }
    }
}
