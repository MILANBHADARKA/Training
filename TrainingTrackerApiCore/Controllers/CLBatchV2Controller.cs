// Module Name: CLBatchV2Controller.cs
// Purpose: Version 2.0 controller showcasing enriched batch API contract (dtoBatchV2).
// Description: Runs side-by-side with CLBatchController v1.0 without breaking legacy consumers.
// Author: Milan Bhadarka

using Microsoft.AspNetCore.Mvc;
using TrainingTrackerApiCore.BL;
using TrainingTrackerApiCore.Models;

namespace TrainingTrackerApiCore.Controllers
{
    /// <summary>
    /// Version 2.0 endpoint returning enriched batch statistics (dtoBatchV2).
    /// </summary>
    [ApiController]
    [Route("api/v2/batches")]
    public class CLBatchV2Controller : ControllerBase
    {
        private readonly BLBatch _blBatch;

        public CLBatchV2Controller(BLBatch blBatch)
        {
            _blBatch = blBatch;
        }

        [HttpGet]
        public IActionResult GetAllV2()
        {
            var list = _blBatch.GetAllBatchesV2();
            return Ok(Models.Response.Success(list, "Version 2.0 enriched batches retrieved successfully."));
        }
    }
}
