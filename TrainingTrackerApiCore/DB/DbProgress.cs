// Module Name: DbProgress.cs
// Purpose: Async parameterized MySQL JOINs, reconciliation queues, and 2D GROUP BY dashboards.
// Description: Filters soft-deleted progress rows (is_active = 1), exposes Jr/Sr remarks & metadata,
//              and provides dedicated Junior/Senior pending & history queues.
// Author: Milan Bhadarka

using MySql.Data.MySqlClient;
using TrainingTrackerApiCore.Models.DTO;

namespace TrainingTrackerApiCore.DB
{
    /// <summary>
    /// Executes async custom progress queries, reconciliation queues, and GROUP BY analytics.
    /// </summary>
    public class DbProgress
    {
        private readonly DbConnectionHelper _connHelper;

        private const string ProgressSelectColumns = @"
SELECT
    p.progress_id,
    p.member_id,
    m.member_name,
    mo.module_id,
    mo.module_name,
    t.topic_id,
    t.topic_name,
    t.target_hours,
    p.hours_spent,
    p.status,
    p.completed_on,
    p.jr_reconcile,
    p.jr_reconciler_id,
    p.jr_approved_on,
    p.jr_remarks,
    p.sr_reconcile,
    p.sr_reconciler_id,
    p.sr_approved_on,
    p.sr_remarks";

        private const string BaseActiveFrom = @"
FROM progress p
JOIN members m ON p.member_id = m.member_id
JOIN topics t ON p.topic_id = t.topic_id
JOIN modules mo ON t.module_id = mo.module_id
WHERE p.is_active = 1 AND m.is_active = 1 AND t.is_active = 1 AND mo.is_active = 1";

        /// <summary>
        /// Initializes DbProgress with DI-injected connection factory.
        /// </summary>
        /// <param name="connHelper">MySQL connection factory.</param>
        public DbProgress(DbConnectionHelper connHelper)
        {
            _connHelper = connHelper;
        }

        /// <summary>
        /// Retrieves active progress rows with optional memberId, status, and text search filters.
        /// </summary>
        /// <remarks>
        /// Called from: BLProgress.GetProgressListAsync()
        /// Process Logic:
        /// 1. Applies dynamic parameterized filters (memberId, status, search).
        /// 2. Returns all matching active joined rows ordered by progress_id.
        /// </remarks>
        /// <param name="memberId">Optional member ID filter.</param>
        /// <param name="status">Optional progress status filter.</param>
        /// <param name="search">Optional LIKE search term.</param>
        /// <returns>List of dtoProgressView records.</returns>
        public async Task<List<dtoProgressView>> GetProgressListAsync(
            int? memberId,
            string? status,
            string? search)
        {
            var filters = new List<string>();
            if (memberId.HasValue) filters.Add("p.member_id = @MemberId");
            if (!string.IsNullOrWhiteSpace(status)) filters.Add("p.status = @Status");
            if (!string.IsNullOrWhiteSpace(search)) filters.Add("(m.member_name LIKE @Search OR mo.module_name LIKE @Search OR t.topic_name LIKE @Search)");

            string whereSql = filters.Count > 0 ? BaseActiveFrom + " AND " + string.Join(" AND ", filters) : BaseActiveFrom;
            string sql = $"{ProgressSelectColumns}\n{whereSql}\nORDER BY p.progress_id;";

            var items = new List<dtoProgressView>();
            using var conn = await _connHelper.OpenMySqlConnectionAsync();
            using var cmd = new MySqlCommand(sql, conn);
            BindFilterParams(cmd, memberId, status, search);

            using var reader = (MySqlDataReader)await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                items.Add(MapProgressView(reader));
            }

            return items;
        }

