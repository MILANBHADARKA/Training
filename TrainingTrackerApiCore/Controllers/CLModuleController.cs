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

        public CLModuleController(BLModule blModule)
        {
            _blModule = blModule;
        }

        [HttpGet]
        [Authorize]
        public IActionResult GetAllModules()
        {
            var list = _blModule.GetAllModules();
            return Ok(Models.Response.Success(list, $"Found {list.Count} active module(s)."));
        }

        [HttpGet("topics")]
        [Authorize]
        public IActionResult GetTopics([FromQuery] int? moduleId = null)
        {
            var list = _blModule.GetTopics(moduleId);
            return Ok(Models.Response.Success(list, $"Found {list.Count} active topic(s)."));
        }

        [HttpPost]
        [Authorize(Policy = "AdminOnly")]
        public IActionResult CreateModule([FromBody] dtoModule dto)
        {
            var created = _blModule.CreateModule(dto);
            return StatusCode(StatusCodes.Status201Created, Models.Response.Success(created, $"Module '{created.ModuleName}' created."));
        }

        [HttpPost("topics")]
        [Authorize(Policy = "AdminOnly")]
        public IActionResult CreateTopic([FromBody] dtoTopic dto)
        {
            var created = _blModule.CreateTopic(dto);
            return StatusCode(StatusCodes.Status201Created, Models.Response.Success(created, $"Topic '{created.TopicName}' created."));
        }

        [HttpDelete("{id:int:min(1)}")]
        [Authorize(Policy = "AdminOnly")]
        public IActionResult DeleteModule([FromRoute] int id)
        {
            _blModule.Delete(id);
            return Ok(Models.Response.Success(new { ModuleId = id, IsActive = false }, $"Module #{id} deactivated."));
        }
    }
}
