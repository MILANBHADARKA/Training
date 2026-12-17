// Module Name: CLModuleController.cs
// Purpose: Request/Response controller for syllabus modules and child topics.
// Description: Handles GET/POST/DELETE routes for modules and topics, delegating business logic
//              and transactional progress seeding to BLModule.
// Author: Milan Bhadarka

using System.Net;
using System.Web.Http;
using TrainingTrackerApiFramework.BL;
using TrainingTrackerApiFramework.Filters;
using TrainingTrackerApiFramework.Models;
using TrainingTrackerApiFramework.Models.DTO;

namespace TrainingTrackerApiFramework.Controllers
{
    /// <summary>
    /// Manages syllabus modules and learning topics.
    /// </summary>
    [RoutePrefix("api/v1/modules")]
    public class CLModuleController : ApiController
    {
        private readonly BLModule _blModule = new BLModule();

        /// <summary>
        /// Retrieves all active syllabus modules (HTTP cached + MemoryCache).
        /// </summary>
        [HttpGet]
        [Route("")]
        [RoleAuthorize]
        [HttpCache(DurationSeconds = 60, IsPublic = false)]
        public IHttpActionResult GetAllModules()
        {
            var modules = _blModule.GetAllModules();
            return Ok(Response.Success(modules, $"Found {modules.Count} active module(s)."));
        }

        /// <summary>
        /// Retrieves active topics optionally filtered by moduleId.
        /// </summary>
        /// <param name="moduleId">Optional parent module ID.</param>
        [HttpGet]
        [Route("topics")]
        [RoleAuthorize]
        public IHttpActionResult GetTopics(int? moduleId = null)
        {
            var topics = _blModule.GetTopics(moduleId);
            return Ok(Response.Success(topics, $"Found {topics.Count} active topic(s)."));
        }

        /// <summary>
        /// Creates a new syllabus module. Restricted to Admin role.
        /// </summary>
        /// <param name="dto">Module creation DTO.</param>
        [HttpPost]
        [Route("")]
        [RoleAuthorize(Roles = "Admin")]
        public IHttpActionResult CreateModule([FromBody] dtoModule dto)
        {
            var created = _blModule.CreateModule(dto);
            return Content(HttpStatusCode.Created, Response.Success(created, $"Module '{created.ModuleName}' created."));
        }

        /// <summary>
        /// Creates a new learning topic and auto-seeds trainee progress rows atomically.
        /// Restricted to Admin role.
        /// </summary>
        /// <param name="dto">Topic creation DTO.</param>
        [HttpPost]
        [Route("topics")]
        [RoleAuthorize(Roles = "Admin")]
        public IHttpActionResult CreateTopic([FromBody] dtoTopic dto)
        {
            var created = _blModule.CreateTopic(dto);
            return Content(HttpStatusCode.Created, Response.Success(created, $"Topic '{created.TopicName}' created."));
        }

        /// <summary>
        /// Soft-deletes a syllabus module. Restricted to Admin role.
        /// </summary>
        /// <param name="id">Target module ID.</param>
        [HttpDelete]
        [Route("{id:int}")]
        [RoleAuthorize(Roles = "Admin")]
        public IHttpActionResult DeleteModule(int id)
        {
            _blModule.Delete(id);
            return Ok(Response.Success(new { ModuleId = id, IsActive = false }, $"Module #{id} deactivated."));
        }
    }
}
