// Module Name: CLBatchController.cs
// Purpose: Request/Response Version 1.0 controller for training batches and curriculum assignment.
// Description: Exposes cached GET, DevExtreme server-side paged GET, Admin-protected CRUD,
//              and batch-module assignment endpoints returning standardized Response envelopes.
// Author: Milan Bhadarka

using System.Net;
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
        /// Lists all active batches with HTTP Cache-Control + MD5 ETag + MemoryCache.
        /// </summary>
        /// <remarks>
        /// Called from: Batch Selector Dropdown, Swagger, Postman
        /// Process Logic:
        /// 1. Calls BLBatch.GetAllActive() backed by MemoryCache.
        /// 2. Emits Cache-Control and ETag headers via HttpCache attribute.
        /// </remarks>
        /// <returns>Standardized Response containing active batches.</returns>
        [System.Web.Http.HttpGet]
        [System.Web.Http.Route("")]
        [RoleAuthorize]
        [HttpCache(DurationSeconds = 60, IsPublic = true)]
        public IHttpActionResult GetAll()
        {
            var batches = _blBatch.GetAllActive();
            return Ok(Response.Success(batches, $"Found {batches.Count} active batch(es)."));
        }

        /// <summary>
        /// Retrieves a server-side filtered, sorted, and paginated batch slice for DevExtreme DataGrid.
        /// </summary>
        /// <remarks>
        /// Called from: DevExtreme DataGrid CustomStore
        /// Process Logic:
        /// 1. Accepts page, pageSize, search, sortBy, and sortDesc query parameters.
        /// 2. Delegates parameterized MySQL LIMIT/OFFSET query to BLBatch.GetPagedBatches().
        /// </remarks>
        /// <param name="page">1-based page number.</param>
        /// <param name="pageSize">Records per page.</param>
        /// <param name="search">Optional search filter on batch_name.</param>
        /// <param name="sortBy">Sort column key (batchId, batchName, startDate, endDate).</param>
        /// <param name="sortDesc">Sort descending flag.</param>
        /// <returns>Standardized Response containing dtoPagedResult of Batch.</returns>
        [System.Web.Http.HttpGet]
        [System.Web.Http.Route("paged")]
        [RoleAuthorize]
        public IHttpActionResult GetPaged(
            int page = 1,
            int pageSize = 10,
            string? search = null,
            string? sortBy = "batchId",
            bool sortDesc = false)
        {
            var result = _blBatch.GetPagedBatches(page, pageSize, search, sortBy, sortDesc);
            return Ok(Response.Success(result, "Paged batches retrieved successfully."));
        }

        /// <summary>
        /// Retrieves a single active batch by primary key ID.
        /// </summary>
        /// <param name="id">Batch primary key ID.</param>
        /// <returns>Response containing Batch entity.</returns>
        [System.Web.Http.HttpGet]
        [System.Web.Http.Route("{id:int}")]
        public IHttpActionResult GetById(int id)
        {
            var batch = _blBatch.GetById(id);
            return Ok(Response.Success(batch, $"Batch #{id} retrieved successfully."));
        }

        /// <summary>
        /// Creates a new training batch. Restricted to Admin role.
        /// </summary>
        /// <param name="dto">Batch creation payload.</param>
        /// <returns>HTTP 201 Response containing created Batch.</returns>
        [System.Web.Http.HttpPost]
        [System.Web.Http.Route("")]
        [RoleAuthorize(Roles = "Admin")]
        public IHttpActionResult CreateBatch([FromBody] dtoBatch dto)
        {
            if (dto != null)
            {
                dto.BatchId = 0;
            }
            var created = _blBatch.SaveBatch(dto!);
            return Content(HttpStatusCode.Created, Response.Success(created, $"Batch '{created.BatchName}' created."));
        }

        /// <summary>
        /// Updates an existing training batch. Restricted to Admin role.
        /// </summary>
        /// <param name="id">Batch ID to update.</param>
        /// <param name="dto">Updated batch properties.</param>
        /// <returns>Response containing updated Batch.</returns>
        [System.Web.Http.HttpPut]
        [System.Web.Http.Route("{id:int}")]
        [RoleAuthorize(Roles = "Admin")]
        public IHttpActionResult UpdateBatch(int id, [FromBody] dtoBatch dto)
        {
            if (dto != null)
            {
                dto.BatchId = id;
            }
            var updated = _blBatch.SaveBatch(dto!);
            return Ok(Response.Success(updated, $"Batch #{id} updated successfully."));
        }

        /// <summary>
        /// Assigns a syllabus module to a batch and transactionally seeds trainee progress rows.
        /// Restricted to Admin role.
        /// </summary>
        /// <param name="dto">Batch-module assignment payload.</param>
        /// <returns>HTTP 201 Response confirming assignment.</returns>
        [System.Web.Http.HttpPost]
        [System.Web.Http.Route("assign-module")]
        [RoleAuthorize(Roles = "Admin")]
        public IHttpActionResult AssignModule([FromBody] dtoAssignBatchModule dto)
        {
            var mapping = _blBatch.AssignModule(dto);
            return Content(HttpStatusCode.Created, Response.Success(mapping, $"Module #{mapping.ModuleId} assigned to Batch #{mapping.BatchId}."));
        }

        /// <summary>
        /// Soft-deletes (deactivates) a batch. Restricted to Admin role.
        /// </summary>
        /// <param name="id">Target batch ID.</param>
        /// <returns>Response confirming soft-delete.</returns>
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
