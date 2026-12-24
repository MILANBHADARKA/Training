// Module Name: CLModuleController.cs
// Purpose: Thin ASP.NET Core controller for syllabus modules and learning topics CRUD.
// Description: ReconcilerOrAdmin hold full CRUD; Trainees get read-only access scoped strictly
//              to modules and topics assigned to their own batch.
// Author: Milan Bhadarka

using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TrainingTrackerApiCore.BL;
using TrainingTrackerApiCore.Models.DTO;

namespace TrainingTrackerApiCore.Controllers
{
    /// <summary>
    /// Manages syllabus modules and child learning topics.
    /// </summary>
    [ApiController]
    [Route("api/modules")]
    [Authorize]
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
        /// Retrieves active modules (Trainees scoped strictly to their own batch's assigned modules).
        /// </summary>
        /// <remarks>
        /// Called from: Client HTTP GET /api/modules
        /// </remarks>
        /// <returns>HTTP 200 OK with active Module list.</returns>
        [HttpGet]
        public IActionResult GetAllModules()
        {
            var (callerId, callerRole) = GetCallerIdentity();
            var list = _blModule.GetModulesForCaller(callerId, callerRole);
            return Ok(Models.Response.Success(list, $"Found {list.Count} active module(s)."));
        }

        /// <summary>
        /// Retrieves a single active module by ID (Trainees restricted to assigned modules).
        /// </summary>
        /// <remarks>
        /// Called from: Client HTTP GET /api/modules/{id}
        /// </remarks>
        /// <param name="id">Module ID.</param>
        /// <returns>HTTP 200 OK with matching Module entity.</returns>
        [HttpGet("{id:int:min(1)}")]
        public IActionResult GetById([FromRoute] int id)
        {
            var (callerId, callerRole) = GetCallerIdentity();
            if (string.Equals(callerRole, "Trainee", StringComparison.OrdinalIgnoreCase) &&
                !_blModule.IsModuleAssignedToMember(callerId, id))
            {
                throw new UnauthorizedAccessException("Trainees can only view modules assigned to their own batch.");
            }

            var module = _blModule.GetById(id)
                ?? throw new KeyNotFoundException($"Active Module ID {id} was not found.");
            return Ok(Models.Response.Success(module, $"Module #{id} retrieved."));
        }

        /// <summary>
        /// Retrieves active topics (Trainees scoped to their own batch's assigned modules).
        /// </summary>
        /// <remarks>
        /// Called from: Client HTTP GET /api/modules/topics
        /// </remarks>
        /// <param name="moduleId">Optional parent module ID filter.</param>
        /// <returns>HTTP 200 OK with active Topic list.</returns>
        [HttpGet("topics")]
        public IActionResult GetTopics([FromQuery] int? moduleId = null)
        {
            var (callerId, callerRole) = GetCallerIdentity();
            var list = _blModule.GetTopicsForCaller(callerId, callerRole, moduleId);
            return Ok(Models.Response.Success(list, $"Found {list.Count} active topic(s)."));
        }

        /// <summary>
        /// Retrieves a single active topic by ID (Trainees restricted to assigned batch modules).
        /// </summary>
        /// <remarks>
        /// Called from: Client HTTP GET /api/modules/topics/{id}
        /// </remarks>
        /// <param name="id">Topic ID.</param>
        /// <returns>HTTP 200 OK with Topic entity.</returns>
        [HttpGet("topics/{id:int:min(1)}")]
        public IActionResult GetTopicById([FromRoute] int id)
        {
            var topic = _blModule.GetTopicById(id);
            var (callerId, callerRole) = GetCallerIdentity();
            if (string.Equals(callerRole, "Trainee", StringComparison.OrdinalIgnoreCase) &&
                !_blModule.IsModuleAssignedToMember(callerId, topic.ModuleId))
            {
                throw new UnauthorizedAccessException("Trainees can only view topics belonging to their own batch.");
            }

            return Ok(Models.Response.Success(topic, $"Topic #{id} retrieved."));
        }

        /// <summary>
        /// Creates a new syllabus module (ReconcilerOrAdmin policy).
        /// </summary>
        /// <remarks>
        /// Called from: Client HTTP POST /api/modules
        /// </remarks>
        /// <param name="dto">Module creation payload.</param>
        /// <returns>HTTP 201 Created with newly created Module entity.</returns>
        [HttpPost]
        [Authorize(Policy = "ReconcilerOrAdmin")]
        public IActionResult CreateModule([FromBody] dtoModule dto)
        {
            var created = _blModule.CreateModule(dto);
            return StatusCode(StatusCodes.Status201Created, Models.Response.Success(created, $"Module '{created.ModuleName}' created."));
        }

