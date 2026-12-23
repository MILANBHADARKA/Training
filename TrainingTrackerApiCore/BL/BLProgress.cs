// Module Name: BLProgress.cs
// Purpose: DI-ready business logic for progress logging, Jr/Sr reconciliation, and dashboards.
// Description: Records metrics via ApiMetrics, logs structured events via ILogger, enforces
//              stage ordering (Completed -> Jr Approved -> Sr), and delegates SQL reads to DbProgress.
// Author: Milan Bhadarka

using System.Data;
using ServiceStack.OrmLite;
using TrainingTrackerApiCore.DB;
using TrainingTrackerApiCore.Helpers;
using TrainingTrackerApiCore.Models.DTO;
using TrainingTrackerApiCore.Models.POCO;

namespace TrainingTrackerApiCore.BL
{
    /// <summary>
    /// Manages topic progress updates, reconciliation rules, and completion analytics (Scoped DI).
    /// </summary>
    public class BLProgress
    {
        private readonly DbConnectionHelper _connHelper;
        private readonly DbProgress _dbProgress;
        private readonly ValidationHelper _validator;
        private readonly ApiMetrics _metrics;
        private readonly ILogger<BLProgress> _logger;

        /// <summary>
        /// Initializes BLProgress with DI-managed database, query helper, validator, metrics, and logger.
        /// </summary>
        /// <param name="connHelper">Connection factory for OrmLite access.</param>
        /// <param name="dbProgress">Async SQL helper for paging, pending queues, and 2D dashboards.</param>
        /// <param name="validator">DataAnnotations DTO validator.</param>
        /// <param name="metrics">Application metrics recorder.</param>
        /// <param name="logger">Structured logger for progress events.</param>
        public BLProgress(
            DbConnectionHelper connHelper,
            DbProgress dbProgress,
            ValidationHelper validator,
            ApiMetrics metrics,
            ILogger<BLProgress> logger)
        {
            _connHelper = connHelper;
            _dbProgress = dbProgress;
            _validator = validator;
            _metrics = metrics;
            _logger = logger;
        }

        /// <summary>
        /// Retrieves server-side paged, filtered, and sorted progress records.
        /// </summary>
        /// <remarks>
        /// Called from: CLProgressController.GetPaged()
        /// Process Logic:
        /// 1. Delegates parameterized JOIN + LIMIT/OFFSET query to DbProgress.GetPagedProgressAsync().
        /// </remarks>
        /// <param name="page">1-based page number.</param>
        /// <param name="pageSize">Records per page.</param>
        /// <param name="memberId">Optional member filter (forced to caller ID for Trainees).</param>
        /// <param name="status">Optional progress status filter.</param>
        /// <param name="search">Optional text search across member, module, or topic.</param>
        /// <param name="sortBy">Sort key.</param>
        /// <param name="sortDesc">Sort descending flag.</param>
        /// <returns>Paged progress result DTO.</returns>
        public Task<dtoPagedResult<dtoProgressView>> GetPagedProgressAsync(
            int page,
            int pageSize,
            int? memberId,
            string? status,
            string? search,
            string? sortBy,
            bool sortDesc)
        {
            return _dbProgress.GetPagedProgressAsync(page, pageSize, memberId, status, search, sortBy, sortDesc);
        }

        /// <summary>
        /// Retrieves completed topic rows awaiting Junior or Senior reconciliation.
        /// </summary>
        /// <remarks>
        /// Called from: CLProgressController.GetPending()
        /// </remarks>
        /// <returns>List of pending reconciliation items.</returns>
        public Task<List<dtoProgressView>> GetPendingReconciliationsAsync() => _dbProgress.GetPendingReconciliationsAsync();

        /// <summary>
        /// Retrieves 2-dimensional GROUP BY completion dashboard (Member x Module).
        /// </summary>
        /// <remarks>
        /// Called from: CLProgressController.GetDashboard()
        /// </remarks>
        /// <returns>List of dtoDashboardSummary entries.</returns>
        public Task<List<dtoDashboardSummary>> GetDashboardReportAsync() => _dbProgress.GetDashboardMemberByModuleAsync();

