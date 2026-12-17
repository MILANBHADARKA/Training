// Module Name: BLProgress.cs
// Purpose: Business logic for trainee progress logging, Jr/Sr reconciliation order, and analytics.
// Description: Enforces stage order (Completed -> Junior Approved -> Senior), record ownership,
//              transactional updates, server-side paged queries, and 2D GROUP BY dashboard reports.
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
    /// Manages progress logging, reconciliation workflow integrity, and reporting queries.
    /// </summary>
    public class BLProgress
    {
        /// <summary>
        /// Retrieves server-side paged, filtered, and sorted progress records.
        /// </summary>
        public dtoPagedResult<dtoProgressView> GetPagedProgress(
            int page,
            int pageSize,
            int? memberId,
            string? status,
            string? search,
            string? sortBy,
            bool sortDesc)
        {
            return DbProgress.GetPagedProgress(page, pageSize, memberId, status, search, sortBy, sortDesc);
        }

        /// <summary>
        /// Retrieves completed items awaiting Junior or Senior reconciliation.
        /// </summary>
        public List<dtoProgressView> GetPendingReconciliations()
        {
            return DbProgress.GetPendingReconciliations();
        }

        /// <summary>
        /// Retrieves 2-dimensional GROUP BY completion dashboard (Member x Module).
        /// </summary>
        public List<dtoDashboardSummary> GetDashboardReport()
        {
            return DbProgress.GetDashboardMemberByModule();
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
        /// Records Junior or Senior reconciliation approval/rejection enforcing strict stage order.
        /// </summary>
        public Progress Reconcile(int progressId, dtoReconcileProgress dto, int reconcilerMemberId)
        {
            ValidateBeforePresave(dto);

            using (var db = DbConnectionHelper.OpenOrmLiteConnection())
            using (var trans = db.OpenTransaction())
            {
                var existing = db.SingleById<Progress>(progressId);
                if (existing == null)
                {
                    throw new KeyNotFoundException($"Progress record ID {progressId} was not found.");
                }

                ValidateBeforeSaveReconcile(existing, dto);
                Progress updated = Presave(existing, dto, reconcilerMemberId);
                Save(db, updated);
                AfterSave(db, updated);
                trans.Commit();

                return db.SingleById<Progress>(updated.ProgressId);
            }
        }

        /// <summary>
        /// Stage 1 (Progress Update): Validates dtoProgressUpdate DataAnnotations.
        /// </summary>
        public void ValidateBeforePresave(dtoProgressUpdate dto)
        {
            ValidationHelper.ValidateDto(dto);
        }

        /// <summary>
        /// Stage 1 (Reconcile): Validates dtoReconcileProgress DataAnnotations.
        /// </summary>
        public void ValidateBeforePresave(dtoReconcileProgress dto)
        {
            ValidationHelper.ValidateDto(dto);
        }

        /// <summary>
        /// Stage 2 (Progress Update): Loads Progress POCO and applies trainee status edits.
        /// </summary>
        public Progress Presave(IDbConnection db, int progressId, dtoProgressUpdate dto)
        {
            var record = db.SingleById<Progress>(progressId);
            if (record == null)
            {
                throw new KeyNotFoundException($"Progress record ID {progressId} was not found.");
            }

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
        /// Stage 2 (Reconcile): Applies Junior or Senior review fields onto Progress POCO.
        /// </summary>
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
        /// Stage 3 (Progress Update): Verifies caller ownership before update.
        /// </summary>
        public void ValidateBeforeSave(Progress record, int callerMemberId, string callerRole)
        {
            if (string.Equals(callerRole, "Trainee", StringComparison.OrdinalIgnoreCase) && record.MemberId != callerMemberId)
            {
                throw new UnauthorizedAccessException("Trainees can only update their own progress records.");
            }
        }

        /// <summary>
        /// Stage 3 (Reconcile): Enforces Completed -> Junior Approved -> Senior workflow order.
        /// </summary>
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
        /// Stage 4: Executes OrmLite update inside transaction.
        /// </summary>
        public void Save(IDbConnection db, Progress record)
        {
            db.Update(record);
        }

        /// <summary>
        /// Stage 5: Post-save hook invalidating cached dashboard summaries if applicable.
        /// </summary>
        public void AfterSave(IDbConnection db, Progress record)
        {
            CacheHelper.InvalidateByPrefix("progress_dashboard");
        }
    }
}
