// Module Name: DbDiscussion.cs
// Purpose: Async parameterized SQL JOIN queries for threaded batch/topic discussions.
// Description: Registered as Scoped in DI; returns ordered parent threads and replies.
// Author: Milan Bhadarka

using MySql.Data.MySqlClient;
using TrainingTrackerApiCore.Models.DTO;

namespace TrainingTrackerApiCore.DB
{
    /// <summary>
    /// Executes async MySQL queries retrieving threaded doubt discussions.
    /// </summary>
    public class DbDiscussion
    {
        private readonly DbConnectionHelper _connHelper;

        /// <summary>
        /// Initializes DbDiscussion with DI-injected connection factory.
        /// </summary>
        /// <param name="connHelper">MySQL connection factory.</param>
        public DbDiscussion(DbConnectionHelper connHelper)
        {
            _connHelper = connHelper;
        }

        /// <summary>
        /// Retrieves active discussions optionally filtered by batch ID.
        /// </summary>
        /// <remarks>
        /// Called from: BLDiscussion.GetThreadsAsync()
        /// Process Logic:
        /// 1. Joins discussions with batches, topics (LEFT JOIN), members, and roles.
        /// 2. Orders parent threads and replies together using COALESCE(parent_id, discussion_id).
        /// </remarks>
        /// <param name="batchId">Optional batch ID filter.</param>
        /// <returns>List of ordered dtoDiscussionView entries.</returns>
        public async Task<List<dtoDiscussionView>> GetDiscussionThreadsAsync(int? batchId = null)
        {
            var list = new List<dtoDiscussionView>();

            string sql = @"
SELECT
    d.discussion_id,
    d.parent_id,
    b.batch_name,
    t.topic_name,
    m.member_name,
    r.role_name,
    d.message,
    d.created_at
FROM discussions d
JOIN batches b ON d.batch_id = b.batch_id
LEFT JOIN topics t ON d.topic_id = t.topic_id
JOIN members m ON d.member_id = m.member_id
JOIN roles r ON m.role_id = r.role_id
WHERE d.is_active = 1";

            if (batchId.HasValue)
            {
                sql += " AND d.batch_id = @BatchId";
            }

            sql += " ORDER BY COALESCE(d.parent_id, d.discussion_id), d.discussion_id;";

            using var conn = await _connHelper.OpenMySqlConnectionAsync();
            using var cmd = new MySqlCommand(sql, conn);
            if (batchId.HasValue)
            {
                cmd.Parameters.AddWithValue("@BatchId", batchId.Value);
            }

            using var reader = (MySqlDataReader)await cmd.ExecuteReaderAsync();
            int topicIdx = reader.GetOrdinal("topic_name");
            int parentIdx = reader.GetOrdinal("parent_id");

            while (await reader.ReadAsync())
            {
                list.Add(new dtoDiscussionView
                {
                    DiscussionId = reader.GetInt32("discussion_id"),
                    ParentId = reader.IsDBNull(parentIdx) ? null : reader.GetInt32(parentIdx),
                    BatchName = reader.GetString("batch_name"),
                    TopicName = reader.IsDBNull(topicIdx) ? null : reader.GetString(topicIdx),
                    AuthorName = reader.GetString("member_name"),
                    AuthorRole = reader.GetString("role_name"),
                    Message = reader.GetString("message"),
                    CreatedAt = reader.GetDateTime("created_at")
                });
            }

            return list;
        }
    }
}
