// Module Name: CLBatchController.cs
// Purpose: Thin ASP.NET Core controller for training batches and batch-module assignments.
// Description: Admin-only batch CRUD, ReconcilerOrAdmin batch reads & module assignment/unassignment,
//              and authenticated my-batch lookup for Trainees.
// Author: Milan Bhadarka

using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TrainingTrackerApiCore.BL;
using TrainingTrackerApiCore.Models.DTO;

namespace TrainingTrackerApiCore.Controllers
{
    /// <summary>
    /// Controller for managing training batches and batch-module mappings.
    /// </summary>
    [ApiController]
    [Route("api/batches")]
    public class CLBatchController : ControllerBase
    {
        private readonly BLBatch _blBatch;

        /// <summary>
        /// Initializes CLBatchController with DI-injected BLBatch service.
        /// </summary>
        /// <param name="blBatch">Training batch business logic.</param>
        public CLBatchController(BLBatch blBatch)
        {
            _blBatch = blBatch;
        }

        /// <summary>
        /// Retrieves all active training batches (ReconcilerOrAdmin, cached 60s).
        /// </summary>
        /// <remarks>
        /// Called from: Client HTTP GET /api/batches
        /// </remarks>
        /// <returns>HTTP 200 OK with active Batch list.</returns>
        [HttpGet]
        [Authorize(Policy = "ReconcilerOrAdmin")]
        public IActionResult GetAll()
        {
            var list = _blBatch.GetAllActive();
            return Ok(Models.Response.Success(list, $"Found {list.Count} active batch(es)."));
        }

        /// <summary>
        /// Retrieves the authenticated caller's own assigned batch (Trainee friendly).
        /// </summary>
        /// <remarks>
        /// Called from: Client HTTP GET /api/batches/my-batch
        /// </remarks>
        /// <returns>HTTP 200 OK with assigned Batch entity or null.</returns>
        [HttpGet("my-batch")]
        [Authorize]
        public IActionResult GetMyBatch()
        {
            int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out int memberId);
            var batch = _blBatch.GetMyBatch(memberId);
            return Ok(Models.Response.Success(batch, batch == null ? "No batch is assigned to your account." : "Assigned batch loaded."));
        }

        /// <summary>
        /// Retrieves a single active batch by ID (ReconcilerOrAdmin).
        /// </summary>
        /// <remarks>
        /// Called from: Client HTTP GET /api/batches/{id}
        /// </remarks>
        /// <param name="id">Positive batch ID.</param>
        /// <returns>HTTP 200 OK with matching Batch entity.</returns>
        [HttpGet("{id:int:min(1)}")]
        [Authorize(Policy = "ReconcilerOrAdmin")]
        public IActionResult GetById([FromRoute] int id)
        {
            var batch = _blBatch.GetById(id);
            return Ok(Models.Response.Success(batch, $"Batch #{id} retrieved successfully."));
        }

        /// <summary>
        /// Lists active modules assigned to a batch (Trainees restricted strictly to their own batch).
        /// </summary>
        /// <remarks>
        /// Called from: Client HTTP GET /api/batches/{id}/modules
        /// </remarks>
        /// <param name="id">Batch ID.</param>
        /// <returns>HTTP 200 OK with dtoBatchModuleView list.</returns>
        [HttpGet("{id:int:min(1)}/modules")]
        [Authorize]
        public async Task<IActionResult> GetBatchModules([FromRoute] int id)
        {
            string role = User.FindFirstValue(ClaimTypes.Role) ?? "Trainee";
            if (string.Equals(role, "Trainee", StringComparison.OrdinalIgnoreCase))
            {
                int.TryParse(User.FindFirstValue("batchId"), out int ownBatchId);
                if (ownBatchId != id)
                {
                    throw new UnauthorizedAccessException("Trainees can only view modules assigned to their own batch.");
                }
            }

            var modules = await _blBatch.GetBatchModulesAsync(id);
            return Ok(Models.Response.Success(modules, $"Loaded {modules.Count} assigned module(s) for Batch #{id}."));
        }

