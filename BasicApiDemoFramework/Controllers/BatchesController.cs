// Module Name: BatchesController.cs
// Purpose: RESTful Web API Controller for Version 1.0 training batch management.
// Description: Exposes CRUD endpoints for batches, incorporating role-based authorization (Admin),
//              HTTP Caching (Cache-Control & ETags), and server-side memory caching with write-through invalidation.
// Author: Milan Bhadarka

using System;
using System.Collections.Generic;
using System.Net;
using System.Web.Http;
using BasicApiDemoFramework.Data;
using BasicApiDemoFramework.Filters;
using BasicApiDemoFramework.Models;
using BasicApiDemoFramework.Services;
using Microsoft.Web.Http;
using ServiceStack.OrmLite;

namespace BasicApiDemoFramework.Controllers
{
    /// <summary>
    /// Version 1.0 Controller for managing training batches.
    /// </summary>
    [ApiVersion("1.0")]
    [System.Web.Http.RoutePrefix("api/v{version:apiVersion}/batches")]
    public class BatchesController : ApiController
    {
        private const string AllBatchesCacheKey = "api_all_batches_v1";

        /// <summary>
        /// Retrieves all active training batches with HTTP caching and server memory cache.
        /// </summary>
        /// <remarks>
        /// Called from: Training Management UI, Batches Dropdown
        /// Process Logic:
        /// 1. Checks server-side CacheService for existing batch list.
        /// 2. If missed, queries 'batches' table from MySQL database.
        /// 3. Applies HttpCacheFilter to emit Cache-Control: max-age=60 and ETag headers.
        /// 4. Returns standardized ApiResponse.
        /// </remarks>
        /// <returns>ApiResponse containing list of active batches.</returns>
        [System.Web.Http.HttpGet]
        [System.Web.Http.Route("")]
        [HttpCache(DurationSeconds = 60, IsPublic = true)]
        public IHttpActionResult GetAllBatches()
        {
            var responsePayload = CacheService.GetOrSet(AllBatchesCacheKey, () =>
            {
                using (var db = DatabaseConfig.OpenDbConnection())
                {
                    var batches = db.Select<Batch>(b => b.IsActive);
                    return ApiResponse<List<Batch>>.Ok(batches, "Batches retrieved successfully.");
                }
            }, durationSeconds: 60);

            return Ok(responsePayload);
        }

        /// <summary>
        /// Retrieves a single batch by its primary key identifier.
        /// </summary>
        /// <remarks>
        /// Called from: Batch Details view
        /// Process Logic:
        /// 1. Queries database for batch with matching batchId.
        /// 2. If not found, throws KeyNotFoundException (caught by GlobalExceptionFilter).
        /// 3. Returns matching Batch entity.
        /// </remarks>
        /// <param name="id">Batch primary key ID.</param>
        /// <returns>ApiResponse containing requested Batch record.</returns>
        [System.Web.Http.HttpGet]
        [System.Web.Http.Route("{id:int}")]
        public IHttpActionResult GetBatchById(int id)
        {
            using (var db = DatabaseConfig.OpenDbConnection())
            {
                var batch = db.SingleById<Batch>(id);
                if (batch == null)
                {
                    throw new KeyNotFoundException($"No batch found with ID: {id}");
                }

                return Ok(ApiResponse<Batch>.Ok(batch, $"Batch {id} retrieved successfully."));
            }
        }

