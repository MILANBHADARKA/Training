// Module Name: DbProgress.cs
// Purpose: Async parameterized MySQL JOINs, server-side paging, and 2D GROUP BY dashboard queries.
// Description: Registered as Scoped in DI; supports DevExtreme server-side operations and analytics.
// Author: Milan Bhadarka

using MySql.Data.MySqlClient;
using TrainingTrackerApiCore.Models.DTO;

namespace TrainingTrackerApiCore.DB
{
    /// <summary>
    /// Executes async custom progress queries, pagination, and GROUP BY completion analytics.
    /// </summary>
    public class DbProgress
    {
        private readonly DbConnectionHelper _connHelper;

        /// <summary>
        /// Initializes DbProgress with DI-injected connection factory.
        /// </summary>
        /// <param name="connHelper">MySQL connection factory.</param>
        public DbProgress(DbConnectionHelper connHelper)
        {
            _connHelper = connHelper;
        }

        /// <summary>
        /// Retrieves server-side filtered, sorted, and paginated progress rows.
        /// </summary>
        /// <remarks>
        /// Called from: BLProgress.GetPagedProgressAsync()
        /// Process Logic:
        /// 1. Applies dynamic parameterized filters (memberId, status, search) and whitelisted ORDER BY.
        /// 2. Executes COUNT(*) and paged data SELECT inside a single connection.
        /// </remarks>
        /// <param name="page">1-based page number.</param>
        /// <param name="pageSize">Records per page (clamped 1..100).</param>
        /// <param name="memberId">Optional member ID filter.</param>
        /// <param name="status">Optional progress status filter.</param>
        /// <param name="search">Optional LIKE search term.</param>
        /// <param name="sortBy">Sort key.</param>
        /// <param name="sortDesc">Sort descending flag.</param>
        /// <returns>Paged dtoProgressView result.</returns>
        public async Task<dtoPagedResult<dtoProgressView>> GetPagedProgressAsync(
            int page,
            int pageSize,
            int? memberId,
            string? status,
            string? search,
            string? sortBy,
            bool sortDesc)
        {
            page = page < 1 ? 1 : page;
            pageSize = pageSize < 1 ? 10 : (pageSize > 100 ? 100 : pageSize);
            int offset = (page - 1) * pageSize;

            string orderCol = (sortBy ?? string.Empty).ToLowerInvariant() switch
            {
                "membername" => "m.member_name",
                "modulename" => "mo.module_name",
                "topicname" => "t.topic_name",
                "hoursspent" => "p.hours_spent",
                "status" => "p.status",
                _ => "p.progress_id"
            };
            string direction = sortDesc ? "DESC" : "ASC";

            const string baseFrom = @"
FROM progress p
JOIN members m ON p.member_id = m.member_id
JOIN topics t ON p.topic_id = t.topic_id
JOIN modules mo ON t.module_id = mo.module_id
WHERE m.is_active = 1 AND t.is_active = 1 AND mo.is_active = 1";

            var filters = new List<string>();
            if (memberId.HasValue) filters.Add("p.member_id = @MemberId");
            if (!string.IsNullOrWhiteSpace(status)) filters.Add("p.status = @Status");
            if (!string.IsNullOrWhiteSpace(search)) filters.Add("(m.member_name LIKE @Search OR mo.module_name LIKE @Search OR t.topic_name LIKE @Search)");

            string whereSql = filters.Count > 0 ? baseFrom + " AND " + string.Join(" AND ", filters) : baseFrom;

            long totalCount;
            var items = new List<dtoProgressView>();

            using (var conn = await _connHelper.OpenMySqlConnectionAsync())
            {
                using (var countCmd = new MySqlCommand($"SELECT COUNT(*) {whereSql};", conn))
                {
                    BindFilterParams(countCmd, memberId, status, search);
                    totalCount = Convert.ToInt64(await countCmd.ExecuteScalarAsync());
                }

                string dataSql = $@"
SELECT
    p.progress_id,
    p.member_id,
    m.member_name,
    mo.module_name,
    t.topic_name,
    t.target_hours,
    p.hours_spent,
    p.status,
    p.jr_reconcile,
    p.sr_reconcile
{whereSql}
ORDER BY {orderCol} {direction}
LIMIT @PageSize OFFSET @Offset;";

                using (var dataCmd = new MySqlCommand(dataSql, conn))
                {
                    BindFilterParams(dataCmd, memberId, status, search);
                    dataCmd.Parameters.AddWithValue("@PageSize", pageSize);
                    dataCmd.Parameters.AddWithValue("@Offset", offset);

                    using var reader = (MySqlDataReader)await dataCmd.ExecuteReaderAsync();
                    while (await reader.ReadAsync())
                    {
                        items.Add(MapProgressView(reader));
                    }
                }
            }

            return new dtoPagedResult<dtoProgressView>
            {
                TotalCount = totalCount,
                Page = page,
                PageSize = pageSize,
                TotalPages = (int)Math.Ceiling((double)totalCount / pageSize),
                Items = items
            };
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
            var list = new List<dtoProgressView>();

            const string sql = @"
SELECT
    p.progress_id,
    p.member_id,
    m.member_name,
    mo.module_name,
    t.topic_name,
    t.target_hours,
    p.hours_spent,
    p.status,
    p.jr_reconcile,
    p.sr_reconcile
FROM progress p
JOIN members m ON p.member_id = m.member_id
JOIN topics t ON p.topic_id = t.topic_id
JOIN modules mo ON t.module_id = mo.module_id
WHERE m.is_active = 1
  AND t.is_active = 1
  AND mo.is_active = 1
  AND p.status = 'Completed'
  AND (p.jr_reconcile = 'Pending' OR p.sr_reconcile = 'Pending')
ORDER BY p.progress_id;";

            using var conn = await _connHelper.OpenMySqlConnectionAsync();
            using var cmd = new MySqlCommand(sql, conn);
            using var reader = (MySqlDataReader)await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                list.Add(MapProgressView(reader));
            }

