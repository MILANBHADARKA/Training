// Module Name: DbAnalytics.cs
// Purpose: Async SQL queries for Admin/Reconciler analytics and Trainee personal views.
// Description: Computes KPI overviews, per-batch completion summaries, individual trainee
//              dashboards, and nested syllabus views using parameterized MySQL queries.
// Author: Milan Bhadarka

using MySql.Data.MySqlClient;
using TrainingTrackerApiCore.Models.DTO;

namespace TrainingTrackerApiCore.DB
{
    /// <summary>
    /// Executes reporting and dashboard aggregation queries for Admin, Reconcilers, and Trainees.
    /// </summary>
    public class DbAnalytics
    {
        private readonly DbConnectionHelper _connHelper;

        /// <summary>
        /// Initializes DbAnalytics with DI-injected connection factory.
        /// </summary>
        /// <param name="connHelper">MySQL connection factory.</param>
        public DbAnalytics(DbConnectionHelper connHelper)
        {
            _connHelper = connHelper;
        }

        /// <summary>
        /// Computes top-level KPI summary metrics for Admin and Reconciler overview cards.
        /// </summary>
        /// <remarks>
        /// Called from: BLAnalytics.GetOverviewAsync()
        /// </remarks>
        /// <returns>dtoAnalyticsOverview snapshot.</returns>
        public async Task<dtoAnalyticsOverview> GetOverviewAsync()
        {
            const string sql = @"
SELECT
    (SELECT COUNT(*) FROM batches WHERE is_active = 1) AS active_batches,
    (SELECT COUNT(*) FROM modules WHERE is_active = 1) AS active_modules,
    (SELECT COUNT(*) FROM topics WHERE is_active = 1) AS active_topics,
    (SELECT COUNT(*) FROM members m JOIN roles r ON m.role_id = r.role_id WHERE m.is_active = 1 AND r.role_name = 'Trainee') AS active_trainees,
    (SELECT COUNT(*) FROM progress p JOIN members m ON p.member_id = m.member_id WHERE p.is_active = 1 AND m.is_active = 1 AND p.status = 'Completed' AND p.jr_reconcile = 'Pending') AS pending_jr,
    (SELECT COUNT(*) FROM progress p JOIN members m ON p.member_id = m.member_id WHERE p.is_active = 1 AND m.is_active = 1 AND p.status = 'Completed' AND p.jr_reconcile = 'Approved' AND p.sr_reconcile = 'Pending') AS pending_sr,
    (SELECT COALESCE(ROUND(SUM(CASE WHEN p.status = 'Completed' THEN 1 ELSE 0 END) * 100.0 / NULLIF(COUNT(*), 0), 2), 0)
     FROM progress p JOIN members m ON p.member_id = m.member_id WHERE p.is_active = 1 AND m.is_active = 1) AS overall_pct;";

            using var conn = await _connHelper.OpenMySqlConnectionAsync();
            using var cmd = new MySqlCommand(sql, conn);
            using var reader = (MySqlDataReader)await cmd.ExecuteReaderAsync();
            await reader.ReadAsync();

            return new dtoAnalyticsOverview
            {
                ActiveBatches = reader.GetInt32("active_batches"),
                ActiveModules = reader.GetInt32("active_modules"),
                ActiveTopics = reader.GetInt32("active_topics"),
                ActiveTrainees = reader.GetInt32("active_trainees"),
                PendingJuniorReconciliations = reader.GetInt32("pending_jr"),
                PendingSeniorReconciliations = reader.GetInt32("pending_sr"),
                OverallCompletionPercent = reader.GetDecimal("overall_pct")
            };
        }

