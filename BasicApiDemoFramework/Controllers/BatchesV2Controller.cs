// Module Name: BatchesV2Controller.cs
// Purpose: RESTful Web API Controller demonstrating Version 2.0 API contract changes.
// Description: Illustrates backwards-compatible API Versioning using Microsoft.AspNet.WebApi.Versioning,
//              presenting an expanded payload structure (BatchV2Dto) with aggregate trainee counts
//              and standardized status labels.
// Author: Milan Bhadarka

using System;
using System.Collections.Generic;
using System.Linq;
using System.Web.Http;
using BasicApiDemoFramework.Data;
using BasicApiDemoFramework.Models;
using Microsoft.Web.Http;
using ServiceStack.OrmLite;

namespace BasicApiDemoFramework.Controllers
{
    /// <summary>
    /// Version 2.0 Controller for batches showcasing upgraded contract schemas and aggregated stats.
    /// </summary>
    [ApiVersion("2.0")]
    [System.Web.Http.RoutePrefix("api/v{version:apiVersion}/batches")]
    public class BatchesV2Controller : ApiController
    {
        /// <summary>
        /// Retrieves all batches according to the expanded Version 2.0 schema specification.
        /// </summary>
        /// <remarks>
        /// Called from: Modern Frontend Clients, Partner APIs
        /// Process Logic:
        /// 1. Queries all batches from MySQL database.
        /// 2. Queries member counts grouped by batchId.
        /// 3. Projects into enhanced BatchV2Dto model with generated batch code and status label.
        /// 4. Returns standardized ApiResponse.
        /// </remarks>
        /// <returns>ApiResponse containing List of BatchV2Dto.</returns>
        [System.Web.Http.HttpGet]
        [System.Web.Http.Route("")]
        public IHttpActionResult GetAllBatchesV2()
        {
            using (var db = DatabaseConfig.OpenDbConnection())
            {
                var batches = db.Select<Batch>();
                var members = db.Select<Member>();

                var responseList = batches.Select(b =>
                {
                    int traineeCount = members.Count(m => m.BatchId == b.BatchId);
                    string statusDesc = b.IsActive
                        ? (b.EndDate.HasValue && b.EndDate < DateTime.Today ? "Completed" : "Active - In Progress")
                        : "Archived / Deactivated";

                    return new BatchV2Dto
                    {
                        BatchId = b.BatchId,
                        BatchName = b.BatchName,
                        BatchCode = $"BATCH-{b.BatchId:D4}",
                        TotalTrainees = traineeCount,
                        StartDate = b.StartDate,
                        EndDate = b.EndDate,
                        StatusDescription = statusDesc,
                        ApiContractVersion = "v2.0"
                    };
                }).ToList();

                return Ok(ApiResponse<List<BatchV2Dto>>.Ok(
                    responseList,
                    "Version 2.0 Batches retrieved successfully with enriched metadata."));
            }
        }
    }
}
