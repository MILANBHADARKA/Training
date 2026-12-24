// Module Name: BLProgress.cs
// Purpose: Business logic for progress CRUD, dual-tier Jr/Sr reconciliation, and dashboards.
// Description: Enforces stage order (Completed -> Jr Approved -> Sr Approved), stores Jr/Sr remarks,
//              supports soft-delete (is_active = 0), and exposes non-paged filtered reads.
// Author: Milan Bhadarka

using System;
using System.Collections.Generic;
using System.Data;
using ServiceStack.OrmLite;
using TrainingTrackerApiFramework.DB;
using TrainingTrackerApiFramework.Helpers;
using TrainingTrackerApiFramework.Models.DTO;
using TrainingTrackerApiFramework.Models.POCO;

namespace TrainingTrackerApiFramework.BL
{
    /// <summary>
    /// Manages progress CRUD, dual-tier reconciliation workflow integrity, and reporting queries.
    /// </summary>
    public class BLProgress
    {
        /// <summary>
        /// Retrieves active progress records with optional filters.
        /// </summary>
        public List<dtoProgressView> GetProgressList(int? memberId, string? status, string? search)
        {
            return DbProgress.GetProgressList(memberId, status, search);
        }

        /// <summary>
        /// Retrieves a single active progress record enforcing Trainee ownership.
        /// </summary>
        public dtoProgressView GetProgressViewById(int progressId, int callerMemberId, string callerRole)
        {
            var view = DbProgress.GetProgressViewById(progressId);
            if (view == null)
                throw new KeyNotFoundException($"Active Progress record ID {progressId} was not found.");

            if (string.Equals(callerRole, "Trainee", StringComparison.OrdinalIgnoreCase) && view.MemberId != callerMemberId)
                throw new UnauthorizedAccessException("Trainees can only view their own progress records.");

            return view;
        }

        /// <summary>
        /// Retrieves completed items awaiting Junior or Senior reconciliation.
        /// </summary>
        public List<dtoProgressView> GetPendingReconciliations() => DbProgress.GetPendingReconciliations();

        /// <summary>
        /// Retrieves 2-dimensional GROUP BY completion dashboard (Member x Module).
        /// </summary>
        public List<dtoDashboardSummary> GetDashboardReport() => DbProgress.GetDashboardMemberByModule();