        /// <summary>
        /// Updates trainee hours spent and topic status through the transactional 6-stage BL lifecycle.
        /// </summary>
        /// <remarks>
        /// Called from: CLProgressController.UpdateStatus()
        /// Process Logic:
        /// 1. ValidateBeforePresave(dto)
        /// 2. Presave(db, progressId, dto) -> loads POCO and resets reconciliation flags
        /// 3. ValidateBeforeSave(record, callerMemberId, callerRole) -> enforces Trainee ownership
        /// 4. Save(db, record) -> updates MySQL (triggers trg_progress_completed)
        /// 5. AfterSave(record, summary) -> logs structured event
        /// </remarks>
        /// <param name="progressId">Target progress record ID.</param>
        /// <param name="dto">Hours spent and status payload.</param>
        /// <param name="callerMemberId">Authenticated caller member ID.</param>
        /// <param name="callerRole">Authenticated caller role name.</param>
        /// <returns>Updated Progress POCO reloaded from database.</returns>
        public Progress UpdateProgressStatus(int progressId, dtoProgressUpdate dto, int callerMemberId, string callerRole)
        {
            ValidateBeforePresave(dto);

            using var db = _connHelper.OpenOrmLiteConnection();
            using var trans = db.OpenTransaction();
            Progress record = Presave(db, progressId, dto);
            ValidateBeforeSave(record, callerMemberId, callerRole);
            Save(db, record);
            AfterSave(record, $"Progress updated to {record.Status}");
            trans.Commit();

            return db.SingleById<Progress>(record.ProgressId);
        }

        /// <summary>
        /// Records Junior or Senior reconciliation approval/rejection enforcing Completed -&gt; Jr -&gt; Sr order.
        /// </summary>
        /// <remarks>
        /// Called from: CLProgressController.Reconcile()
        /// Process Logic:
        /// 1. ValidateBeforePresave(dto)
        /// 2. Loads existing Progress record (throws 404 if missing)
        /// 3. ValidateBeforeSaveReconcile(existing, dto) -> enforces strict stage order (409 on violation)
        /// 4. Presave(existing, dto, reconcilerMemberId) -> applies tier decision and cascades reset
        /// 5. Save(db, updated), records reconciliation metric, and logs AfterSave event
        /// </remarks>
        /// <param name="progressId">Target progress record ID.</param>
        /// <param name="dto">Reconciliation tier and decision payload.</param>
        /// <param name="reconcilerMemberId">Authenticated reconciler member ID.</param>
        /// <returns>Updated Progress POCO reloaded from database.</returns>
        public Progress Reconcile(int progressId, dtoReconcileProgress dto, int reconcilerMemberId)
        {
            ValidateBeforePresave(dto);

            using var db = _connHelper.OpenOrmLiteConnection();
            using var trans = db.OpenTransaction();
            var existing = db.SingleById<Progress>(progressId)
                ?? throw new KeyNotFoundException($"Progress record ID {progressId} was not found.");

            ValidateBeforeSaveReconcile(existing, dto);
            Progress updated = Presave(existing, dto, reconcilerMemberId);
            Save(db, updated);
            _metrics.RecordReconciliation(dto.Tier, dto.Decision);
            AfterSave(updated, $"{dto.Tier} reconciliation marked {dto.Decision}");
            trans.Commit();

            return db.SingleById<Progress>(updated.ProgressId);
        }

        /// <summary>
        /// Stage 1 (Progress Update): Validates dtoProgressUpdate DataAnnotations.
        /// </summary>
        /// <remarks>
        /// Called from: BLProgress.UpdateProgressStatus()
        /// </remarks>
        /// <param name="dto">Progress update DTO to validate.</param>
        public void ValidateBeforePresave(dtoProgressUpdate dto) => _validator.ValidateOrThrow(dto);

        /// <summary>
        /// Stage 1 (Reconcile): Validates dtoReconcileProgress DataAnnotations.
        /// </summary>
        /// <remarks>
        /// Called from: BLProgress.Reconcile()
        /// </remarks>
        /// <param name="dto">Reconciliation DTO to validate.</param>
        public void ValidateBeforePresave(dtoReconcileProgress dto) => _validator.ValidateOrThrow(dto);

        /// <summary>
        /// Stage 2 (Progress Update): Loads Progress POCO and applies hours, status, and reconciliation resets.
        /// </summary>
        /// <remarks>
        /// Called from: BLProgress.UpdateProgressStatus()
        /// Process Logic:
        /// 1. Fetches existing Progress row (404 if missing).
        /// 2. Updates HoursSpent, Status, and CompletedOn.
        /// 3. Resets Jr/Sr reconciliation state to Pending on status change.
        /// </remarks>
        /// <param name="db">Active OrmLite transactional connection.</param>
        /// <param name="progressId">Target progress record ID.</param>
        /// <param name="dto">Validated update payload.</param>
        /// <returns>Modified Progress POCO ready to save.</returns>
        public Progress Presave(IDbConnection db, int progressId, dtoProgressUpdate dto)
        {
            var record = db.SingleById<Progress>(progressId)
                ?? throw new KeyNotFoundException($"Progress record ID {progressId} was not found.");

            record.HoursSpent = dto.HoursSpent;
            record.Status = dto.Status;
            record.CompletedOn = string.Equals(dto.Status, "Completed", StringComparison.OrdinalIgnoreCase)
                ? DateTime.Today
                : null;
            record.JrReconcile = "Pending";
            record.JrReconcilerId = null;
            record.JrApprovedOn = null;
            record.SrReconcile = "Pending";
            record.SrReconcilerId = null;
            record.SrApprovedOn = null;
            record.UpdatedAt = DateTime.UtcNow;
            return record;
        }