        /// <summary>
        /// Retrieves a single active joined progress record by ID, or null if missing.
        /// </summary>
        /// <remarks>
        /// Called from: BLProgress.GetProgressViewByIdAsync()
        /// </remarks>
        /// <param name="progressId">Progress record ID.</param>
        /// <returns>Joined dtoProgressView or null.</returns>
        public async Task<dtoProgressView?> GetProgressViewByIdAsync(int progressId)
        {
            string sql = $"{ProgressSelectColumns}\n{BaseActiveFrom} AND p.progress_id = @ProgressId LIMIT 1;";
            using var conn = await _connHelper.OpenMySqlConnectionAsync();
            using var cmd = new MySqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@ProgressId", progressId);
            using var reader = (MySqlDataReader)await cmd.ExecuteReaderAsync();
            return await reader.ReadAsync() ? MapProgressView(reader) : null;
        }

        /// <summary>
        /// Retrieves completed topic rows awaiting Junior or Senior reconciliation.
        /// </summary>
        /// <remarks>
        /// Called from: BLProgress.GetPendingReconciliationsAsync()
        /// </remarks>
        /// <returns>List of pending dtoProgressView items.</returns>
        public async Task<List<dtoProgressView>> GetPendingReconciliationsAsync()
        {
            string sql = $"{ProgressSelectColumns}\n{BaseActiveFrom}\nAND p.status = 'Completed' AND (p.jr_reconcile = 'Pending' OR (p.jr_reconcile = 'Approved' AND p.sr_reconcile = 'Pending'))\nORDER BY p.progress_id;";
            return await QueryProgressListAsync(sql);
        }

        /// <summary>
        /// Retrieves items completed by trainees and waiting specifically for Junior review.
        /// </summary>
        /// <remarks>
        /// Called from: BLProgress.GetJuniorPendingAsync()
        /// </remarks>
        /// <returns>List of Junior pending items.</returns>
        public async Task<List<dtoProgressView>> GetJuniorPendingAsync()
        {
            string sql = $"{ProgressSelectColumns}\n{BaseActiveFrom}\nAND p.status = 'Completed' AND p.jr_reconcile = 'Pending'\nORDER BY p.completed_on, p.progress_id;";
            return await QueryProgressListAsync(sql);
        }

        /// <summary>
        /// Retrieves Junior-reviewed items reviewed by a specific reconciler (or all if admin passes null).
        /// </summary>
        /// <remarks>
        /// Called from: BLProgress.GetJuniorHistoryAsync()
        /// </remarks>
        /// <param name="reconcilerId">Optional Junior reconciler member ID filter.</param>
        /// <returns>List of reviewed Junior items.</returns>
        public async Task<List<dtoProgressView>> GetJuniorHistoryAsync(int? reconcilerId)
        {
            string extra = reconcilerId.HasValue ? "AND p.jr_reconciler_id = @ReconcilerId" : "AND p.jr_reconciler_id IS NOT NULL";
            string sql = $"{ProgressSelectColumns}\n{BaseActiveFrom}\nAND p.jr_reconcile <> 'Pending' {extra}\nORDER BY p.updated_at DESC;";
            return await QueryProgressListAsync(sql, reconcilerId.HasValue ? ("@ReconcilerId", reconcilerId.Value) : null);
        }

        /// <summary>
        /// Retrieves Junior-approved items waiting specifically for Senior review.
        /// </summary>
        /// <remarks>
        /// Called from: BLProgress.GetSeniorPendingAsync()
        /// </remarks>
        /// <returns>List of Senior pending items.</returns>
        public async Task<List<dtoProgressView>> GetSeniorPendingAsync()
        {
            string sql = $"{ProgressSelectColumns}\n{BaseActiveFrom}\nAND p.status = 'Completed' AND p.jr_reconcile = 'Approved' AND p.sr_reconcile = 'Pending'\nORDER BY p.jr_approved_on, p.progress_id;";
            return await QueryProgressListAsync(sql);
        }

        /// <summary>
        /// Retrieves Senior-reviewed items reviewed by a specific reconciler (or all if admin passes null).
        /// </summary>
        /// <remarks>
        /// Called from: BLProgress.GetSeniorHistoryAsync()
        /// </remarks>
        /// <param name="reconcilerId">Optional Senior reconciler member ID filter.</param>
        /// <returns>List of reviewed Senior items.</returns>
        public async Task<List<dtoProgressView>> GetSeniorHistoryAsync(int? reconcilerId)
        {
            string extra = reconcilerId.HasValue ? "AND p.sr_reconciler_id = @ReconcilerId" : "AND p.sr_reconciler_id IS NOT NULL";
            string sql = $"{ProgressSelectColumns}\n{BaseActiveFrom}\nAND p.sr_reconcile <> 'Pending' {extra}\nORDER BY p.updated_at DESC;";
            return await QueryProgressListAsync(sql, reconcilerId.HasValue ? ("@ReconcilerId", reconcilerId.Value) : null);
        }

