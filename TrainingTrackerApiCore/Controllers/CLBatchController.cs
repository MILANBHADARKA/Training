// Module Name: CLBatchController.cs
// Purpose: Thin ASP.NET Core v1.0 controller for training batches and module assignments.
// Description: Uses constructor DI for BLBatch, route constraints ({id:int:min(1)}), and
//              AdminOnly policy authorization returning standardized Response envelopes.
// Author: Milan Bhadarka

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TrainingTrackerApiCore.BL;
using TrainingTrackerApiCore.Models;
using TrainingTrackerApiCore.Models.DTO;

namespace TrainingTrackerApiCore.Controllers
{
    /// <summary>
    /// Version 1.0 controller for managing training batches and batch-module mappings.
    /// </summary>
    [ApiController]
    [Route("api/v1/batches")]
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
        /// Retrieves all active training batches (Version 1.0 contract, cached 60s).
        /// </summary>
        /// <remarks>
        /// Called from: Client HTTP GET /api/v1/batches
        /// </remarks>
        /// <returns>HTTP 200 OK with active Batch list.</returns>
        [HttpGet]
        [AllowAnonymous]
        public IActionResult GetAll()
        {
            var list = _blBatch.GetAllActive();
            return Ok(Models.Response.Success(list, $"Found {list.Count} active batch(es)."));
        }

        /// <summary>
        /// Retrieves server-side paged, filtered, and sorted active batches.
        /// </summary>
        /// <remarks>
        /// Called from: Client HTTP GET /api/v1/batches/paged
        /// </remarks>
        /// <param name="page">1-based page number.</param>
        /// <param name="pageSize">Records per page.</param>
        /// <param name="search">Optional batch name filter.</param>
        /// <param name="sortBy">Sort key (batchId, batchName, startDate, endDate).</param>
        /// <param name="sortDesc">Sort descending flag.</param>
        /// <returns>HTTP 200 OK with paged batch result.</returns>
        [HttpGet("paged")]
        [Authorize]
        public async Task<IActionResult> GetPaged(
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 10,
            [FromQuery] string? search = null,
            [FromQuery] string? sortBy = "batchId",
            [FromQuery] bool sortDesc = false)
        {
            var paged = await _blBatch.GetPagedBatchesAsync(page, pageSize, search, sortBy, sortDesc);
            return Ok(Models.Response.Success(paged, "Paged batches retrieved successfully."));
        }

        /// <summary>
        /// Retrieves a single active batch by ID.
        /// </summary>
        /// <remarks>
        /// Called from: Client HTTP GET /api/v1/batches/{id}
        /// </remarks>
        /// <param name="id">Positive batch ID (route constraint min(1)).</param>
        /// <returns>HTTP 200 OK with matching Batch entity.</returns>
        [HttpGet("{id:int:min(1)}")]
        public IActionResult GetById([FromRoute] int id)
        {
            var batch = _blBatch.GetById(id);
            return Ok(Models.Response.Success(batch, $"Batch #{id} retrieved successfully."));
        }

        /// <summary>
        /// Creates a new training batch (AdminOnly policy).
        /// </summary>
        /// <remarks>
        /// Called from: Client HTTP POST /api/v1/batches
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
        /// Called from: Client HTTP PUT /api/v1/batches/{id}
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
        /// Assigns a syllabus module to a batch and seeds trainee Progress rows (AdminOnly policy).
        /// </summary>
        /// <remarks>
        /// Called from: Client HTTP POST /api/v1/batches/assign-module
        /// </remarks>
        /// <param name="dto">Batch and module ID assignment payload.</param>
        /// <returns>HTTP 201 Created with saved BatchModule mapping.</returns>
        [HttpPost("assign-module")]
        [Authorize(Policy = "AdminOnly")]
        public IActionResult AssignModule([FromBody] dtoAssignBatchModule dto)
        {
            var mapping = _blBatch.AssignModule(dto);
            return StatusCode(StatusCodes.Status201Created,
                Models.Response.Success(mapping, $"Module #{mapping.ModuleId} assigned to Batch #{mapping.BatchId}."));
        }

        /// <summary>
        /// Soft-deletes (deactivates) an active training batch (AdminOnly policy).
        /// </summary>
        /// <remarks>
        /// Called from: Client HTTP DELETE /api/v1/batches/{id}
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