            return list;
        }

        /// <summary>
        /// Computes 2-dimensional GROUP BY completion % across Member x Module.
        /// </summary>
        /// <remarks>
        /// Called from: BLProgress.GetDashboardReportAsync()
        /// Process Logic:
        /// 1. Joins Trainees -&gt; batch_modules -&gt; modules -&gt; topics -&gt; LEFT JOIN progress.
        /// 2. Groups by (member, module) and calculates completion percentage and hours totals.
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
LEFT JOIN progress p ON p.member_id = m.member_id AND p.topic_id = t.topic_id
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
        /// Binds optional memberId, status, and LIKE search parameters onto a MySqlCommand.
        /// </summary>
        /// <remarks>
        /// Called from: DbProgress.GetPagedProgressAsync()
        /// </remarks>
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
        /// <remarks>
        /// Called from: DbProgress.GetPagedProgressAsync(), DbProgress.GetPendingReconciliationsAsync()
        /// </remarks>
        /// <param name="reader">Positioned MySQL data reader.</param>
        /// <returns>Mapped dtoProgressView instance.</returns>
        private static dtoProgressView MapProgressView(MySqlDataReader reader)
        {
            return new dtoProgressView
            {
                ProgressId = reader.GetInt32("progress_id"),
                MemberId = reader.GetInt32("member_id"),
                MemberName = reader.GetString("member_name"),
                ModuleName = reader.GetString("module_name"),
                TopicName = reader.GetString("topic_name"),
                TargetHours = reader.GetDecimal("target_hours"),
                HoursSpent = reader.GetDecimal("hours_spent"),
                Status = reader.GetString("status"),
                JrReconcile = reader.GetString("jr_reconcile"),
                SrReconcile = reader.GetString("sr_reconcile")
            };
        }
    }
}
