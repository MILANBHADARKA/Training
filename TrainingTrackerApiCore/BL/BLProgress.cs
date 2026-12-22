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

        public Task<List<dtoProgressView>> GetPendingReconciliationsAsync() => _dbProgress.GetPendingReconciliationsAsync();
        public Task<List<dtoDashboardSummary>> GetDashboardReportAsync() => _dbProgress.GetDashboardMemberByModuleAsync();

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

        public void ValidateBeforePresave(dtoProgressUpdate dto) => _validator.ValidateOrThrow(dto);
        public void ValidateBeforePresave(dtoReconcileProgress dto) => _validator.ValidateOrThrow(dto);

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

        public void ValidateBeforeSave(Progress record, int callerMemberId, string callerRole)
        {
            if (string.Equals(callerRole, "Trainee", StringComparison.OrdinalIgnoreCase) && record.MemberId != callerMemberId)
            {
                throw new UnauthorizedAccessException("Trainees can only update their own progress records.");
            }
        }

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

        public void Save(IDbConnection db, Progress record) => db.Update(record);

        public void AfterSave(Progress record, string actionSummary)
        {
            _logger.LogInformation("Progress {ProgressId}: {Summary}", record.ProgressId, actionSummary);
        }
    }
}
