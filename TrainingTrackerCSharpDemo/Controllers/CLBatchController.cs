// Module Name: CLBatchController.cs
// Purpose: Request/Response controller for training batch management and module assignments.
// Description: Enforces Admin RBAC on batch mutations and delegates business lifecycle operations
//              to BLBatch, returning standardized Response objects.
// Author: Milan Bhadarka

using System;
using TrainingTrackerCSharpDemo.BL;
using TrainingTrackerCSharpDemo.Models;
using TrainingTrackerCSharpDemo.Models.DTO;

namespace TrainingTrackerCSharpDemo.Controllers
{
    /// <summary>
    /// Controller managing training batches and batch-module curriculum assignments.
    /// </summary>
    public class CLBatchController : CLBaseController
    {
        private readonly BLBatch _blBatch = new BLBatch();

        /// <summary>
        /// Lists all active batches for any authenticated user.
        /// </summary>
        /// <remarks>
        /// Called from: Program menu workflows
        /// Process Logic:
        /// 1. Verifies caller is authenticated.
        /// 2. Retrieves active batches via BLBatch.GetAllActive().
        /// </remarks>
        /// <param name="session">Authenticated user session.</param>
        /// <returns>Response containing list of active batches.</returns>
        public Response GetAll(dtoUserSession? session)
        {
            return ExecuteAuthorized(session, Array.Empty<string>(), () =>
            {
                var list = _blBatch.GetAllActive();
                return Response.Success(list, $"Found {list.Count} active batch(es).");
            });
        }

        /// <summary>
        /// Creates a new training batch. Restricted to Admin role.
        /// </summary>
        /// <remarks>
        /// Called from: Admin terminal menu
        /// Process Logic:
        /// 1. Enforces Admin role check.
        /// 2. Calls BLBatch.CreateBatch(dto).
        /// </remarks>
        /// <param name="session">Authenticated Admin session.</param>
        /// <param name="dto">Batch creation DTO.</param>
        /// <returns>Response containing created Batch.</returns>
        public Response CreateBatch(dtoUserSession? session, dtoBatch dto)
        {
            return ExecuteAuthorized(session, new[] { "Admin" }, () =>
            {
                var created = _blBatch.CreateBatch(dto);
                return Response.Success(created, $"Batch '{created.BatchName}' created (ID: {created.BatchId}).");
            });
        }

        /// <summary>
        /// Assigns a syllabus module to a batch and seeds trainee progress rows. Restricted to Admin role.
        /// </summary>
        /// <remarks>
        /// Called from: Admin terminal menu
        /// Process Logic:
        /// 1. Enforces Admin role check.
        /// 2. Executes transactional BLBatch.AssignModuleToBatch(dto).
        /// </remarks>
        /// <param name="session">Authenticated Admin session.</param>
        /// <param name="dto">Assignment DTO.</param>
        /// <returns>Response containing created BatchModule mapping.</returns>
        public Response AssignModule(dtoUserSession? session, dtoAssignBatchModule dto)
        {
            return ExecuteAuthorized(session, new[] { "Admin" }, () =>
            {
                var mapping = _blBatch.AssignModuleToBatch(dto);
                return Response.Success(mapping, $"Module #{mapping.ModuleId} assigned to Batch #{mapping.BatchId}.");
            });
        }

        /// <summary>
        /// Deactivates a batch (soft delete). Restricted to Admin role.
        /// </summary>
        /// <remarks>
        /// Called from: Admin terminal menu
        /// Process Logic:
        /// 1. Enforces Admin role check.
        /// 2. Calls BLBatch.Delete(batchId).
        /// </remarks>
        /// <param name="session">Authenticated Admin session.</param>
        /// <param name="batchId">Target batch ID.</param>
        /// <returns>Response confirming deactivation.</returns>
        public Response DeleteBatch(dtoUserSession? session, int batchId)
        {
            return ExecuteAuthorized(session, new[] { "Admin" }, () =>
            {
                _blBatch.Delete(batchId);
                return Response.Success(null, $"Batch #{batchId} deactivated.");
            });
        }
    }
}