        /// <summary>
        /// Manually creates (or reactivates) a progress row for a trainee and topic.
        /// </summary>
        public Progress CreateProgress(dtoCreateProgress dto)
        {
            ValidationHelper.ValidateDto(dto);

            using (var db = DbConnectionHelper.OpenOrmLiteConnection())
            using (var trans = db.OpenTransaction())
            {
                if (!db.Exists<Member>(m => m.MemberId == dto.MemberId && m.IsActive))
                    throw new KeyNotFoundException($"Active Member ID {dto.MemberId} was not found.");

                if (!db.Exists<Topic>(t => t.TopicId == dto.TopicId && t.IsActive))
                    throw new KeyNotFoundException($"Active Topic ID {dto.TopicId} was not found.");

                var existing = db.Single<Progress>(p => p.MemberId == dto.MemberId && p.TopicId == dto.TopicId);
                if (existing != null)
                {
                    if (existing.IsActive)
                        throw new InvalidOperationException($"Progress already exists for Member #{dto.MemberId} and Topic #{dto.TopicId}.");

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
                AfterSave(db, record);
                trans.Commit();
                return record;
            }
        }

        /// <summary>
        /// Updates trainee hours spent and topic status through the BL lifecycle.
        /// </summary>
        public Progress UpdateProgressStatus(int progressId, dtoProgressUpdate dto, int callerMemberId, string callerRole)
        {
            ValidateBeforePresave(dto);

            using (var db = DbConnectionHelper.OpenOrmLiteConnection())
            using (var trans = db.OpenTransaction())
            {
                Progress record = Presave(db, progressId, dto);
                ValidateBeforeSave(record, callerMemberId, callerRole);
                Save(db, record);
                AfterSave(db, record);
                trans.Commit();

                return db.SingleById<Progress>(record.ProgressId);
            }
        }

        /// <summary>
        /// Records Junior tier approval or rejection with remarks (requires Completed status).
        /// </summary>
        public Progress ReconcileJunior(int progressId, dtoReconcileDecision dto, int reconcilerMemberId)
        {
            ValidationHelper.ValidateDto(dto);

            using (var db = DbConnectionHelper.OpenOrmLiteConnection())
            using (var trans = db.OpenTransaction())
            {
                var existing = db.Single<Progress>(p => p.ProgressId == progressId && p.IsActive);
                if (existing == null)
                    throw new KeyNotFoundException($"Active Progress record ID {progressId} was not found.");

                if (!string.Equals(existing.Status, "Completed", StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException("Topic must be marked 'Completed' by trainee before Junior reconciliation.");

                existing.JrReconcile = dto.Decision;
                existing.JrReconcilerId = reconcilerMemberId;
                existing.JrRemarks = string.IsNullOrWhiteSpace(dto.Remarks) ? null : dto.Remarks!.Trim();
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
                AfterSave(db, existing);
                trans.Commit();

                return db.SingleById<Progress>(existing.ProgressId);
            }
        }

        /// <summary>
        /// Records Senior tier approval or rejection with remarks (requires Junior Approved).
        /// </summary>
        public Progress ReconcileSenior(int progressId, dtoReconcileDecision dto, int reconcilerMemberId)
        {
            ValidationHelper.ValidateDto(dto);

            using (var db = DbConnectionHelper.OpenOrmLiteConnection())
            using (var trans = db.OpenTransaction())
            {
                var existing = db.Single<Progress>(p => p.ProgressId == progressId && p.IsActive);
                if (existing == null)
                    throw new KeyNotFoundException($"Active Progress record ID {progressId} was not found.");

                if (!string.Equals(existing.Status, "Completed", StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException("Topic must be marked 'Completed' by trainee before Senior reconciliation.");

                if (!string.Equals(existing.JrReconcile, "Approved", StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException("Senior reconciliation cannot proceed until Junior reconciliation is 'Approved'.");

                existing.SrReconcile = dto.Decision;
                existing.SrReconcilerId = reconcilerMemberId;
                existing.SrRemarks = string.IsNullOrWhiteSpace(dto.Remarks) ? null : dto.Remarks!.Trim();
                existing.SrApprovedOn = string.Equals(dto.Decision, "Approved", StringComparison.OrdinalIgnoreCase)
                    ? DateTime.UtcNow
                    : null;
                existing.UpdatedAt = DateTime.UtcNow;

                Save(db, existing);
                AfterSave(db, existing);
                trans.Commit();

                return db.SingleById<Progress>(existing.ProgressId);
            }
        }

        /// <summary>
        /// Soft-deletes a progress record.
        /// </summary>
        public void DeleteProgress(int progressId)
        {
            using (var db = DbConnectionHelper.OpenOrmLiteConnection())
            {
                var record = db.SingleById<Progress>(progressId);
                if (record == null || !record.IsActive)
                    throw new KeyNotFoundException($"Active Progress record ID {progressId} was not found.");

                record.IsActive = false;
                record.UpdatedAt = DateTime.UtcNow;
                db.Update(record);
            }
        }

        /// <summary>
        /// Stage 1: Validates dtoProgressUpdate DataAnnotations.
        /// </summary>
        public void ValidateBeforePresave(dtoProgressUpdate dto) => ValidationHelper.ValidateDto(dto);

        /// <summary>
        /// Stage 2: Loads active Progress POCO and applies trainee status edits.
        /// </summary>
        public Progress Presave(IDbConnection db, int progressId, dtoProgressUpdate dto)
        {
            var record = db.Single<Progress>(p => p.ProgressId == progressId && p.IsActive);
            if (record == null)
                throw new KeyNotFoundException($"Active Progress record ID {progressId} was not found.");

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
        /// Stage 3: Verifies caller ownership before update.
        /// </summary>
        public void ValidateBeforeSave(Progress record, int callerMemberId, string callerRole)
        {
            if (string.Equals(callerRole, "Trainee", StringComparison.OrdinalIgnoreCase) && record.MemberId != callerMemberId)
                throw new UnauthorizedAccessException("Trainees can only update their own progress records.");
        }

        /// <summary>
        /// Stage 4: Executes OrmLite update inside transaction.
        /// </summary>
        public void Save(IDbConnection db, Progress record) => db.Update(record);

        /// <summary>
        /// Stage 5: Post-save hook invalidating cached dashboard summaries if applicable.
        /// </summary>
        public void AfterSave(IDbConnection db, Progress record) => CacheHelper.InvalidateByPrefix("progress_dashboard");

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
