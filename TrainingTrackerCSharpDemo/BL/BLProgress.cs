// Module Name: BLProgress.cs
// Purpose: Business logic for trainee progress tracking and Jr/Sr reconciliation workflow.
// Description: Enforces stage order (Completed -> Junior Approved -> Senior Approved),
//              ownership validation, transactional updates, and 2D dashboard aggregation calls.
// Author: Milan Bhadarka

using System;
using System.Collections.Generic;
using System.Data;
using ServiceStack.OrmLite;
using TrainingTrackerCSharpDemo.DB;
using TrainingTrackerCSharpDemo.Helpers;
using TrainingTrackerCSharpDemo.Models.DTO;
using TrainingTrackerCSharpDemo.Models.POCO;

namespace TrainingTrackerCSharpDemo.BL
{
    /// <summary>
    /// Manages progress logging, multi-tier reconciliation rules, and completion dashboards.
    /// </summary>
    public class BLProgress
    {
        /// <summary>
        /// Retrieves joined progress records for a trainee or across all trainees.
        /// </summary>
        /// <remarks>
        /// Called from: CLProgressController.GetProgress()
        /// Process Logic:
        /// 1. Delegates multi-table JOIN query to DbProgress.GetProgressDetails().
        /// </remarks>
        /// <param name="memberId">Optional member filter.</param>
        /// <returns>List of dtoProgressView records.</returns>
        public List<dtoProgressView> GetProgressList(int? memberId = null)
        {
            return DbProgress.GetProgressDetails(memberId);
        }

        /// <summary>
        /// Retrieves completed records awaiting Junior or Senior reconciliation.
        /// </summary>
        /// <remarks>
        /// Called from: CLProgressController.GetPendingReconciliations()
        /// Process Logic:
        /// 1. Queries DbProgress.GetPendingReconciliations().
        /// </remarks>
        /// <returns>List of pending reconciliation items.</returns>
        public List<dtoProgressView> GetPendingReconciliations()
        {
            return DbProgress.GetPendingReconciliations();
        }

        /// <summary>
        /// Retrieves Member x Module completion percentages via 2D GROUP BY SQL query.
        /// </summary>
        /// <remarks>
        /// Called from: CLProgressController.GetDashboard()
        /// Process Logic:
        /// 1. Calls DbProgress.GetDashboardMemberByModule().
        /// </remarks>
        /// <returns>List of dtoDashboardSummary entries.</returns>
        public List<dtoDashboardSummary> GetDashboardReport()
        {
            return DbProgress.GetDashboardMemberByModule();
        }

        /// <summary>
        /// Updates a trainee's hours spent and topic status through the BL lifecycle.
        /// </summary>
        /// <remarks>
        /// Called from: CLProgressController.UpdateMyProgress()
        /// Process Logic:
        /// 1. ValidateBeforePresave(dto)
        /// 2. Presave(db, dto, callerSession) -> loads &amp; maps Progress POCO
        /// 3. ValidateBeforeSave(poco, callerSession) -> checks ownership
        /// 4. Save(db, poco) -> updates MySQL (trigger trg_progress_completed also runs!)
        /// 5. AfterSave(db, poco)
        /// </remarks>
        /// <param name="dto">Progress update DTO.</param>
        /// <param name="session">Authenticated caller session.</param>
        /// <returns>Updated Progress POCO.</returns>
        public Progress UpdateTraineeProgress(dtoProgressUpdate dto, dtoUserSession session)
        {
            ValidateBeforePresave(dto);

            using (var db = DbConnectionHelper.OpenOrmLiteConnection())
            using (var trans = db.OpenTransaction())
            {
                Progress record = Presave(db, dto);
                ValidateBeforeSave(record, session);
                Save(db, record);
                AfterSave(db, record, "Trainee progress logged");
                trans.Commit();

                // Re-fetch so trigger-updated fields (completed_on / reset stages) reflect DB state
                return db.SingleById<Progress>(record.ProgressId);
            }
        }

