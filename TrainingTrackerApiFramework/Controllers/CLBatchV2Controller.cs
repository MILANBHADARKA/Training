// Module Name: CLBatchV2Controller.cs
// Purpose: Request/Response Version 2.0 controller showcasing contract evolution.
// Description: Serves GET /api/v2/batches returning dtoBatchV2 with computed BatchCode,
//              TotalTrainees, AssignedModulesCount, and StatusLabel fields.
// Author: Milan Bhadarka

using System.Web.Http;
using Microsoft.Web.Http;
using TrainingTrackerApiFramework.BL;
using TrainingTrackerApiFramework.Models;

namespace TrainingTrackerApiFramework.Controllers
{
    /// <summary>
    /// Version 2.0 controller providing enriched batch summary contracts.
    /// </summary>
    [ApiVersion("2.0")]
    [System.Web.Http.RoutePrefix("api/v{version:apiVersion}/batches")]
    public class CLBatchV2Controller : ApiController
    {
        private readonly BLBatch _blBatch = new BLBatch();

        /// <summary>
        /// Retrieves all batches formatted under the Version 2.0 contract (dtoBatchV2).
        /// </summary>
        /// <remarks>
        /// Called from: Modern Dashboards &amp; Postman API Versioning Tests
        /// Process Logic:
        /// 1. Calls BLBatch.GetAllBatchesV2() to aggregate trainee and module counts.
        /// 2. Returns enriched dtoBatchV2 list inside Response.Success().
        /// </remarks>
        /// <returns>Response containing dtoBatchV2 collection.</returns>
        [System.Web.Http.HttpGet]
        [System.Web.Http.Route("")]
        public IHttpActionResult GetAllV2()
        {
            var list = _blBatch.GetAllBatchesV2();
            return Ok(Response.Success(list, "Version 2.0 enriched batches retrieved successfully."));
        }
    }
}
