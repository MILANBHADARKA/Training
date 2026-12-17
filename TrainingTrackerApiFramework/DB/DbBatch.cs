// Module Name: DbBatch.cs
// Purpose: Custom parameterized SQL queries for server-side batch paging, filtering, and sorting.
// Description: Supports DevExtreme DataGrid server-side operations by dynamically building safe
//              whitelisted ORDER BY clauses and parameterized LIKE/LIMIT/OFFSET MySQL queries.
// Author: Milan Bhadarka

using System;
using System.Collections.Generic;
using MySql.Data.MySqlClient;
using TrainingTrackerApiFramework.Models.DTO;
using TrainingTrackerApiFramework.Models.POCO;

namespace TrainingTrackerApiFramework.DB
{
    /// <summary>
    /// Executes custom MySQL queries for training batch reporting and server-side pagination.
    /// </summary>
    public static class DbBatch
    {
        /// <summary>
        /// Retrieves a server-side filtered, sorted, and paginated slice of active batches.
        /// </summary>
        /// <remarks>
        /// Called from: BLBatch.GetPagedBatches()
        /// Process Logic:
        /// 1. Validates page/pageSize bounds and maps sortBy through a strict SQL-injection-safe whitelist.
        /// 2. Queries total matching row count via parameterized COUNT(*).
        /// 3. Queries current page slice via LIMIT @PageSize OFFSET @Offset.
        /// 4. Returns populated dtoPagedResult of Batch.
        /// </remarks>
        /// <param name="page">1-based page index.</param>
        /// <param name="pageSize">Maximum items per page.</param>
        /// <param name="search">Optional batch name filter.</param>
        /// <param name="sortBy">Sort column key (batchId, batchName, startDate).</param>
        /// <param name="sortDesc">True for descending order.</param>
        /// <returns>Paged slice and pagination metadata.</returns>
        public static dtoPagedResult<Batch> GetPagedBatches(int page, int pageSize, string? search, string? sortBy, bool sortDesc)
        {
            page = page < 1 ? 1 : page;
            pageSize = pageSize < 1 ? 10 : (pageSize > 100 ? 100 : pageSize);
            int offset = (page - 1) * pageSize;

            // Whitelist allowed ORDER BY columns to eliminate SQL injection risk
            string orderColumn = (sortBy ?? string.Empty).ToLowerInvariant() switch
            {
                "batchname" => "batch_name",
                "startdate" => "start_date",
                "enddate" => "end_date",
                _ => "batch_id"
            };
            string direction = sortDesc ? "DESC" : "ASC";

            string whereClause = "WHERE is_active = 1";
            if (!string.IsNullOrWhiteSpace(search))
            {
                whereClause += " AND batch_name LIKE @Search";
            }

            long totalCount;
            var items = new List<Batch>();

            using (var conn = DbConnectionHelper.OpenMySqlConnection())
            {
                string countSql = $"SELECT COUNT(*) FROM batches {whereClause};";
                using (var countCmd = new MySqlCommand(countSql, conn))
                {
                    if (!string.IsNullOrWhiteSpace(search))
                    {
                        countCmd.Parameters.AddWithValue("@Search", $"%{search!.Trim()}%");
                    }
                    totalCount = Convert.ToInt64(countCmd.ExecuteScalar());
                }

                string dataSql = $@"
SELECT batch_id, batch_name, start_date, end_date, is_active, created_at, updated_at
FROM batches
{whereClause}
ORDER BY {orderColumn} {direction}
LIMIT @PageSize OFFSET @Offset;";

                using (var dataCmd = new MySqlCommand(dataSql, conn))
                {
                    if (!string.IsNullOrWhiteSpace(search))
                    {
                        dataCmd.Parameters.AddWithValue("@Search", $"%{search!.Trim()}%");
                    }
                    dataCmd.Parameters.AddWithValue("@PageSize", pageSize);
                    dataCmd.Parameters.AddWithValue("@Offset", offset);

                    using (var reader = dataCmd.ExecuteReader())
                    {
                        int endIdx = reader.GetOrdinal("end_date");
                        while (reader.Read())
                        {
                            items.Add(new Batch
                            {
                                BatchId = reader.GetInt32("batch_id"),
                                BatchName = reader.GetString("batch_name"),
                                StartDate = reader.GetDateTime("start_date"),
                                EndDate = reader.IsDBNull(endIdx) ? null : reader.GetDateTime(endIdx),
                                IsActive = reader.GetBoolean("is_active"),
                                CreatedAt = reader.GetDateTime("created_at"),
                                UpdatedAt = reader.GetDateTime("updated_at")
                            });
                        }
                    }
                }
            }

            return new dtoPagedResult<Batch>
            {
                TotalCount = totalCount,
                Page = page,
                PageSize = pageSize,
                TotalPages = (int)Math.Ceiling((double)totalCount / pageSize),
                Items = items
            };
        }
    }
}
