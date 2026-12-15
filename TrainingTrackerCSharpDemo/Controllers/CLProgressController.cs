// Module Name: CLProgressController.cs
// Purpose: Request/Response controller for progress updates, reconciliations, and dashboards.
// Description: Enforces role access (Trainee/Admin for progress edits; Reconciler/Admin for
//              reconciliation approvals) and returns standardized Response envelopes.
// Author: Milan Bhadarka

using System;
using TrainingTrackerCSharpDemo.BL;
using TrainingTrackerCSharpDemo.Models;
using TrainingTrackerCSharpDemo.Models.DTO;

namespace TrainingTrackerCSharpDemo.Controllers
{
    /// <summary>
    /// Controller managing topic progress logging, Jr/Sr reconciliation, and completion analytics.
    /// </summary>
    public class CLProgressController : CLBaseController
    {
        private readonly BLProgress _blProgress = new BLProgress();

        /// <summary>
        /// Retrieves joined topic progress records (scoped automatically for Trainees).
        /// </summary>
        /// <remarks>
        /// Called from: Terminal Progress &amp; Review menus
        /// Process Logic:
        /// 1. Authenticates caller.
        /// 2. If Trainee, restricts query to session.MemberId.
        /// 3. If Admin or Reconciler, returns all trainee progress records.
        /// </remarks>
        /// <param name="session">Authenticated caller session.</param>
        /// <returns>Response containing List of dtoProgressView.</returns>
        public Response GetProgress(dtoUserSession? session)
        {
            return ExecuteAuthorized(session, Array.Empty<string>(), () =>
            {
                int? memberFilter = string.Equals(session!.RoleName, "Trainee", StringComparison.OrdinalIgnoreCase)
                    ? session.MemberId
                    : null;

                var list = _blProgress.GetProgressList(memberFilter);
                return Response.Success(list, $"Loaded {list.Count} progress record(s).");
            });
        }

        /// <summary>
        /// Retrieves completed topics awaiting Junior or Senior reconciliation.
        /// </summary>
        /// <remarks>
        /// Called from: Reconciler/Admin menu
        /// Process Logic:
        /// 1. Enforces Reconciler or Admin role.
        /// 2. Queries BLProgress.GetPendingReconciliations().
        /// </remarks>
        /// <param name="session">Authenticated Reconciler or Admin session.</param>
        /// <returns>Response containing pending progress records.</returns>
        public Response GetPendingReconciliations(dtoUserSession? session)
        {
            return ExecuteAuthorized(session, new[] { "Reconciler", "Admin" }, () =>
            {
                var list = _blProgress.GetPendingReconciliations();
                return Response.Success(list, $"Found {list.Count} item(s) awaiting reconciliation.");
            });
        }

        /// <summary>
        /// Logs trainee hours spent and completion status.
        /// </summary>
        /// <remarks>
        /// Called from: Trainee terminal menu
        /// Process Logic:
        /// 1. Enforces Trainee or Admin role.
        /// 2. Delegates update lifecycle to BLProgress.UpdateTraineeProgress().
        /// </remarks>
        /// <param name="session">Authenticated caller session.</param>
        /// <param name="dto">Progress update DTO.</param>
        /// <returns>Response with updated Progress record.</returns>
        public Response UpdateProgress(dtoUserSession? session, dtoProgressUpdate dto)
        {
            return ExecuteAuthorized(session, new[] { "Trainee", "Admin" }, () =>
            {
                var updated = _blProgress.UpdateTraineeProgress(dto, session!);
                return Response.Success(updated, $"Progress #{updated.ProgressId} saved as '{updated.Status}'.");
            });
        }

        /// <summary>
        /// Submits Junior or Senior reconciliation approval/rejection.
        /// </summary>
        /// <remarks>
        /// Called from: Reconciler/Admin review menu
        /// Process Logic:
        /// 1. Enforces Reconciler or Admin role on server.
        /// 2. Calls BLProgress.ReconcileProgress() which enforces Completed -> Jr -> Sr stage order.
        /// </remarks>
        /// <param name="session">Authenticated Reconciler or Admin session.</param>
        /// <param name="dto">Reconciliation DTO.</param>
        /// <returns>Response confirming reconciliation update.</returns>
        public Response Reconcile(dtoUserSession? session, dtoReconcileProgress dto)
        {
            return ExecuteAuthorized(session, new[] { "Reconciler", "Admin" }, () =>
            {
                var updated = _blProgress.ReconcileProgress(dto, session!);
                return Response.Success(updated, $"{dto.Tier} reconciliation marked '{dto.Decision}'.");
            });
        }

        /// <summary>
        /// Retrieves Member x Module completion % dashboard via 2D GROUP BY aggregation.
        /// </summary>
        /// <remarks>
        /// Called from: Dashboard report menu
        /// Process Logic:
        /// 1. Authenticates caller.
        /// 2. Calls BLProgress.GetDashboardReport().
        /// </remarks>
        /// <param name="session">Authenticated user session.</param>
        /// <returns>Response containing dashboard summary rows.</returns>
        public Response GetDashboard(dtoUserSession? session)
        {
            return ExecuteAuthorized(session, Array.Empty<string>(), () =>
            {
                var report = _blProgress.GetDashboardReport();
                return Response.Success(report, $"Generated {report.Count} Member x Module dashboard row(s).");
            });
        }
    }
}