        /// <summary>
        /// Creates a new training batch (AdminOnly policy).
        /// </summary>
        /// <remarks>
        /// Called from: Client HTTP POST /api/batches
        /// </remarks>
        /// <param name="dto">Batch creation payload.</param>
        /// <returns>HTTP 201 Created with newly created Batch entity.</returns>
        [HttpPost]
        [Authorize(Policy = "AdminOnly")]
        public IActionResult CreateBatch([FromBody] dtoBatch dto)
        {
            dto.BatchId = 0;
            var created = _blBatch.SaveBatch(dto);
            return StatusCode(StatusCodes.Status201Created, Models.Response.Success(created, $"Batch '{created.BatchName}' created."));
        }

        /// <summary>
        /// Updates an existing active training batch (AdminOnly policy).
        /// </summary>
        /// <remarks>
        /// Called from: Client HTTP PUT /api/batches/{id}
        /// </remarks>
        /// <param name="id">Target batch ID.</param>
        /// <param name="dto">Updated batch payload.</param>
        /// <returns>HTTP 200 OK with updated Batch entity.</returns>
        [HttpPut("{id:int:min(1)}")]
        [Authorize(Policy = "AdminOnly")]
        public IActionResult UpdateBatch([FromRoute] int id, [FromBody] dtoBatch dto)
        {
            dto.BatchId = id;
            var updated = _blBatch.SaveBatch(dto);
            return Ok(Models.Response.Success(updated, $"Batch #{id} updated successfully."));
        }

        /// <summary>
        /// Assigns a syllabus module to a batch and seeds trainee Progress rows (ReconcilerOrAdmin).
        /// </summary>
        /// <remarks>
        /// Called from: Client HTTP POST /api/batches/assign-module
        /// </remarks>
        /// <param name="dto">Batch and module ID assignment payload.</param>
        /// <returns>HTTP 201 Created with saved BatchModule mapping.</returns>
        [HttpPost("assign-module")]
        [Authorize(Policy = "ReconcilerOrAdmin")]
        public IActionResult AssignModule([FromBody] dtoAssignBatchModule dto)
        {
            var mapping = _blBatch.AssignModule(dto);
            return StatusCode(StatusCodes.Status201Created,
                Models.Response.Success(mapping, $"Module #{mapping.ModuleId} assigned to Batch #{mapping.BatchId}."));
        }

        /// <summary>
        /// Unassigns a module from a batch if no approved trainee history exists (ReconcilerOrAdmin).
        /// </summary>
        /// <remarks>
        /// Called from: Client HTTP DELETE /api/batches/{id}/modules/{moduleId}
        /// </remarks>
        /// <param name="id">Batch ID.</param>
        /// <param name="moduleId">Module ID.</param>
        /// <returns>HTTP 200 OK confirming unassignment.</returns>
        [HttpDelete("{id:int:min(1)}/modules/{moduleId:int:min(1)}")]
        [Authorize(Policy = "ReconcilerOrAdmin")]
        public IActionResult UnassignModule([FromRoute] int id, [FromRoute] int moduleId)
        {
            _blBatch.UnassignModule(id, moduleId);
            return Ok(Models.Response.Success(new { BatchId = id, ModuleId = moduleId, Unassigned = true },
                $"Module #{moduleId} unassigned from Batch #{id}."));
        }

        /// <summary>
        /// Soft-deletes (deactivates) an active training batch (AdminOnly policy).
        /// </summary>
        /// <remarks>
        /// Called from: Client HTTP DELETE /api/batches/{id}
        /// </remarks>
        /// <param name="id">Target batch ID.</param>
        /// <returns>HTTP 200 OK confirming deactivation.</returns>
        [HttpDelete("{id:int:min(1)}")]
        [Authorize(Policy = "AdminOnly")]
        public IActionResult DeleteBatch([FromRoute] int id)
        {
            _blBatch.Delete(id);
            return Ok(Models.Response.Success(new { BatchId = id, IsActive = false }, $"Batch #{id} deactivated."));
        }
    }
}