        /// <summary>
        /// Records a Junior or Senior reconciliation approval/rejection enforcing stage order.
        /// </summary>
        /// <remarks>
        /// Called from: CLProgressController.Reconcile()
        /// Process Logic:
        /// 1. ValidateBeforePresave(dto)
        /// 2. Presave(db, dto, session) -> loads existing POCO &amp; prepares stage update
        /// 3. ValidateBeforeSave(db, dto, existingSnapshot, session) -> enforces Completed -> Jr -> Sr order
        /// 4. Save(db, record) -> commits update inside transaction
        /// 5. AfterSave(db, record)
        /// </remarks>
        /// <param name="dto">Reconciliation DTO.</param>
        /// <param name="session">Authenticated Reconciler/Admin session.</param>
        /// <returns>Updated Progress POCO reflecting DB trigger timestamps.</returns>
        public Progress ReconcileProgress(dtoReconcileProgress dto, dtoUserSession session)
        {
            ValidateBeforePresave(dto);

            using (var db = DbConnectionHelper.OpenOrmLiteConnection())
            using (var trans = db.OpenTransaction())
            {
                var existing = db.SingleById<Progress>(dto.ProgressId);
                if (existing == null)
                {
                    throw new KeyNotFoundException($"Progress record #{dto.ProgressId} not found.");
                }

                ValidateBeforeSaveReconcile(existing, dto);
                Progress updated = Presave(existing, dto, session);
                Save(db, updated);
                AfterSave(db, updated, $"{dto.Tier} reconciliation ({dto.Decision})");
                trans.Commit();

                return db.SingleById<Progress>(updated.ProgressId);
            }
        }

        /// <summary>
        /// Stage 1 (Progress Update): Validates dtoProgressUpdate DataAnnotations.
        /// </summary>
        /// <remarks>
        /// Called from: BLProgress.UpdateTraineeProgress()
        /// Process Logic:
        /// 1. Checks ProgressId, HoursSpent >= 0, and valid Status enum string.
        /// </remarks>
        /// <param name="dto">Progress update DTO.</param>
        public void ValidateBeforePresave(dtoProgressUpdate dto)
        {
            ValidationHelper.TraceStage(nameof(BLProgress), nameof(ValidateBeforePresave), "Validating dtoProgressUpdate");
            ValidationHelper.ValidateDto(dto);
        }

        /// <summary>
        /// Stage 1 (Reconcile): Validates dtoReconcileProgress DataAnnotations.
        /// </summary>
        /// <remarks>
        /// Called from: BLProgress.ReconcileProgress()
        /// Process Logic:
        /// 1. Checks Tier (Junior/Senior) and Decision (Approved/Rejected).
        /// </remarks>
        /// <param name="dto">Reconcile DTO.</param>
        public void ValidateBeforePresave(dtoReconcileProgress dto)
        {
            ValidationHelper.TraceStage(nameof(BLProgress), nameof(ValidateBeforePresave), "Validating dtoReconcileProgress");
            ValidationHelper.ValidateDto(dto);
        }

