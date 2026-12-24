// Module Name: BLAnalytics.cs
// Purpose: DI-ready business logic for Trainee personal views and Admin/Reconciler analytics.
// Description: Coordinates DbAnalytics and DbProgress to deliver KPI overviews, batch summaries,
//              individual report cards, nested syllabus views, and rejection feedback lists.
// Author: Milan Bhadarka

using ServiceStack.OrmLite;
using TrainingTrackerApiCore.DB;
using TrainingTrackerApiCore.Models.DTO;
using TrainingTrackerApiCore.Models.POCO;

namespace TrainingTrackerApiCore.BL
{
    /// <summary>
    /// Serves role-specific dashboards, syllabus views, and analytics reports (Scoped DI).
    /// </summary>
    public class BLAnalytics
    {
        private readonly DbConnectionHelper _connHelper;
        private readonly DbAnalytics _dbAnalytics;
        private readonly DbProgress _dbProgress;

        /// <summary>
        /// Initializes BLAnalytics with DI-managed database and query helpers.
        /// </summary>
        /// <param name="connHelper">Connection factory for OrmLite access.</param>
        /// <param name="dbAnalytics">Async analytics SQL helper.</param>
        /// <param name="dbProgress">Async progress query helper.</param>
        public BLAnalytics(DbConnectionHelper connHelper, DbAnalytics dbAnalytics, DbProgress dbProgress)
        {
            _connHelper = connHelper;
            _dbAnalytics = dbAnalytics;
            _dbProgress = dbProgress;
        }

        /// <summary>
        /// Retrieves top-level KPI summary counts and overall completion percentage.
        /// </summary>
        /// <remarks>
        /// Called from: CLAnalyticsController.GetOverview()
        /// </remarks>
        /// <returns>dtoAnalyticsOverview snapshot.</returns>
        public Task<dtoAnalyticsOverview> GetOverviewAsync() => _dbAnalytics.GetOverviewAsync();

        /// <summary>
        /// Retrieves per-batch completion summaries for reporting charts.
        /// </summary>
        /// <remarks>
        /// Called from: CLAnalyticsController.GetBatchSummary()
        /// </remarks>
        /// <returns>List of dtoBatchSummary rows.</returns>
        public Task<List<dtoBatchSummary>> GetBatchSummaryAsync() => _dbAnalytics.GetBatchSummaryAsync();

        /// <summary>
        /// Retrieves a personal dashboard report card for a member (Trainees restricted to self).
        /// </summary>
        /// <remarks>
        /// Called from: CLTraineeController.GetDashboard(), CLAnalyticsController.GetMemberReport()
        /// </remarks>
        /// <param name="targetMemberId">Member ID to summarize.</param>
        /// <returns>dtoTraineeDashboard summary.</returns>
        public async Task<dtoTraineeDashboard> GetMemberReportAsync(int targetMemberId)
        {
            return await _dbAnalytics.GetMemberDashboardAsync(targetMemberId)
                ?? throw new KeyNotFoundException($"Active Member ID {targetMemberId} was not found.");
        }

        /// <summary>
        /// Retrieves nested modules ; topics ; current progress state for the caller's assigned batch.
        /// </summary>
        /// <remarks>
        /// Called from: CLTraineeController.GetMySyllabus()
        /// </remarks>
        /// <param name="memberId">Caller member ID.</param>
        /// <returns>List of dtoSyllabusModuleView entries.</returns>
        public async Task<List<dtoSyllabusModuleView>> GetTraineeSyllabusAsync(int memberId)
        {
            int? batchId;
            using (var db = _connHelper.OpenOrmLiteConnection())
            {
                var member = db.Single<Member>(m => m.MemberId == memberId && m.IsActive)
                    ?? throw new KeyNotFoundException($"Active Member ID {memberId} was not found.");
                batchId = member.BatchId;
            }

            if (!batchId.HasValue)
            {
                return new List<dtoSyllabusModuleView>();
            }

            return await _dbAnalytics.GetTraineeSyllabusAsync(memberId, batchId.Value);
        }

        /// <summary>
        /// Retrieves topics rejected at Junior or Senior tier along with reconciler remarks.
        /// </summary>
        /// <remarks>
        /// Called from: CLTraineeController.GetMyRejections()
        /// </remarks>
        /// <param name="memberId">Trainee member ID.</param>
        /// <returns>List of rejected dtoProgressView records.</returns>
        public Task<List<dtoProgressView>> GetMyRejectionsAsync(int memberId) => _dbProgress.GetMemberRejectionsAsync(memberId);
    }
}
