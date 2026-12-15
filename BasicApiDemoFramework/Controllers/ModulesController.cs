// Module Name: ModulesController.cs
// Purpose: Web API Controller for managing syllabus training modules.
// Description: Exposes role-protected endpoints for querying syllabus modules and allowing
//              administrators to create new modules.
// Author: Milan Bhadarka

using BasicApiDemoFramework.Data;
using BasicApiDemoFramework.Models;
using ServiceStack.OrmLite;
using System;
using System.Collections.Generic;
using System.Net;
using System.Security.Claims;
using System.Web.Http;

namespace BasicApiDemoFramework.Controllers
{
    /// <summary>
    /// Manages syllabus learning modules.
    /// </summary>
    [RoutePrefix("api/v1/modules")]
    public class ModulesController : ApiController
    {
        /// <summary>
        /// Retrieves all syllabus learning modules.
        /// </summary>
        /// <remarks>
        /// Called from: Course Outline UI, Trainee Syllabus View
        /// Process Logic:
        /// 1. Queries 'modules' table from MySQL.
        /// 2. Returns module list wrapped in ApiResponse.
        /// </remarks>
        /// <returns>ApiResponse containing list of Module entities.</returns>
        [HttpGet]
        [Authorize(Roles = "Admin")]
        [Route("")]
        public IHttpActionResult GetAllModules()
        {
            using (var db = DatabaseConfig.OpenDbConnection())
            {
                var modules = db.Select<Module>();
                return Ok(ApiResponse<List<Module>>.Ok(modules, $"Found {modules.Count} modules."));
            }
        }

        /// <summary>
        /// Creates a new syllabus module. Accessible to Admins only.
        /// </summary>
        /// <remarks>
        /// Called from: Admin Curriculum Editor
        /// Process Logic:
        /// 1. Validates incoming model requirements.
        /// 2. Inserts new record into 'modules' table with selectIdentity: true.
        /// 3. Returns HTTP 201 Created with new Module entity.
        /// </remarks>
        /// <param name="module">Module creation payload.</param>
        /// <returns>ApiResponse containing newly created Module entity.</returns>
        [HttpPost]
        [Authorize(Roles = "Admin")]
        [Route("")]
        public IHttpActionResult CreateModule([FromBody] CreateModuleDto module)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            using (var db = DatabaseConfig.OpenDbConnection())
            {
                var newModule = new Module
                {
                    ModuleName = module.ModuleName,
                    Description = module.ModuleDescription ?? string.Empty
                };
                long newId = db.Insert(newModule, selectIdentity: true);
                newModule.ModuleId = (int)newId;

                return Content(HttpStatusCode.Created, ApiResponse<Module>.Ok(newModule, "Module created successfully.", 201));
            }
        }
    }
}