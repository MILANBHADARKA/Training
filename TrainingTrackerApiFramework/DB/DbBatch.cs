// Module Name: DbBatch.cs
// Purpose: Custom parameterized SQL queries for batch-module mappings.
// Description: Retrieves active modules assigned to a batch along with active topic counts.
// Author: Milan Bhadarka

using System.Collections.Generic;
using MySql.Data.MySqlClient;
using TrainingTrackerApiFramework.Models.DTO;

namespace TrainingTrackerApiFramework.DB
{
    /// <summary>
    /// Executes custom MySQL queries for training batch module mappings.
    /// </summary>
    public static class DbBatch
    {
        /// <summary>
        /// Retrieves active modules assigned to a batch along with active topic counts.
        /// </summary>
        /// <remarks>
        /// Called from: BLBatch.GetBatchModules()
        /// </remarks>
        /// <param name="batchId">Target batch ID.</param>
        /// <returns>List of dtoBatchModuleView records.</returns>
        public static List<dtoBatchModuleView> GetBatchModules(int batchId)
        {
            var list = new List<dtoBatchModuleView>();
            const string sql = @"
SELECT
    bm.batch_module_id,
    bm.batch_id,
    mo.module_id,
    mo.module_name,
    mo.description,
    bm.assigned_at,
    COUNT(CASE WHEN t.is_active = 1 THEN t.topic_id END) AS topic_count
FROM batch_modules bm
JOIN modules mo ON bm.module_id = mo.module_id
LEFT JOIN topics t ON mo.module_id = t.module_id
WHERE bm.batch_id = @BatchId AND mo.is_active = 1
GROUP BY bm.batch_module_id, bm.batch_id, mo.module_id, mo.module_name, mo.description, bm.assigned_at
ORDER BY mo.module_id;";

            using (var conn = DbConnectionHelper.OpenMySqlConnection())
            using (var cmd = new MySqlCommand(sql, conn))
            {
                cmd.Parameters.AddWithValue("@BatchId", batchId);
                using (var reader = cmd.ExecuteReader())
                {
                    int descIdx = reader.GetOrdinal("description");
                    int assignedIdx = reader.GetOrdinal("assigned_at");

                    while (reader.Read())
                    {
                        list.Add(new dtoBatchModuleView
                        {
                            BatchModuleId = reader.GetInt32("batch_module_id"),
                            BatchId = reader.GetInt32("batch_id"),
                            ModuleId = reader.GetInt32("module_id"),
                            ModuleName = reader.GetString("module_name"),
                            Description = reader.IsDBNull(descIdx) ? null : reader.GetString(descIdx),
                            TopicCount = reader.GetInt32("topic_count"),
                            AssignedAt = reader.IsDBNull(assignedIdx) ? null : reader.GetDateTime(assignedIdx)
                        });
                    }
                }
            }

            return list;
        }
    }
}
