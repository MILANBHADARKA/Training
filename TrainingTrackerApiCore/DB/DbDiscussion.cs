// Module Name: DbDiscussion.cs
// Purpose: Async parameterized SQL JOIN queries for threaded batch/topic discussions.
// Description: Supports batch/topic scoping, edited flag detection, and preserving reply threads
//              by rendering soft-deleted parent posts as '[Message deleted]'.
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
        /// Retrieves discussion threads optionally filtered by batch ID and topic ID.
        /// </summary>
        /// <remarks>
        /// Called from: BLDiscussion.GetThreadsAsync()
        /// Process Logic:
        /// 1. Returns all active messages plus soft-deleted parent messages that still have active replies.
        /// 2. Masks deleted message text with '[Message deleted]' while preserving thread structure.
        /// 3. Flags edited posts when updated_at is strictly later than created_at.
        /// </remarks>
        /// <param name="batchId">Optional batch ID filter.</param>
        /// <param name="topicId">Optional topic ID filter.</param>
        /// <returns>List of ordered dtoDiscussionView entries.</returns>
        public async Task<List<dtoDiscussionView>> GetDiscussionThreadsAsync(int? batchId = null, int? topicId = null)
        {
            var list = new List<dtoDiscussionView>();

            string sql = @"
SELECT
    d.discussion_id,
    d.batch_id,
    d.topic_id,
    d.parent_id,
    d.member_id,
    b.batch_name,
    t.topic_name,
    m.member_name,
    r.role_name,
    d.message,
    d.is_active,
    d.created_at,
    d.updated_at
FROM discussions d
JOIN batches b ON d.batch_id = b.batch_id
LEFT JOIN topics t ON d.topic_id = t.topic_id
JOIN members m ON d.member_id = m.member_id
JOIN roles r ON m.role_id = r.role_id
WHERE (
    d.is_active = 1
    OR (d.parent_id IS NULL AND EXISTS (
        SELECT 1 FROM discussions child WHERE child.parent_id = d.discussion_id AND child.is_active = 1
    ))
)";

            if (batchId.HasValue)
            {
                sql += " AND d.batch_id = @BatchId";
            }

            if (topicId.HasValue)
            {
                sql += " AND d.topic_id = @TopicId";
            }

            sql += " ORDER BY COALESCE(d.parent_id, d.discussion_id), d.discussion_id;";

            using var conn = await _connHelper.OpenMySqlConnectionAsync();
            using var cmd = new MySqlCommand(sql, conn);
            if (batchId.HasValue) cmd.Parameters.AddWithValue("@BatchId", batchId.Value);
            if (topicId.HasValue) cmd.Parameters.AddWithValue("@TopicId", topicId.Value);

            using var reader = (MySqlDataReader)await cmd.ExecuteReaderAsync();
            int topicIdIdx = reader.GetOrdinal("topic_id");
            int topicNameIdx = reader.GetOrdinal("topic_name");
            int parentIdx = reader.GetOrdinal("parent_id");

            while (await reader.ReadAsync())
            {
                bool isActive = reader.GetBoolean("is_active");
                DateTime createdAt = reader.GetDateTime("created_at");
                DateTime updatedAt = reader.GetDateTime("updated_at");

                list.Add(new dtoDiscussionView
                {
                    DiscussionId = reader.GetInt32("discussion_id"),
                    BatchId = reader.GetInt32("batch_id"),
                    TopicId = reader.IsDBNull(topicIdIdx) ? null : reader.GetInt32(topicIdIdx),
                    ParentId = reader.IsDBNull(parentIdx) ? null : reader.GetInt32(parentIdx),
                    MemberId = reader.GetInt32("member_id"),
                    BatchName = reader.GetString("batch_name"),
                    TopicName = reader.IsDBNull(topicNameIdx) ? null : reader.GetString(topicNameIdx),
                    AuthorName = reader.GetString("member_name"),
                    AuthorRole = reader.GetString("role_name"),
                    Message = isActive ? reader.GetString("message") : "[Message deleted]",
                    IsDeleted = !isActive,
                    IsEdited = isActive && updatedAt > createdAt.AddSeconds(1),
                    CreatedAt = createdAt,
                    UpdatedAt = updatedAt
                });
            }

            return list;
        }
    }
}