        /// <summary>
        /// Retrieves topics rejected at Junior or Senior tier for a specific trainee.
        /// </summary>
        /// <remarks>
        /// Called from: BLAnalytics.GetMyRejectionsAsync()
        /// </remarks>
        /// <param name="memberId">Trainee member ID.</param>
        /// <returns>List of rejected dtoProgressView rows including remarks.</returns>
        public async Task<List<dtoProgressView>> GetMemberRejectionsAsync(int memberId)
        {
            string sql = $"{ProgressSelectColumns}\n{BaseActiveFrom}\nAND p.member_id = @MemberId AND (p.jr_reconcile = 'Rejected' OR p.sr_reconcile = 'Rejected')\nORDER BY p.updated_at DESC;";
            return await QueryProgressListAsync(sql, ("@MemberId", memberId));
        }

        /// <summary>
        /// Computes 2-dimensional GROUP BY completion % across Member x Module.
        /// </summary>
        /// <remarks>
        /// Called from: BLProgress.GetDashboardReportAsync()
        /// </remarks>
        /// <returns>List of dtoDashboardSummary rows.</returns>
        public async Task<List<dtoDashboardSummary>> GetDashboardMemberByModuleAsync()
        {
            var list = new List<dtoDashboardSummary>();

            const string sql = @"
SELECT
    m.member_name,
    mo.module_name,
    COUNT(t.topic_id) AS total_topics,
    SUM(CASE WHEN p.status = 'Completed' THEN 1 ELSE 0 END) AS completed_topics,
    SUM(CASE WHEN p.sr_reconcile = 'Approved' THEN 1 ELSE 0 END) AS sr_approved_topics,
    COALESCE(SUM(p.hours_spent), 0) AS total_hours_spent,
    COALESCE(SUM(t.target_hours), 0) AS total_target_hours,
    ROUND(
        (SUM(CASE WHEN p.status = 'Completed' THEN 1 ELSE 0 END) * 100.0) / NULLIF(COUNT(t.topic_id), 0),
        2
    ) AS completion_percent
FROM members m
JOIN roles r ON m.role_id = r.role_id
JOIN batch_modules bm ON m.batch_id = bm.batch_id
JOIN modules mo ON bm.module_id = mo.module_id
JOIN topics t ON mo.module_id = t.module_id
LEFT JOIN progress p ON p.member_id = m.member_id AND p.topic_id = t.topic_id AND p.is_active = 1
WHERE m.is_active = 1
  AND mo.is_active = 1
  AND t.is_active = 1
  AND r.role_name = 'Trainee'
GROUP BY m.member_id, m.member_name, mo.module_id, mo.module_name
ORDER BY m.member_name, mo.module_id;";

            using var conn = await _connHelper.OpenMySqlConnectionAsync();
            using var cmd = new MySqlCommand(sql, conn);
            using var reader = (MySqlDataReader)await cmd.ExecuteReaderAsync();
            int pctIdx = reader.GetOrdinal("completion_percent");
            while (await reader.ReadAsync())
            {
                list.Add(new dtoDashboardSummary
                {
                    MemberName = reader.GetString("member_name"),
                    ModuleName = reader.GetString("module_name"),
                    TotalTopics = reader.GetInt32("total_topics"),
                    CompletedTopics = reader.GetInt32("completed_topics"),
                    SrApprovedTopics = reader.GetInt32("sr_approved_topics"),
                    TotalHoursSpent = reader.GetDecimal("total_hours_spent"),
                    TotalTargetHours = reader.GetDecimal("total_target_hours"),
                    CompletionPercent = reader.IsDBNull(pctIdx) ? 0m : reader.GetDecimal(pctIdx)
                });
            }

            return list;
        }