        /// <summary>
        /// Stage 2 (Reconcile): Applies Junior or Senior reconciliation decision and timestamps.
        /// </summary>
        /// <remarks>
        /// Called from: BLProgress.Reconcile()
        /// Process Logic:
        /// 1. If Junior tier is non-Approved, automatically resets Senior tier to Pending.
        /// 2. Sets reconciler ID and UTC approval timestamp when Approved.
        /// </remarks>
        /// <param name="record">Existing Progress POCO.</param>
        /// <param name="dto">Validated reconciliation DTO.</param>
        /// <param name="reconcilerMemberId">Authenticated reconciler ID.</param>
        /// <returns>Modified Progress POCO ready to save.</returns>
        public Progress Presave(Progress record, dtoReconcileProgress dto, int reconcilerMemberId)
        {
            if (string.Equals(dto.Tier, "Junior", StringComparison.OrdinalIgnoreCase))
            {
                record.JrReconcile = dto.Decision;
                record.JrReconcilerId = reconcilerMemberId;
                record.JrApprovedOn = string.Equals(dto.Decision, "Approved", StringComparison.OrdinalIgnoreCase)
                    ? DateTime.UtcNow
                    : null;

                if (!string.Equals(dto.Decision, "Approved", StringComparison.OrdinalIgnoreCase))
                {
                    record.SrReconcile = "Pending";
                    record.SrReconcilerId = null;
                    record.SrApprovedOn = null;
                }
            }
            else
            {
                record.SrReconcile = dto.Decision;
                record.SrReconcilerId = reconcilerMemberId;
                record.SrApprovedOn = string.Equals(dto.Decision, "Approved", StringComparison.OrdinalIgnoreCase)
                    ? DateTime.UtcNow
                    : null;
            }

            record.UpdatedAt = DateTime.UtcNow;
            return record;
        }

        /// <summary>
        /// Stage 3 (Progress Update): Enforces that Trainees can only edit their own progress records.
        /// </summary>
        /// <remarks>
        /// Called from: BLProgress.UpdateProgressStatus()
        /// </remarks>
        /// <param name="record">Target Progress POCO.</param>
        /// <param name="callerMemberId">Authenticated caller member ID.</param>
        /// <param name="callerRole">Authenticated caller role name.</param>
        public void ValidateBeforeSave(Progress record, int callerMemberId, string callerRole)
        {
            if (string.Equals(callerRole, "Trainee", StringComparison.OrdinalIgnoreCase) && record.MemberId != callerMemberId)
            {
                throw new UnauthorizedAccessException("Trainees can only update their own progress records.");
            }
        }

        /// <summary>
        /// Stage 3 (Reconcile): Enforces strict stage order (Completed -&gt; Junior Approved -&gt; Senior).
        /// </summary>
        /// <remarks>
        /// Called from: BLProgress.Reconcile()
        /// Process Logic:
        /// 1. Rejects reconciliation when topic Status is not 'Completed'.
        /// 2. Rejects Senior reconciliation when JrReconcile is not 'Approved'.
        /// </remarks>
        /// <param name="existing">Current database Progress POCO.</param>
        /// <param name="dto">Requested reconciliation payload.</param>
        public void ValidateBeforeSaveReconcile(Progress existing, dtoReconcileProgress dto)
        {
            if (!string.Equals(existing.Status, "Completed", StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("Topic must be marked 'Completed' by trainee before reconciliation.");
            }

            if (string.Equals(dto.Tier, "Senior", StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(existing.JrReconcile, "Approved", StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("Senior reconciliation cannot proceed until Junior reconciliation is 'Approved'.");
            }
        }

        /// <summary>
        /// Stage 4: Persists updated Progress record inside the active transaction.
        /// </summary>
        /// <remarks>
        /// Called from: BLProgress.UpdateProgressStatus(), BLProgress.Reconcile()
        /// </remarks>
        /// <param name="db">Active OrmLite transactional connection.</param>
        /// <param name="record">Progress POCO to update.</param>
        public void Save(IDbConnection db, Progress record) => db.Update(record);

        /// <summary>
        /// Stage 5: Writes a structured log message summarizing the completed progress mutation.
        /// </summary>
        /// <remarks>
        /// Called from: BLProgress.UpdateProgressStatus(), BLProgress.Reconcile()
        /// </remarks>
        /// <param name="record">Saved Progress POCO.</param>
        /// <param name="actionSummary">Human-readable description of the change.</param>
        public void AfterSave(Progress record, string actionSummary)
        {
            _logger.LogInformation("Progress {ProgressId}: {Summary}", record.ProgressId, actionSummary);
        }
    }
}