        /// <summary>
        /// Stage 2 (Progress Update): Loads Progress POCO and maps trainee edits.
        /// </summary>
        /// <remarks>
        /// Called from: BLProgress.UpdateTraineeProgress()
        /// Process Logic:
        /// 1. Fetches existing Progress record or throws KeyNotFoundException.
        /// 2. Updates HoursSpent, Status, CompletedOn, and resets reconciliation if modified.
        /// </remarks>
        /// <param name="db">Active DB connection.</param>
        /// <param name="dto">Validated progress update DTO.</param>
        /// <returns>Prepared Progress POCO.</returns>
        public Progress Presave(IDbConnection db, dtoProgressUpdate dto)
        {
            ValidationHelper.TraceStage(nameof(BLProgress), nameof(Presave), $"Loading Progress #{dto.ProgressId} & applying dtoProgressUpdate");
            var record = db.SingleById<Progress>(dto.ProgressId);
            if (record == null)
            {
                throw new KeyNotFoundException($"Progress record #{dto.ProgressId} not found.");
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
        /// <remarks>
        /// Called from: BLProgress.ReconcileProgress()
        /// Process Logic:
        /// 1. Updates Junior or Senior decision, reconciler ID from session, and timestamp.
        /// 2. Resets Senior fields if Junior marks Rejected.
        /// </remarks>
        /// <param name="record">Loaded Progress POCO.</param>
        /// <param name="dto">Reconciliation DTO.</param>
        /// <param name="session">Reconciler session.</param>
        /// <returns>Modified Progress POCO.</returns>
        public Progress Presave(Progress record, dtoReconcileProgress dto, dtoUserSession session)
        {
            ValidationHelper.TraceStage(nameof(BLProgress), nameof(Presave), $"Mapping {dto.Tier} decision onto Progress #{record.ProgressId}");

            if (string.Equals(dto.Tier, "Junior", StringComparison.OrdinalIgnoreCase))
            {
                record.JrReconcile = dto.Decision;
                record.JrReconcilerId = session.MemberId;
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
                record.SrReconcilerId = session.MemberId;
                record.SrApprovedOn = string.Equals(dto.Decision, "Approved", StringComparison.OrdinalIgnoreCase)
                    ? DateTime.UtcNow
                    : null;
            }

            record.UpdatedAt = DateTime.UtcNow;
            return record;
        }

        /// <summary>
        /// Stage 3 (Progress Update): Verifies caller owns the record (unless Admin).
        /// </summary>
        /// <remarks>
        /// Called from: BLProgress.UpdateTraineeProgress()
        /// Process Logic:
        /// 1. Ensures Trainees can only edit their own Progress rows.
        /// </remarks>
        /// <param name="record">Mapped Progress POCO.</param>
        /// <param name="session">Caller session.</param>
        public void ValidateBeforeSave(Progress record, dtoUserSession session)
        {
            ValidationHelper.TraceStage(nameof(BLProgress), nameof(ValidateBeforeSave), "Checking record ownership & hours invariant");

            if (session.RoleName == "Trainee" && record.MemberId != session.MemberId)
            {
                throw new UnauthorizedAccessException("You can only update your own training progress.");
            }
        }

        /// <summary>
        /// Stage 3 (Reconcile): Enforces Completed -> Junior Approved -> Senior order before DB save.
        /// </summary>
        /// <remarks>
        /// Called from: BLProgress.ReconcileProgress()
        /// Process Logic:
        /// 1. Blocks reconciliation unless Status == 'Completed'.
        /// 2. Blocks Senior reconciliation unless JrReconcile == 'Approved'.
        /// </remarks>
        /// <param name="existing">Current Progress POCO state in database.</param>
        /// <param name="dto">Requested reconciliation DTO.</param>
        public void ValidateBeforeSaveReconcile(Progress existing, dtoReconcileProgress dto)
        {
            ValidationHelper.TraceStage(nameof(BLProgress), nameof(ValidateBeforeSave), "Enforcing Completed -> Junior -> Senior stage order");

            if (!string.Equals(existing.Status, "Completed", StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("Cannot reconcile: Trainee has not marked this topic 'Completed' yet.");
            }

            if (string.Equals(dto.Tier, "Senior", StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(existing.JrReconcile, "Approved", StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("Stage order rule: Junior Reconciler must approve this topic before Senior Reconciler can review.");
            }
        }

        /// <summary>
        /// Stage 4: Updates Progress POCO inside MySQL transaction.
        /// </summary>
        /// <remarks>
        /// Called from: UpdateTraineeProgress(), ReconcileProgress()
        /// Process Logic:
        /// 1. Executes OrmLite db.Update(record).
        /// </remarks>
        /// <param name="db">Transactional DB connection.</param>
        /// <param name="record">Validated Progress POCO.</param>
        public void Save(IDbConnection db, Progress record)
        {
            ValidationHelper.TraceStage(nameof(BLProgress), nameof(Save), $"Updating Progress #{record.ProgressId} in MySQL");
            db.Update(record);
        }

        /// <summary>
        /// Stage 5: Post-save audit trace hook.
        /// </summary>
        /// <remarks>
        /// Called from: UpdateTraineeProgress(), ReconcileProgress()
        /// Process Logic:
        /// 1. Records post-save audit trace for progress update.
        /// </remarks>
        /// <param name="db">Transactional DB connection.</param>
        /// <param name="record">Saved Progress POCO.</param>
        /// <param name="actionNote">Summary note of operation.</param>
        public void AfterSave(IDbConnection db, Progress record, string actionNote)
        {
            ValidationHelper.TraceStage(nameof(BLProgress), nameof(AfterSave), $"{actionNote} committed for Progress #{record.ProgressId}");
        }
    }
}
