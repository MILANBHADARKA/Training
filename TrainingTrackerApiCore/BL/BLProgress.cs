// Module Name: BLProgress.cs
// Purpose: DI-ready business logic for progress CRUD, dual-tier Jr/Sr reconciliation, and sync.
// Description: Enforces strict separation of duties (Completed -> Jr Approved -> Sr Approved),
//              captures Jr/Sr remarks, supports soft-delete, logs structured events, and records metrics.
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
    /// Manages topic progress CRUD, dual-tier reconciliation, queues, and batch syncing (Scoped DI).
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
        /// <param name="dbProgress">Async SQL helper for progress queries, queues, and 2D dashboards.</param>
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
        /// Retrieves active progress records with optional memberId, status, and text search filters.
        /// </summary>
        /// <remarks>
        /// Called from: CLProgressController.GetAll()
        /// </remarks>
        /// <param name="memberId">Optional member filter (forced to caller ID for Trainees).</param>
        /// <param name="status">Optional status filter.</param>
        /// <param name="search">Optional text search filter.</param>
        /// <returns>List of dtoProgressView records.</returns>
        public Task<List<dtoProgressView>> GetProgressListAsync(
            int? memberId,
            string? status,
            string? search)
        {
            return _dbProgress.GetProgressListAsync(memberId, status, search);
        }

        /// <summary>
        /// Retrieves a single active joined progress record, enforcing Trainee ownership.
        /// </summary>
        /// <remarks>
        /// Called from: CLProgressController.GetById()
        /// </remarks>
        /// <param name="progressId">Progress record ID.</param>
        /// <param name="callerMemberId">Authenticated caller member ID.</param>
        /// <param name="callerRole">Authenticated caller role name.</param>
        /// <returns>Joined dtoProgressView record.</returns>
        public async Task<dtoProgressView> GetProgressViewByIdAsync(int progressId, int callerMemberId, string callerRole)
        {
            var view = await _dbProgress.GetProgressViewByIdAsync(progressId)
                ?? throw new KeyNotFoundException($"Active Progress record ID {progressId} was not found.");

            if (string.Equals(callerRole, "Trainee", StringComparison.OrdinalIgnoreCase) && view.MemberId != callerMemberId)
            {
                throw new UnauthorizedAccessException("Trainees can only view their own progress records.");
            }

            return view;
        }

        /// <summary>
        /// Retrieves completed topic rows awaiting Junior or Senior reconciliation.
        /// </summary>
        /// <returns>List of pending reconciliation items.</returns>
        public Task<List<dtoProgressView>> GetPendingReconciliationsAsync() => _dbProgress.GetPendingReconciliationsAsync();

        /// <summary>
        /// Retrieves items waiting for Junior reconciliation approval.
        /// </summary>
        /// <returns>List of Junior pending items.</returns>
        public Task<List<dtoProgressView>> GetJuniorPendingAsync() => _dbProgress.GetJuniorPendingAsync();

        /// <summary>
        /// Retrieves Junior reconciliation history (scoped to caller unless Admin requests all).
        /// </summary>
        /// <param name="reconcilerId">Optional Junior reconciler ID filter.</param>
        /// <returns>List of reviewed Junior items.</returns>
        public Task<List<dtoProgressView>> GetJuniorHistoryAsync(int? reconcilerId) => _dbProgress.GetJuniorHistoryAsync(reconcilerId);

        /// <summary>
        /// Retrieves Junior-approved items waiting for Senior reconciliation approval.
        /// </summary>
        /// <returns>List of Senior pending items.</returns>
        public Task<List<dtoProgressView>> GetSeniorPendingAsync() => _dbProgress.GetSeniorPendingAsync();

        /// <summary>
        /// Retrieves Senior reconciliation history (scoped to caller unless Admin requests all).
        /// </summary>
        /// <param name="reconcilerId">Optional Senior reconciler ID filter.</param>
        /// <returns>List of reviewed Senior items.</returns>
        public Task<List<dtoProgressView>> GetSeniorHistoryAsync(int? reconcilerId) => _dbProgress.GetSeniorHistoryAsync(reconcilerId);

        /// <summary>
        /// Retrieves 2-dimensional GROUP BY completion dashboard (Member x Module).
        /// </summary>
        /// <returns>List of dtoDashboardSummary entries.</returns>
        public Task<List<dtoDashboardSummary>> GetDashboardReportAsync() => _dbProgress.GetDashboardMemberByModuleAsync();

        /// <summary>
        /// Manually creates a progress record for a trainee and topic (Admin/Reconciler).
        /// </summary>
        /// <remarks>
        /// Called from: CLProgressController.CreateProgress()
        /// </remarks>
        /// <param name="dto">Progress creation DTO.</param>
        /// <returns>Created Progress POCO.</returns>
        public Progress CreateProgress(dtoCreateProgress dto)
        {
            _validator.ValidateOrThrow(dto);

            using var db = _connHelper.OpenOrmLiteConnection();
            using var trans = db.OpenTransaction();

            if (!db.Exists<Member>(m => m.MemberId == dto.MemberId && m.IsActive))
                throw new KeyNotFoundException($"Active Member ID {dto.MemberId} was not found.");

            if (!db.Exists<Topic>(t => t.TopicId == dto.TopicId && t.IsActive))
                throw new KeyNotFoundException($"Active Topic ID {dto.TopicId} was not found.");

            var existing = db.Single<Progress>(p => p.MemberId == dto.MemberId && p.TopicId == dto.TopicId);
            if (existing != null)
            {
                if (existing.IsActive)
                    throw new InvalidOperationException($"Progress already exists for Member #{dto.MemberId} and Topic #{dto.TopicId}.");

                // Reactivate soft-deleted row cleanly while resetting reconciliations
                existing.IsActive = true;
                existing.HoursSpent = dto.HoursSpent;
                existing.Status = dto.Status;
                existing.CompletedOn = string.Equals(dto.Status, "Completed", StringComparison.OrdinalIgnoreCase) ? DateTime.Today : null;
                ResetReconciliationFields(existing);
                existing.UpdatedAt = DateTime.UtcNow;
                db.Update(existing);
                trans.Commit();
                return db.SingleById<Progress>(existing.ProgressId);
            }

            var record = new Progress
            {
                MemberId = dto.MemberId,
                TopicId = dto.TopicId,
                HoursSpent = dto.HoursSpent,
                Status = dto.Status,
                CompletedOn = string.Equals(dto.Status, "Completed", StringComparison.OrdinalIgnoreCase) ? DateTime.Today : null,
                JrReconcile = "Pending",
                SrReconcile = "Pending",
                IsActive = true,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };
            record.ProgressId = (int)db.Insert(record, selectIdentity: true);
            AfterSave(record, "Progress row created by staff");
            trans.Commit();
            return record;
        }

        /// <summary>
        /// Updates trainee hours spent and topic status through the transactional 6-stage BL lifecycle.
        /// </summary>
        /// <remarks>
        /// Called from: CLProgressController.UpdateStatus(), CLProgressController.UpdateByStaff()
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
        /// Records Junior tier approval or rejection with remarks (requires Completed status).
        /// </summary>
        /// <remarks>
        /// Called from: CLProgressController.ReconcileJunior()
        /// </remarks>
        /// <param name="progressId">Target progress record ID.</param>
        /// <param name="dto">Decision and optional remarks DTO.</param>
        /// <param name="reconcilerMemberId">Authenticated JrReconciler or Admin member ID.</param>
        /// <returns>Updated Progress POCO reloaded from database.</returns>
        public Progress ReconcileJunior(int progressId, dtoReconcileDecision dto, int reconcilerMemberId)
        {
            _validator.ValidateOrThrow(dto);

            using var db = _connHelper.OpenOrmLiteConnection();
            using var trans = db.OpenTransaction();
            var existing = db.Single<Progress>(p => p.ProgressId == progressId && p.IsActive)
                ?? throw new KeyNotFoundException($"Active Progress record ID {progressId} was not found.");

            if (!string.Equals(existing.Status, "Completed", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Topic must be marked 'Completed' by trainee before Junior reconciliation.");

            existing.JrReconcile = dto.Decision;
            existing.JrReconcilerId = reconcilerMemberId;
            existing.JrRemarks = string.IsNullOrWhiteSpace(dto.Remarks) ? null : dto.Remarks.Trim();
            existing.JrApprovedOn = string.Equals(dto.Decision, "Approved", StringComparison.OrdinalIgnoreCase)
                ? DateTime.UtcNow
                : null;

            if (!string.Equals(dto.Decision, "Approved", StringComparison.OrdinalIgnoreCase))
            {
                existing.SrReconcile = "Pending";
                existing.SrReconcilerId = null;
                existing.SrApprovedOn = null;
                existing.SrRemarks = null;
            }

            existing.UpdatedAt = DateTime.UtcNow;
            Save(db, existing);
            _metrics.RecordReconciliation("Junior", dto.Decision);
            AfterSave(existing, $"Junior reconciliation marked {dto.Decision}");
            trans.Commit();

            return db.SingleById<Progress>(existing.ProgressId);
        }

        /// <summary>
        /// Records Senior tier approval or rejection with remarks (requires Junior Approved).
        /// </summary>
        /// <remarks>
        /// Called from: CLProgressController.ReconcileSenior()
        /// </remarks>
        /// <param name="progressId">Target progress record ID.</param>
        /// <param name="dto">Decision and optional remarks DTO.</param>
        /// <param name="reconcilerMemberId">Authenticated SrReconciler or Admin member ID.</param>
        /// <returns>Updated Progress POCO reloaded from database.</returns>
        public Progress ReconcileSenior(int progressId, dtoReconcileDecision dto, int reconcilerMemberId)
        {
            _validator.ValidateOrThrow(dto);

            using var db = _connHelper.OpenOrmLiteConnection();
            using var trans = db.OpenTransaction();
            var existing = db.Single<Progress>(p => p.ProgressId == progressId && p.IsActive)
                ?? throw new KeyNotFoundException($"Active Progress record ID {progressId} was not found.");

            if (!string.Equals(existing.Status, "Completed", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Topic must be marked 'Completed' by trainee before Senior reconciliation.");

            if (!string.Equals(existing.JrReconcile, "Approved", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Senior reconciliation cannot proceed until Junior reconciliation is 'Approved'.");

            existing.SrReconcile = dto.Decision;
            existing.SrReconcilerId = reconcilerMemberId;
            existing.SrRemarks = string.IsNullOrWhiteSpace(dto.Remarks) ? null : dto.Remarks.Trim();
            existing.SrApprovedOn = string.Equals(dto.Decision, "Approved", StringComparison.OrdinalIgnoreCase)
                ? DateTime.UtcNow
                : null;
            existing.UpdatedAt = DateTime.UtcNow;

            Save(db, existing);
            _metrics.RecordReconciliation("Senior", dto.Decision);
            AfterSave(existing, $"Senior reconciliation marked {dto.Decision}");
            trans.Commit();

            return db.SingleById<Progress>(existing.ProgressId);
        }

        /// <summary>
        /// Soft-deletes a progress record (Admin/Reconciler).
        /// </summary>
        /// <remarks>
        /// Called from: CLProgressController.Delete()
        /// </remarks>
        /// <param name="progressId">Target progress record ID.</param>
        public void DeleteProgress(int progressId)
        {
            using var db = _connHelper.OpenOrmLiteConnection();
            var record = db.SingleById<Progress>(progressId);
            if (record == null || !record.IsActive)
                throw new KeyNotFoundException($"Active Progress record ID {progressId} was not found.");

            record.IsActive = false;
            record.UpdatedAt = DateTime.UtcNow;
            db.Update(record);
            AfterSave(record, "Progress soft-deleted");
        }

        /// <summary>
        /// Admin utility ensuring every active Trainee in a batch has Progress rows for all assigned topics.
        /// </summary>
        /// <remarks>
        /// Called from: CLProgressController.SyncBatch()
        /// </remarks>
        /// <param name="batchId">Target batch ID.</param>
        /// <returns>Number of newly inserted Progress rows.</returns>
        public int SyncBatchProgress(int batchId)
        {
            using var db = _connHelper.OpenOrmLiteConnection();
            using var trans = db.OpenTransaction();

            if (!db.Exists<Batch>(b => b.BatchId == batchId && b.IsActive))
                throw new KeyNotFoundException($"Active Batch ID {batchId} was not found.");

            var traineeRole = db.Single<Role>(r => r.RoleName == "Trainee");
            if (traineeRole == null) return 0;

            var trainees = db.Select<Member>(m => m.IsActive && m.RoleId == traineeRole.RoleId && m.BatchId == batchId);
            var moduleIds = db.Select<BatchModule>(bm => bm.BatchId == batchId).Select(bm => bm.ModuleId).ToList();
            if (trainees.Count == 0 || moduleIds.Count == 0) return 0;

            var topics = db.Select<Topic>(t => t.IsActive && Sql.In(t.ModuleId, moduleIds));
            int inserted = 0;

            foreach (var trainee in trainees)
            {
                foreach (var topic in topics)
                {
                    if (!db.Exists<Progress>(p => p.MemberId == trainee.MemberId && p.TopicId == topic.TopicId))
                    {
                        db.Insert(new Progress
                        {
                            MemberId = trainee.MemberId,
                            TopicId = topic.TopicId,
                            HoursSpent = 0.00m,
                            Status = "Not Started",
                            JrReconcile = "Pending",
                            SrReconcile = "Pending",
                            IsActive = true
                        });
                        inserted++;
                    }
                }
            }

            trans.Commit();
            _logger.LogInformation("Batch {BatchId} sync inserted {InsertedCount} missing Progress row(s).", batchId, inserted);
            return inserted;
        }

        /// <summary>
        /// Stage 1: Validates dtoProgressUpdate DataAnnotations.
        /// </summary>
        /// <param name="dto">Progress update DTO to validate.</param>
        public void ValidateBeforePresave(dtoProgressUpdate dto) => _validator.ValidateOrThrow(dto);

        /// <summary>
        /// Stage 2: Loads active Progress POCO and applies hours, status, and reconciliation resets.
        /// </summary>
        /// <param name="db">Active OrmLite connection.</param>
        /// <param name="progressId">Target progress record ID.</param>
        /// <param name="dto">Validated update payload.</param>
        /// <returns>Modified Progress POCO ready to save.</returns>
        public Progress Presave(IDbConnection db, int progressId, dtoProgressUpdate dto)
        {
            var record = db.Single<Progress>(p => p.ProgressId == progressId && p.IsActive)
                ?? throw new KeyNotFoundException($"Active Progress record ID {progressId} was not found.");

            record.HoursSpent = dto.HoursSpent;
            record.Status = dto.Status;
            record.CompletedOn = string.Equals(dto.Status, "Completed", StringComparison.OrdinalIgnoreCase)
                ? DateTime.Today
                : null;
            ResetReconciliationFields(record);
            record.UpdatedAt = DateTime.UtcNow;
            return record;
        }

        /// <summary>
        /// Stage 3: Enforces that Trainees can only edit their own progress records.
        /// </summary>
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
        /// Stage 4: Persists updated Progress record inside the active transaction.
        /// </summary>
        /// <param name="db">Active OrmLite connection.</param>
        /// <param name="record">Progress POCO to update.</param>
        public void Save(IDbConnection db, Progress record) => db.Update(record);

        /// <summary>
        /// Stage 5: Writes a structured log message summarizing the completed progress mutation.
        /// </summary>
        /// <param name="record">Saved Progress POCO.</param>
        /// <param name="actionSummary">Human-readable description of the change.</param>
        public void AfterSave(Progress record, string actionSummary)
        {
            _logger.LogInformation("Progress {ProgressId}: {Summary}", record.ProgressId, actionSummary);
        }

        /// <summary>
        /// Resets both Junior and Senior reconciliation fields and remarks back to Pending.
        /// </summary>
        /// <param name="record">Target Progress POCO.</param>
        private static void ResetReconciliationFields(Progress record)
        {
            record.JrReconcile = "Pending";
            record.JrReconcilerId = null;
            record.JrApprovedOn = null;
            record.JrRemarks = null;
            record.SrReconcile = "Pending";
            record.SrReconcilerId = null;
            record.SrApprovedOn = null;
            record.SrRemarks = null;
        }
    }
}