        /// <summary>
        /// Executes a progress SELECT SQL query with an optional single named parameter.
        /// </summary>
        /// <param name="sql">Complete SQL query.</param>
        /// <param name="param">Optional parameter name/value tuple.</param>
        /// <returns>List of mapped dtoProgressView rows.</returns>
        private async Task<List<dtoProgressView>> QueryProgressListAsync(string sql, (string Name, object Value)? param = null)
        {
            var list = new List<dtoProgressView>();
            using var conn = await _connHelper.OpenMySqlConnectionAsync();
            using var cmd = new MySqlCommand(sql, conn);
            if (param.HasValue)
            {
                cmd.Parameters.AddWithValue(param.Value.Name, param.Value.Value);
            }
            using var reader = (MySqlDataReader)await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                list.Add(MapProgressView(reader));
            }
            return list;
        }

        /// <summary>
        /// Binds optional memberId, status, and LIKE search parameters onto a MySqlCommand.
        /// </summary>
        /// <param name="cmd">Target command instance.</param>
        /// <param name="memberId">Optional member ID.</param>
        /// <param name="status">Optional status string.</param>
        /// <param name="search">Optional text search filter.</param>
        private static void BindFilterParams(MySqlCommand cmd, int? memberId, string? status, string? search)
        {
            if (memberId.HasValue) cmd.Parameters.AddWithValue("@MemberId", memberId.Value);
            if (!string.IsNullOrWhiteSpace(status)) cmd.Parameters.AddWithValue("@Status", status.Trim());
            if (!string.IsNullOrWhiteSpace(search)) cmd.Parameters.AddWithValue("@Search", $"%{search.Trim()}%");
        }

        /// <summary>
        /// Maps the current MySqlDataReader row into a dtoProgressView DTO.
        /// </summary>
        /// <param name="reader">Positioned MySQL data reader.</param>
        /// <returns>Mapped dtoProgressView instance.</returns>
        private static dtoProgressView MapProgressView(MySqlDataReader reader)
        {
            int completedIdx = reader.GetOrdinal("completed_on");
            int jrRecIdx = reader.GetOrdinal("jr_reconciler_id");
            int jrAppIdx = reader.GetOrdinal("jr_approved_on");
            int jrRemIdx = reader.GetOrdinal("jr_remarks");
            int srRecIdx = reader.GetOrdinal("sr_reconciler_id");
            int srAppIdx = reader.GetOrdinal("sr_approved_on");
            int srRemIdx = reader.GetOrdinal("sr_remarks");

            return new dtoProgressView
            {
                ProgressId = reader.GetInt32("progress_id"),
                MemberId = reader.GetInt32("member_id"),
                MemberName = reader.GetString("member_name"),
                ModuleId = reader.GetInt32("module_id"),
                ModuleName = reader.GetString("module_name"),
                TopicId = reader.GetInt32("topic_id"),
                TopicName = reader.GetString("topic_name"),
                TargetHours = reader.GetDecimal("target_hours"),
                HoursSpent = reader.GetDecimal("hours_spent"),
                Status = reader.GetString("status"),
                CompletedOn = reader.IsDBNull(completedIdx) ? null : reader.GetDateTime(completedIdx),
                JrReconcile = reader.GetString("jr_reconcile"),
                JrReconcilerId = reader.IsDBNull(jrRecIdx) ? null : reader.GetInt32(jrRecIdx),
                JrApprovedOn = reader.IsDBNull(jrAppIdx) ? null : reader.GetDateTime(jrAppIdx),
                JrRemarks = reader.IsDBNull(jrRemIdx) ? null : reader.GetString(jrRemIdx),
                SrReconcile = reader.GetString("sr_reconcile"),
                SrReconcilerId = reader.IsDBNull(srRecIdx) ? null : reader.GetInt32(srRecIdx),
                SrApprovedOn = reader.IsDBNull(srAppIdx) ? null : reader.GetDateTime(srAppIdx),
                SrRemarks = reader.IsDBNull(srRemIdx) ? null : reader.GetString(srRemIdx)
            };
        }
    }
}
