// Module Name: DbProgress.cs
// Purpose: Custom parameterized MySQL queries for progress listings and 2D GROUP BY dashboards.
// Description: Uses native MySqlConnection and parameterized SQL queries for joined member-topic
//              progress views, pending reconciliation queues, and Member x Module completion analytics.
// Author: Milan Bhadarka

using System;
using System.Collections.Generic;
using MySql.Data.MySqlClient;
using TrainingTrackerCSharpDemo.Models.DTO;

namespace TrainingTrackerCSharpDemo.DB
{
    /// <summary>
    /// Executes custom multi-table JOIN and GROUP BY SQL queries against progress records.
    /// </summary>
    public static class DbProgress
    {
        /// <summary>
        /// Retrieves joined progress records optionally filtered by trainee member ID.
        /// </summary>
        /// <remarks>
        /// Called from: BLProgress.GetProgressList()
        /// Process Logic:
        /// 1. Opens MySqlConnection and executes parameterized JOIN across progress, members, topics, and modules.
        /// 2. Filters active records and optional memberId.
        /// 3. Maps DataReader rows into List of dtoProgressView.
        /// </remarks>
        /// <param name="memberId">Optional member ID filter (null returns all members).</param>
        /// <returns>List of dtoProgressView entries.</returns>
        public static List<dtoProgressView> GetProgressDetails(int? memberId = null)
        {
            var list = new List<dtoProgressView>();

            string sql = @"
SELECT
    p.progress_id,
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
WHERE m.is_active = 1 AND t.is_active = 1 AND mo.is_active = 1";

            if (memberId.HasValue)
            {
                sql += " AND p.member_id = @MemberId";
            }

            sql += " ORDER BY m.member_name, mo.module_id, t.topic_id;";

            using (var conn = DbConnectionHelper.OpenMySqlConnection())
            using (var cmd = new MySqlCommand(sql, conn))
            {
                if (memberId.HasValue)
                {
                    cmd.Parameters.AddWithValue("@MemberId", memberId.Value);
                }

                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        list.Add(MapProgressView(reader));
                    }
                }
            }

            return list;
        }

        /// <summary>
        /// Retrieves completed topic records awaiting Junior or Senior reconciliation.
        /// </summary>
        /// <remarks>
        /// Called from: BLProgress.GetPendingReconciliations()
        /// Process Logic:
        /// 1. Queries completed records where jr_reconcile or sr_reconcile is still 'Pending'.
        /// 2. Maps joined rows into dtoProgressView list.
        /// </remarks>
        /// <returns>List of progress records awaiting review.</returns>
        public static List<dtoProgressView> GetPendingReconciliations()
        {
            var list = new List<dtoProgressView>();

            const string sql = @"
SELECT
    p.progress_id,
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
WHERE p.status = 'Completed'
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
        /// Aggregates completion percentages and hours spent using 2-dimensional GROUP BY (Member x Module).
        /// </summary>
        /// <remarks>
        /// Called from: BLProgress.GetDashboardReport()
        /// Process Logic:
        /// 1. Executes JOIN across members, batches, batch_modules, modules, topics, and LEFT JOIN progress.
        /// 2. Aggregates COUNT, SUM, and completion percentage grouped by Member and Module.
        /// 3. Ensures trainees with unstarted topics accurately reflect 0% rather than disappearing.
        /// </remarks>
        /// <returns>List of dtoDashboardSummary rows.</returns>
        public static List<dtoDashboardSummary> GetDashboardMemberByModule()
        {
            var summaries = new List<dtoDashboardSummary>();

            const string sql = @"
SELECT
    m.member_name AS group_label,
    mo.module_name AS secondary_label,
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
                while (reader.Read())
                {
                    summaries.Add(new dtoDashboardSummary
                    {
                        GroupLabel = reader.GetString("group_label"),
                        SecondaryLabel = reader.GetString("secondary_label"),
                        TotalTopics = reader.GetInt32("total_topics"),
                        CompletedTopics = reader.GetInt32("completed_topics"),
                        SrApprovedTopics = reader.GetInt32("sr_approved_topics"),
                        TotalHoursSpent = reader.GetDecimal("total_hours_spent"),
                        TotalTargetHours = reader.GetDecimal("total_target_hours"),
                        CompletionPercent = reader.IsDBNull(reader.GetOrdinal("completion_percent"))
                            ? 0m
                            : reader.GetDecimal("completion_percent")
                    });
                }
            }

            return summaries;
        }

        /// <summary>
        /// Maps a MySqlDataReader row into a dtoProgressView read model.
        /// </summary>
        /// <remarks>
        /// Called from: GetProgressDetails, GetPendingReconciliations
        /// Process Logic:
        /// 1. Extracts strongly typed column values from active row.
        /// 2. Returns populated dtoProgressView.
        /// </remarks>
        /// <param name="reader">Active MySqlDataReader positioned at a valid row.</param>
        /// <returns>Mapped dtoProgressView instance.</returns>
        private static dtoProgressView MapProgressView(MySqlDataReader reader)
        {
            return new dtoProgressView
            {
                ProgressId = reader.GetInt32("progress_id"),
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
