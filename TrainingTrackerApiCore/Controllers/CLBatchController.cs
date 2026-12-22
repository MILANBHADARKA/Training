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

        public CLBatchController(BLBatch blBatch)
        {
            _blBatch = blBatch;
        }

        [HttpGet]
        [AllowAnonymous]
        public IActionResult GetAll()
        {
            var list = _blBatch.GetAllActive();
            return Ok(Models.Response.Success(list, $"Found {list.Count} active batch(es)."));
        }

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

        [HttpGet("{id:int:min(1)}")]
        public IActionResult GetById([FromRoute] int id)
        {
            var batch = _blBatch.GetById(id);
            return Ok(Models.Response.Success(batch, $"Batch #{id} retrieved successfully."));
        }

        [HttpPost]
        [Authorize(Policy = "AdminOnly")]
        public IActionResult CreateBatch([FromBody] dtoBatch dto)
        {
            dto.BatchId = 0;
            var created = _blBatch.SaveBatch(dto);
            return StatusCode(StatusCodes.Status201Created, Models.Response.Success(created, $"Batch '{created.BatchName}' created."));
        }

        [HttpPut("{id:int:min(1)}")]
        [Authorize(Policy = "AdminOnly")]
        public IActionResult UpdateBatch([FromRoute] int id, [FromBody] dtoBatch dto)
        {
            dto.BatchId = id;
            var updated = _blBatch.SaveBatch(dto);
            return Ok(Models.Response.Success(updated, $"Batch #{id} updated successfully."));
        }

        [HttpPost("assign-module")]
        [Authorize(Policy = "AdminOnly")]
        public IActionResult AssignModule([FromBody] dtoAssignBatchModule dto)
        {
            var mapping = _blBatch.AssignModule(dto);
            return StatusCode(StatusCodes.Status201Created,
                Models.Response.Success(mapping, $"Module #{mapping.ModuleId} assigned to Batch #{mapping.BatchId}."));
        }

        [HttpDelete("{id:int:min(1)}")]
        [Authorize(Policy = "AdminOnly")]
        public IActionResult DeleteBatch([FromRoute] int id)
        {
            _blBatch.Delete(id);
            return Ok(Models.Response.Success(new { BatchId = id, IsActive = false }, $"Batch #{id} deactivated."));
        }
    }
}
