// Module Name: DbBatch.cs
// Purpose: Async parameterized MySQL queries for batch-module assignments.
// Description: Injected via DI as Scoped; retrieves active modules assigned to a batch with topic counts.
// Author: Milan Bhadarka

using MySql.Data.MySqlClient;
using TrainingTrackerApiCore.Models.DTO;

namespace TrainingTrackerApiCore.DB
{
    /// <summary>
    /// Executes async custom MySQL queries for batch module mappings.
    /// </summary>
    public class DbBatch
    {
        private readonly DbConnectionHelper _connHelper;

        /// <summary>
        /// Initializes DbBatch with DI-injected connection factory.
        /// </summary>
        /// <param name="connHelper">MySQL connection factory.</param>
        public DbBatch(DbConnectionHelper connHelper)
        {
            _connHelper = connHelper;
        }

        /// <summary>
        /// Retrieves all active modules assigned to a specific batch along with active topic counts.
        /// </summary>
        /// <remarks>
        /// Called from: BLBatch.GetBatchModulesAsync()
        /// Process Logic:
        /// 1. Joins batch_modules with active modules and counts active child topics.
        /// </remarks>
        /// <param name="batchId">Target batch ID.</param>
        /// <returns>List of dtoBatchModuleView entries.</returns>
        public async Task<List<dtoBatchModuleView>> GetBatchModulesAsync(int batchId)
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

            using var conn = await _connHelper.OpenMySqlConnectionAsync();
            using var cmd = new MySqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@BatchId", batchId);

            using var reader = (MySqlDataReader)await cmd.ExecuteReaderAsync();
            int descIdx = reader.GetOrdinal("description");
            int assignedIdx = reader.GetOrdinal("assigned_at");

            while (await reader.ReadAsync())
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

            return list;
        }
    }
}
