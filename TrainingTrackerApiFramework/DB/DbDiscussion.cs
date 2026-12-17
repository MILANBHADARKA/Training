// Module Name: DbDiscussion.cs
// Purpose: Parameterized SQL queries for threaded batch/topic doubt discussions.
// Description: Joins discussions with batches, optional topics, members, and roles so frontend
//              grids or thread views receive flattened parent/reply metadata.
// Author: Milan Bhadarka

using System.Collections.Generic;
using MySql.Data.MySqlClient;
using TrainingTrackerApiFramework.Models.DTO;

namespace TrainingTrackerApiFramework.DB
{
    /// <summary>
    /// Executes MySQL queries retrieving discussion questions and threaded replies.
    /// </summary>
    public static class DbDiscussion
    {
        /// <summary>
        /// Retrieves active discussion threads optionally filtered by batch ID.
        /// </summary>
        /// <remarks>
        /// Called from: BLDiscussion.GetDiscussions()
        /// Process Logic:
        /// 1. Joins discussions with batches, topics, members, and roles.
        /// 2. Orders parent threads and replies sequentially.
        /// </remarks>
        /// <param name="batchId">Optional batch ID filter.</param>
        /// <returns>List of dtoDiscussionView records.</returns>
        public static List<dtoDiscussionView> GetDiscussionThreads(int? batchId = null)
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

            using (var conn = DbConnectionHelper.OpenMySqlConnection())
            using (var cmd = new MySqlCommand(sql, conn))
            {
                if (batchId.HasValue)
                {
                    cmd.Parameters.AddWithValue("@BatchId", batchId.Value);
                }

                using (var reader = cmd.ExecuteReader())
                {
                    int topicIdx = reader.GetOrdinal("topic_name");
                    int parentIdx = reader.GetOrdinal("parent_id");

                    while (reader.Read())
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
                }
            }

            return list;
        }
    }
}