        /// <summary>
        /// Updates an existing syllabus module (ReconcilerOrAdmin policy).
        /// </summary>
        /// <remarks>
        /// Called from: Client HTTP PUT /api/modules/{id}
        /// </remarks>
        /// <param name="id">Target module ID.</param>
        /// <param name="dto">Updated module payload.</param>
        /// <returns>HTTP 200 OK with updated Module entity.</returns>
        [HttpPut("{id:int:min(1)}")]
        [Authorize(Policy = "ReconcilerOrAdmin")]
        public IActionResult UpdateModule([FromRoute] int id, [FromBody] dtoModule dto)
        {
            var updated = _blModule.UpdateModule(id, dto);
            return Ok(Models.Response.Success(updated, $"Module #{id} updated."));
        }

        /// <summary>
        /// Creates a new learning topic and seeds trainee Progress rows (ReconcilerOrAdmin policy).
        /// </summary>
        /// <remarks>
        /// Called from: Client HTTP POST /api/modules/topics
        /// </remarks>
        /// <param name="dto">Topic creation payload.</param>
        /// <returns>HTTP 201 Created with newly created Topic entity.</returns>
        [HttpPost("topics")]
        [Authorize(Policy = "ReconcilerOrAdmin")]
        public IActionResult CreateTopic([FromBody] dtoTopic dto)
        {
            var created = _blModule.CreateTopic(dto);
            return StatusCode(StatusCodes.Status201Created, Models.Response.Success(created, $"Topic '{created.TopicName}' created."));
        }

        /// <summary>
        /// Updates an existing learning topic (ReconcilerOrAdmin policy).
        /// </summary>
        /// <remarks>
        /// Called from: Client HTTP PUT /api/modules/topics/{id}
        /// </remarks>
        /// <param name="id">Target topic ID.</param>
        /// <param name="dto">Updated topic payload.</param>
        /// <returns>HTTP 200 OK with updated Topic entity.</returns>
        [HttpPut("topics/{id:int:min(1)}")]
        [Authorize(Policy = "ReconcilerOrAdmin")]
        public IActionResult UpdateTopic([FromRoute] int id, [FromBody] dtoTopic dto)
        {
            var updated = _blModule.UpdateTopic(id, dto);
            return Ok(Models.Response.Success(updated, $"Topic #{id} updated."));
        }

        /// <summary>
        /// Soft-deletes (deactivates) an active syllabus module (ReconcilerOrAdmin policy).
        /// </summary>
        /// <remarks>
        /// Called from: Client HTTP DELETE /api/modules/{id}
        /// </remarks>
        /// <param name="id">Target module ID.</param>
        /// <returns>HTTP 200 OK confirming deactivation.</returns>
        [HttpDelete("{id:int:min(1)}")]
        [Authorize(Policy = "ReconcilerOrAdmin")]
        public IActionResult DeleteModule([FromRoute] int id)
        {
            _blModule.Delete(id);
            return Ok(Models.Response.Success(new { ModuleId = id, IsActive = false }, $"Module #{id} deactivated."));
        }

        /// <summary>
        /// Soft-deletes (deactivates) an active learning topic (ReconcilerOrAdmin policy).
        /// </summary>
        /// <remarks>
        /// Called from: Client HTTP DELETE /api/modules/topics/{id}
        /// </remarks>
        /// <param name="id">Target topic ID.</param>
        /// <returns>HTTP 200 OK confirming deactivation.</returns>
        [HttpDelete("topics/{id:int:min(1)}")]
        [Authorize(Policy = "ReconcilerOrAdmin")]
        public IActionResult DeleteTopic([FromRoute] int id)
        {
            _blModule.DeleteTopic(id);
            return Ok(Models.Response.Success(new { TopicId = id, IsActive = false }, $"Topic #{id} deactivated."));
        }

        /// <summary>
        /// Extracts caller MemberId and RoleName from verified JWT claims.
        /// </summary>
        /// <returns>Tuple of caller MemberId and RoleName.</returns>
        private (int MemberId, string RoleName) GetCallerIdentity()
        {
            int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out int memberId);
            string role = User.FindFirstValue(ClaimTypes.Role) ?? "Trainee";
            return (memberId, role);
        }
    }
}
