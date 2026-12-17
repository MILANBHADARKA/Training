// Module Name: DbProgress.cs
// Purpose: Parameterized SQL JOINs, DevExtreme server-side paging, and 2D GROUP BY dashboard queries.
// Description: Handles multi-table MySQL queries for joined progress rows, pending reconciliation queues,
//              server-side filtered/sorted/paged grids, and Member x Module completion percentages.
// Author: Milan Bhadarka

using System;
using System.Collections.Generic;
using MySql.Data.MySqlClient;
using TrainingTrackerApiFramework.Models.DTO;

namespace TrainingTrackerApiFramework.DB
{
    /// <summary>
    /// Executes custom multi-table progress queries, server-side paging, and GROUP BY aggregations.
    /// </summary>
    public static class DbProgress
    {
        /// <summary>
        /// Retrieves server-side filtered, sorted, and paged joined progress rows for DevExtreme DataGrid.
        /// </summary>
        /// <remarks>
        /// Called from: BLProgress.GetPagedProgress()
        /// Process Logic:
        /// 1. Applies optional memberId (for Trainee scoping), status filter, and text search filter.
        /// 2. Maps sortBy through an explicit column whitelist to prevent SQL injection.
        /// 3. Computes total matching row count and retrieves requested page via LIMIT/OFFSET.
        /// </remarks>
        /// <param name="page">1-based page number.</param>
        /// <param name="pageSize">Records per page.</param>
        /// <param name="memberId">Optional member ID filter.</param>
        /// <param name="status">Optional progress status filter.</param>
        /// <param name="search">Optional search term across member, module, or topic names.</param>
        /// <param name="sortBy">Allowed sort key.</param>
        /// <param name="sortDesc">Sort direction flag.</param>
        /// <returns>Paged result of dtoProgressView.</returns>
        public static dtoPagedResult<dtoProgressView> GetPagedProgress(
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

            var extraFilters = new List<string>();
            if (memberId.HasValue)
            {
                extraFilters.Add("p.member_id = @MemberId");
            }
            if (!string.IsNullOrWhiteSpace(status))
            {
                extraFilters.Add("p.status = @Status");
            }
            if (!string.IsNullOrWhiteSpace(search))
            {
                extraFilters.Add("(m.member_name LIKE @Search OR mo.module_name LIKE @Search OR t.topic_name LIKE @Search)");
            }

            string whereSql = extraFilters.Count > 0 ? baseFrom + " AND " + string.Join(" AND ", extraFilters) : baseFrom;

            long totalCount;
            var items = new List<dtoProgressView>();

            using (var conn = DbConnectionHelper.OpenMySqlConnection())
            {
                string countSql = $"SELECT COUNT(*) {whereSql};";
                using (var countCmd = new MySqlCommand(countSql, conn))
                {
                    BindProgressFilterParams(countCmd, memberId, status, search);
                    totalCount = Convert.ToInt64(countCmd.ExecuteScalar());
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
                    BindProgressFilterParams(dataCmd, memberId, status, search);
                    dataCmd.Parameters.AddWithValue("@PageSize", pageSize);
                    dataCmd.Parameters.AddWithValue("@Offset", offset);

                    using (var reader = dataCmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            items.Add(MapProgressView(reader));
                        }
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
        /// Called from: BLProgress.GetPendingReconciliations()
        /// Process Logic:
        /// 1. Queries completed progress entries where jr_reconcile or sr_reconcile is 'Pending'.
        /// </remarks>
        /// <returns>List of dtoProgressView awaiting reconciliation.</returns>
        public static List<dtoProgressView> GetPendingReconciliations()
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
        /// Process Logic:
        /// 1. Joins active trainees with their batch_modules, modules, topics, and LEFT JOINs progress.
        /// 2. Aggregates COUNT, SUM, and ROUND completion percentage grouped by member and module.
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
LEFT JOIN progress p ON p.member_id = m.member_id AND p.topic_id = t.topic_id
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
            if (memberId.HasValue)
            {
                cmd.Parameters.AddWithValue("@MemberId", memberId.Value);
            }
            if (!string.IsNullOrWhiteSpace(status))
            {
                cmd.Parameters.AddWithValue("@Status", status!.Trim());
            }
            if (!string.IsNullOrWhiteSpace(search))
            {
                cmd.Parameters.AddWithValue("@Search", $"%{search!.Trim()}%");
            }
        }

        /// <summary>
        /// Maps a data reader row to dtoProgressView.
        /// </summary>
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