        /// <summary>
        /// Creates a new training batch. Accessible only to Admins.
        /// </summary>
        /// <remarks>
        /// Called from: Admin Portal Create Batch Dialog
        /// Process Logic:
        /// 1. Validates model state.
        /// 2. Inserts new record into 'batches' table.
        /// 3. Invalidates server-side batch cache so subsequent reads see the new record.
        /// 4. Returns 201 Created with new batch entity.
        /// </remarks>
        /// <param name="dto">Batch creation payload.</param>
        /// <returns>ApiResponse containing newly created Batch entity.</returns>
        [System.Web.Http.HttpPost]
        [System.Web.Http.Route("")]
        [System.Web.Http.Authorize(Roles = "Admin")]
        public IHttpActionResult CreateBatch([FromBody] CreateBatchDto dto)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            using (var db = DatabaseConfig.OpenDbConnection())
            {
                var newBatch = new Batch
                {
                    BatchName = dto.BatchName,
                    StartDate = dto.StartDate,
                    EndDate = dto.EndDate,
                    IsActive = dto.IsActive,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                };

                long newId = db.Insert(newBatch, selectIdentity: true);
                newBatch.BatchId = (int)newId;

                // Write-through cache invalidation
                CacheService.Invalidate(AllBatchesCacheKey);

                return Content(HttpStatusCode.Created, ApiResponse<Batch>.Ok(
                    newBatch,
                    "Batch created successfully.",
                    201));
            }
        }

        /// <summary>
        /// Updates an existing training batch. Accessible only to Admins.
        /// </summary>
        /// <remarks>
        /// Called from: Admin Batch Edit Form
        /// Process Logic:
        /// 1. Validates input model.
        /// 2. Locates existing record by ID or throws KeyNotFoundException.
        /// 3. Applies changes and updates record in MySQL.
        /// 4. Clears cached batches list.
        /// 5. Returns updated record.
        /// </remarks>
        /// <param name="id">Batch identifier to update.</param>
        /// <param name="dto">Updated batch properties.</param>
        /// <returns>ApiResponse with updated Batch entity.</returns>
        [System.Web.Http.HttpPut]
        [System.Web.Http.Route("{id:int}")]
        [System.Web.Http.Authorize(Roles = "Admin")]
        public IHttpActionResult UpdateBatch(int id, [FromBody] UpdateBatchDto dto)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            using (var db = DatabaseConfig.OpenDbConnection())
            {
                var batch = db.SingleById<Batch>(id);
                if (batch == null)
                {
                    throw new KeyNotFoundException($"Cannot update: Batch with ID {id} does not exist.");
                }

                batch.BatchName = dto.BatchName;
                batch.StartDate = dto.StartDate;
                batch.EndDate = dto.EndDate;
                batch.IsActive = dto.IsActive;
                batch.UpdatedAt = DateTime.UtcNow;

                db.Update(batch);

                // Cache invalidation
                CacheService.Invalidate(AllBatchesCacheKey);

                return Ok(ApiResponse<Batch>.Ok(batch, "Batch updated successfully."));
            }
        }

        /// <summary>
        /// Deactivates / soft-deletes a batch. Accessible only to Admins.
        /// </summary>
        /// <remarks>
        /// Called from: Admin Batch Management grid
        /// Process Logic:
        /// 1. Retrieves batch from database.
        /// 2. Sets IsActive = false.
        /// 3. Saves to database and purges memory cache.
        /// </remarks>
        /// <param name="id">Target batch ID.</param>
        /// <returns>ApiResponse confirming deactivation.</returns>
        [System.Web.Http.HttpDelete]
        [System.Web.Http.Route("{id:int}")]
        [System.Web.Http.Authorize(Roles = "Admin")]
        public IHttpActionResult DeleteBatch(int id)
        {
            using (var db = DatabaseConfig.OpenDbConnection())
            {
                var batch = db.SingleById<Batch>(id);
                if (batch == null)
                {
                    throw new KeyNotFoundException($"Cannot delete: Batch with ID {id} does not exist.");
                }

                batch.IsActive = false;
                batch.UpdatedAt = DateTime.UtcNow;
                db.Update(batch);

                CacheService.Invalidate(AllBatchesCacheKey);

                return Ok(ApiResponse<object>.Ok(
                    new { BatchId = id, Status = "Deactivated" },
                    $"Batch {id} has been deactivated successfully."));
            }
        }
    }
}
