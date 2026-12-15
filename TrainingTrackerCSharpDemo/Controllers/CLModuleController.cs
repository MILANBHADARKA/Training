// Module Name: CLModuleController.cs
// Purpose: Request/Response controller for syllabus modules and topics.
// Description: Enforces authentication and Admin authorization for module/topic creation,
//              delegating lifecycle persistence to BLModule.
// Author: Milan Bhadarka

using System;
using TrainingTrackerCSharpDemo.BL;
using TrainingTrackerCSharpDemo.Models;
using TrainingTrackerCSharpDemo.Models.DTO;

namespace TrainingTrackerCSharpDemo.Controllers
{
    /// <summary>
    /// Controller managing syllabus modules and child topics.
    /// </summary>
    public class CLModuleController : CLBaseController
    {
        private readonly BLModule _blModule = new BLModule();

        /// <summary>
        /// Retrieves all active syllabus modules.
        /// </summary>
        /// <remarks>
        /// Called from: Terminal curriculum viewer
        /// Process Logic:
        /// 1. Validates user session.
        /// 2. Returns modules via BLModule.GetAllModules().
        /// </remarks>
        /// <param name="session">Authenticated user session.</param>
        /// <returns>Response containing active Module list.</returns>
        public Response GetAllModules(dtoUserSession? session)
        {
            return ExecuteAuthorized(session, Array.Empty<string>(), () =>
            {
                var modules = _blModule.GetAllModules();
                return Response.Success(modules, $"Found {modules.Count} active module(s).");
            });
        }

        /// <summary>
        /// Retrieves active topics optionally filtered by module ID.
        /// </summary>
        /// <remarks>
        /// Called from: Terminal curriculum &amp; discussion menus
        /// Process Logic:
        /// 1. Validates user session.
        /// 2. Returns topics from BLModule.GetTopics().
        /// </remarks>
        /// <param name="session">Authenticated user session.</param>
        /// <param name="moduleId">Optional module filter.</param>
        /// <returns>Response containing Topic list.</returns>
        public Response GetTopics(dtoUserSession? session, int? moduleId = null)
        {
            return ExecuteAuthorized(session, Array.Empty<string>(), () =>
            {
                var topics = _blModule.GetTopics(moduleId);
                return Response.Success(topics, $"Found {topics.Count} active topic(s).");
            });
        }

        /// <summary>
        /// Creates a new syllabus module. Restricted to Admin role.
        /// </summary>
        /// <remarks>
        /// Called from: Admin terminal menu
        /// Process Logic:
        /// 1. Enforces Admin role.
        /// 2. Calls BLModule.CreateModule(dto).
        /// </remarks>
        /// <param name="session">Authenticated Admin session.</param>
        /// <param name="dto">Module DTO.</param>
        /// <returns>Response containing created Module.</returns>
        public Response CreateModule(dtoUserSession? session, dtoModule dto)
        {
            return ExecuteAuthorized(session, new[] { "Admin" }, () =>
            {
                var created = _blModule.CreateModule(dto);
                return Response.Success(created, $"Module '{created.ModuleName}' created (ID: {created.ModuleId}).");
            });
        }

        /// <summary>
        /// Creates a new topic inside a module. Restricted to Admin role.
        /// </summary>
        /// <remarks>
        /// Called from: Admin terminal menu
        /// Process Logic:
        /// 1. Enforces Admin role.
        /// 2. Calls BLModule.CreateTopic(dto).
        /// </remarks>
        /// <param name="session">Authenticated Admin session.</param>
        /// <param name="dto">Topic DTO.</param>
        /// <returns>Response containing created Topic.</returns>
        public Response CreateTopic(dtoUserSession? session, dtoTopic dto)
        {
            return ExecuteAuthorized(session, new[] { "Admin" }, () =>
            {
                var created = _blModule.CreateTopic(dto);
                return Response.Success(created, $"Topic '{created.TopicName}' created (ID: {created.TopicId}).");
            });
        }
    }
}
