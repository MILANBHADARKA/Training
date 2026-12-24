// Module Name: DbProgress.cs
// Purpose: Parameterized SQL JOINs and 2D GROUP BY dashboard queries for progress records.
// Description: Filters soft-deleted progress rows (is_active = 1) and exposes Jr/Sr remarks metadata.
// Author: Milan Bhadarka

using System.Collections.Generic;
using MySql.Data.MySqlClient;
using TrainingTrackerApiFramework.Models.DTO;

namespace TrainingTrackerApiFramework.DB
{
    /// <summary>
    /// Executes custom multi-table progress queries and GROUP BY aggregations.
    /// </summary>
    public static class DbProgress
    {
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
        /// Retrieves active progress rows with optional memberId, status, and text search filters.
        /// </summary>
        /// <remarks>
        /// Called from: BLProgress.GetProgressList()
        /// </remarks>
        /// <param name="memberId">Optional member ID filter.</param>
        /// <param name="status">Optional progress status filter.</param>
        /// <param name="search">Optional LIKE search term.</param>
        /// <returns>List of dtoProgressView records.</returns>
        public static List<dtoProgressView> GetProgressList(int? memberId, string? status, string? search)
        {
            var extraFilters = new List<string>();
            if (memberId.HasValue) extraFilters.Add("p.member_id = @MemberId");
            if (!string.IsNullOrWhiteSpace(status)) extraFilters.Add("p.status = @Status");
            if (!string.IsNullOrWhiteSpace(search)) extraFilters.Add("(m.member_name LIKE @Search OR mo.module_name LIKE @Search OR t.topic_name LIKE @Search)");

            string whereSql = extraFilters.Count > 0 ? BaseActiveFrom + " AND " + string.Join(" AND ", extraFilters) : BaseActiveFrom;
            string sql = $"{ProgressSelectColumns}\n{whereSql}\nORDER BY p.progress_id;";

            var items = new List<dtoProgressView>();
            using (var conn = DbConnectionHelper.OpenMySqlConnection())
            using (var cmd = new MySqlCommand(sql, conn))
            {
                BindProgressFilterParams(cmd, memberId, status, search);
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        items.Add(MapProgressView(reader));
                    }
                }
            }

            return items;
        }

        /// <summary>
        /// Retrieves a single active joined progress record by ID, or null if missing.
        /// </summary>
        /// <remarks>
        /// Called from: BLProgress.GetProgressViewById()
        /// </remarks>
        /// <param name="progressId">Progress ID.</param>
        /// <returns>Joined dtoProgressView or null.</returns>
        public static dtoProgressView? GetProgressViewById(int progressId)
        {
            string sql = $"{ProgressSelectColumns}\n{BaseActiveFrom} AND p.progress_id = @ProgressId LIMIT 1;";
            using (var conn = DbConnectionHelper.OpenMySqlConnection())
            using (var cmd = new MySqlCommand(sql, conn))
            {
                cmd.Parameters.AddWithValue("@ProgressId", progressId);
                using (var reader = cmd.ExecuteReader())
                {
                    return reader.Read() ? MapProgressView(reader) : null;
                }
            }
        }

        /// <summary>
        /// Retrieves completed topic rows awaiting Junior or Senior reconciliation.
        /// </summary>
        /// <remarks>
        /// Called from: BLProgress.GetPendingReconciliations()
        /// </remarks>
        /// <returns>List of pending dtoProgressView items.</returns>
        public static List<dtoProgressView> GetPendingReconciliations()
        {
            var list = new List<dtoProgressView>();
            string sql = $"{ProgressSelectColumns}\n{BaseActiveFrom}\nAND p.status = 'Completed' AND (p.jr_reconcile = 'Pending' OR (p.jr_reconcile = 'Approved' AND p.sr_reconcile = 'Pending'))\nORDER BY p.progress_id;";

            using (var conn = DbConnectionHelper.OpenMySqlConnection())
            using (var cmd = new MySqlCommand(sql, conn))
            using (var reader = cmd.ExecuteReader())
            {
                while (reader.Read())
                {
                    list.Add(MapProgressView(reader));
                }
            }

            return list;
        }

        /// <summary>
        /// Computes 2-dimensional GROUP BY completion % across Member x Module dimensions.
        /// </summary>
        /// <remarks>
        /// Called from: BLProgress.GetDashboardReport()
        /// </remarks>
        /// <returns>List of dtoDashboardSummary analytics rows.</returns>
        public static List<dtoDashboardSummary> GetDashboardMemberByModule()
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

            using (var conn = DbConnectionHelper.OpenMySqlConnection())
            using (var cmd = new MySqlCommand(sql, conn))
            using (var reader = cmd.ExecuteReader())
            {
                int pctIdx = reader.GetOrdinal("completion_percent");
                while (reader.Read())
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
            }

            return list;
        }

        /// <summary>
        /// Binds optional SQL filter parameters cleanly onto a MySqlCommand.
        /// </summary>
        private static void BindProgressFilterParams(MySqlCommand cmd, int? memberId, string? status, string? search)
        {
            if (memberId.HasValue) cmd.Parameters.AddWithValue("@MemberId", memberId.Value);
            if (!string.IsNullOrWhiteSpace(status)) cmd.Parameters.AddWithValue("@Status", status!.Trim());
            if (!string.IsNullOrWhiteSpace(search)) cmd.Parameters.AddWithValue("@Search", $"%{search!.Trim()}%");
        }

        /// <summary>
        /// Maps a data reader row to dtoProgressView.
        /// </summary>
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
