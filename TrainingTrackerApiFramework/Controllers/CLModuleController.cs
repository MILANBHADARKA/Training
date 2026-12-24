// Module Name: CLModuleController.cs
// Purpose: Request/Response controller for syllabus modules and child topics CRUD.
// Description: JrReconciler/SrReconciler/Admin hold full CRUD; Trainees receive read-only access
//              scoped strictly to modules and topics assigned to their own batch.
// Author: Milan Bhadarka

using System;
using System.Collections.Generic;
using System.Net;
using System.Security.Claims;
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
    [RoleAuthorize]
    public class CLModuleController : ApiController
    {
        private readonly BLModule _blModule = new BLModule();

        /// <summary>
        /// Retrieves active modules (Trainees scoped strictly to their own batch).
        /// </summary>
        [HttpGet]
        [Route("")]
        [HttpCache(DurationSeconds = 60, IsPublic = false)]
        public IHttpActionResult GetAllModules()
        {
            var (callerId, callerRole) = GetCallerIdentity();
            var modules = _blModule.GetModulesForCaller(callerId, callerRole);
            return Ok(Response.Success(modules, $"Found {modules.Count} active module(s)."));
        }

        /// <summary>
        /// Retrieves a single active module by ID (Trainees restricted to assigned modules).
        /// </summary>
        [HttpGet]
        [Route("{id:int}")]
        public IHttpActionResult GetById(int id)
        {
            var (callerId, callerRole) = GetCallerIdentity();
            if (string.Equals(callerRole, "Trainee", StringComparison.OrdinalIgnoreCase) &&
                !_blModule.IsModuleAssignedToMember(callerId, id))
            {
                throw new UnauthorizedAccessException("Trainees can only view modules assigned to their own batch.");
            }

            var module = _blModule.GetById(id);
            if (module == null)
                throw new KeyNotFoundException($"Active Module ID {id} was not found.");

            return Ok(Response.Success(module, $"Module #{id} retrieved."));
        }

        /// <summary>
        /// Retrieves active topics optionally filtered by moduleId (Trainees batch-scoped).
        /// </summary>
        [HttpGet]
        [Route("topics")]
        public IHttpActionResult GetTopics(int? moduleId = null)
        {
            var (callerId, callerRole) = GetCallerIdentity();
            var topics = _blModule.GetTopicsForCaller(callerId, callerRole, moduleId);
            return Ok(Response.Success(topics, $"Found {topics.Count} active topic(s)."));
        }

        /// <summary>
        /// Retrieves a single active topic by ID (Trainees restricted to assigned modules).
        /// </summary>
        [HttpGet]
        [Route("topics/{id:int}")]
        public IHttpActionResult GetTopicById(int id)
        {
            var topic = _blModule.GetTopicById(id);
            var (callerId, callerRole) = GetCallerIdentity();
            if (string.Equals(callerRole, "Trainee", StringComparison.OrdinalIgnoreCase) &&
                !_blModule.IsModuleAssignedToMember(callerId, topic.ModuleId))
            {
                throw new UnauthorizedAccessException("Trainees can only view topics belonging to their own batch.");
            }

            return Ok(Response.Success(topic, $"Topic #{id} retrieved."));
        }

        /// <summary>
        /// Creates a new syllabus module (JrReconciler/SrReconciler/Admin).
        /// </summary>
        [HttpPost]
        [Route("")]
        [RoleAuthorize(Roles = "JrReconciler,SrReconciler,Admin")]
        public IHttpActionResult CreateModule([FromBody] dtoModule dto)
        {
            var created = _blModule.CreateModule(dto);
            return Content(HttpStatusCode.Created, Response.Success(created, $"Module '{created.ModuleName}' created."));
        }

        /// <summary>
        /// Updates an existing syllabus module (JrReconciler/SrReconciler/Admin).
        /// </summary>
        [HttpPut]
        [Route("{id:int}")]
        [RoleAuthorize(Roles = "JrReconciler,SrReconciler,Admin")]
        public IHttpActionResult UpdateModule(int id, [FromBody] dtoModule dto)
        {
            var updated = _blModule.UpdateModule(id, dto);
            return Ok(Response.Success(updated, $"Module #{id} updated."));
        }

        /// <summary>
        /// Creates a new learning topic and auto-seeds trainee progress rows (JrReconciler/SrReconciler/Admin).
        /// </summary>
        [HttpPost]
        [Route("topics")]
        [RoleAuthorize(Roles = "JrReconciler,SrReconciler,Admin")]
        public IHttpActionResult CreateTopic([FromBody] dtoTopic dto)
        {
            var created = _blModule.CreateTopic(dto);
            return Content(HttpStatusCode.Created, Response.Success(created, $"Topic '{created.TopicName}' created."));
        }

        /// <summary>
        /// Updates an existing learning topic (JrReconciler/SrReconciler/Admin).
        /// </summary>
        [HttpPut]
        [Route("topics/{id:int}")]
        [RoleAuthorize(Roles = "JrReconciler,SrReconciler,Admin")]
        public IHttpActionResult UpdateTopic(int id, [FromBody] dtoTopic dto)
        {
            var updated = _blModule.UpdateTopic(id, dto);
            return Ok(Response.Success(updated, $"Topic #{id} updated."));
        }

        /// <summary>
        /// Soft-deletes a syllabus module (JrReconciler/SrReconciler/Admin).
        /// </summary>
        [HttpDelete]
        [Route("{id:int}")]
        [RoleAuthorize(Roles = "JrReconciler,SrReconciler,Admin")]
        public IHttpActionResult DeleteModule(int id)
        {
            _blModule.Delete(id);
            return Ok(Response.Success(new { ModuleId = id, IsActive = false }, $"Module #{id} deactivated."));
        }

        /// <summary>
        /// Soft-deletes a learning topic (JrReconciler/SrReconciler/Admin).
        /// </summary>
        [HttpDelete]
        [Route("topics/{id:int}")]
        [RoleAuthorize(Roles = "JrReconciler,SrReconciler,Admin")]
        public IHttpActionResult DeleteTopic(int id)
        {
            _blModule.DeleteTopic(id);
            return Ok(Response.Success(new { TopicId = id, IsActive = false }, $"Topic #{id} deactivated."));
        }

        private (int MemberId, string RoleName) GetCallerIdentity()
        {
            var identity = User.Identity as ClaimsIdentity;
            int.TryParse(identity?.FindFirst(ClaimTypes.NameIdentifier)?.Value, out int memberId);
            string role = identity?.FindFirst(ClaimTypes.Role)?.Value ?? "Trainee";
            return (memberId, role);
        }
    }
}
