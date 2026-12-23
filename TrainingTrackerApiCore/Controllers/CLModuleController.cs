// Module Name: CLModuleController.cs
// Purpose: Thin ASP.NET Core controller for syllabus modules and learning topics.
// Description: Receives BLModule via DI and enforces AdminOnly policy for write operations.
// Author: Milan Bhadarka

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TrainingTrackerApiCore.BL;
using TrainingTrackerApiCore.Models;
using TrainingTrackerApiCore.Models.DTO;

namespace TrainingTrackerApiCore.Controllers
{
    /// <summary>
    /// Manages syllabus modules and child learning topics.
    /// </summary>
    [ApiController]
    [Route("api/v1/modules")]
    public class CLModuleController : ControllerBase
    {
        private readonly BLModule _blModule;

        /// <summary>
        /// Initializes CLModuleController with DI-injected BLModule service.
        /// </summary>
        /// <param name="blModule">Syllabus module and topic business logic.</param>
        public CLModuleController(BLModule blModule)
        {
            _blModule = blModule;
        }

        /// <summary>
        /// Retrieves all active syllabus modules (cached 60s).
        /// </summary>
        /// <remarks>
        /// Called from: Client HTTP GET /api/v1/modules
        /// </remarks>
        /// <returns>HTTP 200 OK with active Module list.</returns>
        [HttpGet]
        [Authorize]
        public IActionResult GetAllModules()
        {
            var list = _blModule.GetAllModules();
            return Ok(Models.Response.Success(list, $"Found {list.Count} active module(s)."));
        }

        /// <summary>
        /// Retrieves active learning topics, optionally filtered by parent module ID.
        /// </summary>
        /// <remarks>
        /// Called from: Client HTTP GET /api/v1/modules/topics
        /// </remarks>
        /// <param name="moduleId">Optional parent module ID filter.</param>
        /// <returns>HTTP 200 OK with active Topic list.</returns>
        [HttpGet("topics")]
        [Authorize]
        public IActionResult GetTopics([FromQuery] int? moduleId = null)
        {
            var list = _blModule.GetTopics(moduleId);
            return Ok(Models.Response.Success(list, $"Found {list.Count} active topic(s)."));
        }

        /// <summary>
        /// Creates a new syllabus module (AdminOnly policy).
        /// </summary>
        /// <remarks>
        /// Called from: Client HTTP POST /api/v1/modules
        /// </remarks>
        /// <param name="dto">Module creation payload.</param>
        /// <returns>HTTP 201 Created with newly created Module entity.</returns>
        [HttpPost]
        [Authorize(Policy = "AdminOnly")]
        public IActionResult CreateModule([FromBody] dtoModule dto)
        {
            var created = _blModule.CreateModule(dto);
            return StatusCode(StatusCodes.Status201Created, Models.Response.Success(created, $"Module '{created.ModuleName}' created."));
        }

        /// <summary>
        /// Creates a new learning topic and seeds trainee Progress rows (AdminOnly policy).
        /// </summary>
        /// <remarks>
        /// Called from: Client HTTP POST /api/v1/modules/topics
        /// </remarks>
        /// <param name="dto">Topic creation payload.</param>
        /// <returns>HTTP 201 Created with newly created Topic entity.</returns>
        [HttpPost("topics")]
        [Authorize(Policy = "AdminOnly")]
        public IActionResult CreateTopic([FromBody] dtoTopic dto)
        {
            var created = _blModule.CreateTopic(dto);
            return StatusCode(StatusCodes.Status201Created, Models.Response.Success(created, $"Topic '{created.TopicName}' created."));
        }

        /// <summary>
        /// Soft-deletes (deactivates) an active syllabus module (AdminOnly policy).
        /// </summary>
        /// <remarks>
        /// Called from: Client HTTP DELETE /api/v1/modules/{id}
        /// </remarks>
        /// <param name="id">Target module ID.</param>
        /// <returns>HTTP 200 OK confirming deactivation.</returns>
        [HttpDelete("{id:int:min(1)}")]
        [Authorize(Policy = "AdminOnly")]
        public IActionResult DeleteModule([FromRoute] int id)
        {
            _blModule.Delete(id);
            return Ok(Models.Response.Success(new { ModuleId = id, IsActive = false }, $"Module #{id} deactivated."));
        }
    }
}