        /// <summary>
        /// Computes per-batch completion percentage, hours spent, and trainee counts for charts.
        /// </summary>
        /// <remarks>
        /// Called from: BLAnalytics.GetBatchSummaryAsync()
        /// </remarks>
        /// <returns>List of dtoBatchSummary records.</returns>
        public async Task<List<dtoBatchSummary>> GetBatchSummaryAsync()
        {
            var list = new List<dtoBatchSummary>();
            const string sql = @"
SELECT
    b.batch_id,
    b.batch_name,
    COUNT(DISTINCT CASE WHEN r.role_name = 'Trainee' AND m.is_active = 1 THEN m.member_id END) AS trainee_count,
    COUNT(DISTINCT CASE WHEN p.is_active = 1 AND m.is_active = 1 AND r.role_name = 'Trainee' THEN p.progress_id END) AS total_items,
    COUNT(DISTINCT CASE WHEN p.is_active = 1 AND m.is_active = 1 AND r.role_name = 'Trainee' AND p.status = 'Completed' THEN p.progress_id END) AS completed_items,
    COUNT(DISTINCT CASE WHEN p.is_active = 1 AND m.is_active = 1 AND r.role_name = 'Trainee' AND p.sr_reconcile = 'Approved' THEN p.progress_id END) AS sr_approved_items,
    COALESCE(SUM(CASE WHEN p.is_active = 1 AND m.is_active = 1 AND r.role_name = 'Trainee' THEN p.hours_spent ELSE 0 END), 0) AS total_hours,
    COALESCE(ROUND(
        COUNT(DISTINCT CASE WHEN p.is_active = 1 AND m.is_active = 1 AND r.role_name = 'Trainee' AND p.status = 'Completed' THEN p.progress_id END) * 100.0 /
        NULLIF(COUNT(DISTINCT CASE WHEN p.is_active = 1 AND m.is_active = 1 AND r.role_name = 'Trainee' THEN p.progress_id END), 0),
        2
    ), 0) AS completion_pct
FROM batches b
LEFT JOIN members m ON b.batch_id = m.batch_id
LEFT JOIN roles r ON m.role_id = r.role_id
LEFT JOIN progress p ON m.member_id = p.member_id
WHERE b.is_active = 1
GROUP BY b.batch_id, b.batch_name
ORDER BY b.batch_id;";

            using var conn = await _connHelper.OpenMySqlConnectionAsync();
            using var cmd = new MySqlCommand(sql, conn);
            using var reader = (MySqlDataReader)await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                list.Add(new dtoBatchSummary
                {
                    BatchId = reader.GetInt32("batch_id"),
                    BatchName = reader.GetString("batch_name"),
                    TraineeCount = reader.GetInt32("trainee_count"),
                    TotalProgressItems = reader.GetInt32("total_items"),
                    CompletedItems = reader.GetInt32("completed_items"),
                    SrApprovedItems = reader.GetInt32("sr_approved_items"),
                    TotalHoursSpent = reader.GetDecimal("total_hours"),
                    CompletionPercent = reader.GetDecimal("completion_pct")
                });
            }

            return list;
        }

        /// <summary>
        /// Computes personal KPI summary metrics for a single member/trainee.
        /// </summary>
        /// <remarks>
        /// Called from: BLAnalytics.GetMemberReportAsync()
        /// </remarks>
        /// <param name="memberId">Target member ID.</param>
        /// <returns>dtoTraineeDashboard or null if member not found.</returns>
        public async Task<dtoTraineeDashboard?> GetMemberDashboardAsync(int memberId)
        {
            const string sql = @"
SELECT
    m.member_id,
    m.member_name,
    b.batch_name,
    COUNT(CASE WHEN p.is_active = 1 THEN p.progress_id END) AS total_topics,
    SUM(CASE WHEN p.is_active = 1 AND p.status = 'Not Started' THEN 1 ELSE 0 END) AS not_started,
    SUM(CASE WHEN p.is_active = 1 AND p.status = 'In Progress' THEN 1 ELSE 0 END) AS in_progress,
    SUM(CASE WHEN p.is_active = 1 AND p.status = 'Completed' THEN 1 ELSE 0 END) AS completed,
    SUM(CASE WHEN p.is_active = 1 AND p.jr_reconcile = 'Approved' THEN 1 ELSE 0 END) AS jr_approved,
    SUM(CASE WHEN p.is_active = 1 AND p.sr_reconcile = 'Approved' THEN 1 ELSE 0 END) AS sr_approved,
    SUM(CASE WHEN p.is_active = 1 AND (p.jr_reconcile = 'Rejected' OR p.sr_reconcile = 'Rejected') THEN 1 ELSE 0 END) AS rejected,
    COALESCE(SUM(CASE WHEN p.is_active = 1 THEN p.hours_spent ELSE 0 END), 0) AS hours_spent,
    COALESCE(SUM(CASE WHEN p.is_active = 1 THEN t.target_hours ELSE 0 END), 0) AS target_hours
FROM members m
LEFT JOIN batches b ON m.batch_id = b.batch_id
LEFT JOIN progress p ON m.member_id = p.member_id
LEFT JOIN topics t ON p.topic_id = t.topic_id AND t.is_active = 1
WHERE m.member_id = @MemberId AND m.is_active = 1
GROUP BY m.member_id, m.member_name, b.batch_name;";

            using var conn = await _connHelper.OpenMySqlConnectionAsync();
            using var cmd = new MySqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@MemberId", memberId);

            using var reader = (MySqlDataReader)await cmd.ExecuteReaderAsync();
            if (!await reader.ReadAsync())
            {
                return null;
            }

            int total = reader.GetInt32("total_topics");
            int completed = reader.GetInt32("completed");
            int batchIdx = reader.GetOrdinal("batch_name");

            return new dtoTraineeDashboard
            {
                MemberId = reader.GetInt32("member_id"),
                MemberName = reader.GetString("member_name"),
                BatchName = reader.IsDBNull(batchIdx) ? null : reader.GetString(batchIdx),
                TotalTopics = total,
                NotStartedTopics = reader.GetInt32("not_started"),
                InProgressTopics = reader.GetInt32("in_progress"),
                CompletedTopics = completed,
                JrApprovedTopics = reader.GetInt32("jr_approved"),
                SrApprovedTopics = reader.GetInt32("sr_approved"),
                RejectedTopics = reader.GetInt32("rejected"),
                TotalHoursSpent = reader.GetDecimal("hours_spent"),
                TotalTargetHours = reader.GetDecimal("target_hours"),
                CompletionPercent = total == 0 ? 0m : Math.Round(completed * 100.0m / total, 2)
            };
        }

        /// <summary>
        /// Loads nested modules & topics & current progress state for a trainee's assigned batch.
        /// </summary>
        /// <remarks>
        /// Called from: BLAnalytics.GetTraineeSyllabusAsync()
        /// </remarks>
        /// <param name="memberId">Trainee member ID.</param>
        /// <param name="batchId">Trainee's assigned batch ID.</param>
        /// <returns>List of dtoSyllabusModuleView modules with nested topics.</returns>
        public async Task<List<dtoSyllabusModuleView>> GetTraineeSyllabusAsync(int memberId, int batchId)
        {
            const string sql = @"
SELECT
    mo.module_id,
    mo.module_name,
    mo.description,
    t.topic_id,
    t.topic_name,
    t.target_hours,
    p.progress_id,
    COALESCE(p.hours_spent, 0) AS hours_spent,
    COALESCE(p.status, 'Not Started') AS status,
    COALESCE(p.jr_reconcile, 'Pending') AS jr_reconcile,
    p.jr_remarks,
    COALESCE(p.sr_reconcile, 'Pending') AS sr_reconcile,
    p.sr_remarks
FROM batch_modules bm
JOIN modules mo ON bm.module_id = mo.module_id
JOIN topics t ON mo.module_id = t.module_id
LEFT JOIN progress p ON p.topic_id = t.topic_id AND p.member_id = @MemberId AND p.is_active = 1
WHERE bm.batch_id = @BatchId AND mo.is_active = 1 AND t.is_active = 1
ORDER BY mo.module_id, t.topic_id;";

            var modules = new Dictionary<int, dtoSyllabusModuleView>();
            using var conn = await _connHelper.OpenMySqlConnectionAsync();
            using var cmd = new MySqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@MemberId", memberId);
            cmd.Parameters.AddWithValue("@BatchId", batchId);

            using var reader = (MySqlDataReader)await cmd.ExecuteReaderAsync();
            int descIdx = reader.GetOrdinal("description");
            int progIdx = reader.GetOrdinal("progress_id");
            int jrRemIdx = reader.GetOrdinal("jr_remarks");
            int srRemIdx = reader.GetOrdinal("sr_remarks");

            while (await reader.ReadAsync())
            {
                int moduleId = reader.GetInt32("module_id");
                if (!modules.TryGetValue(moduleId, out var modView))
                {
                    modView = new dtoSyllabusModuleView
                    {
                        ModuleId = moduleId,
                        ModuleName = reader.GetString("module_name"),
                        Description = reader.IsDBNull(descIdx) ? null : reader.GetString(descIdx)
                    };
                    modules[moduleId] = modView;
                }

                modView.Topics.Add(new dtoSyllabusTopicItem
                {
                    TopicId = reader.GetInt32("topic_id"),
                    TopicName = reader.GetString("topic_name"),
                    TargetHours = reader.GetDecimal("target_hours"),
                    ProgressId = reader.IsDBNull(progIdx) ? null : reader.GetInt32(progIdx),
                    HoursSpent = reader.GetDecimal("hours_spent"),
                    Status = reader.GetString("status"),
                    JrReconcile = reader.GetString("jr_reconcile"),
                    JrRemarks = reader.IsDBNull(jrRemIdx) ? null : reader.GetString(jrRemIdx),
                    SrReconcile = reader.GetString("sr_reconcile"),
                    SrRemarks = reader.IsDBNull(srRemIdx) ? null : reader.GetString(srRemIdx)
                });
            }

            return modules.Values.ToList();
        }
    }
}
