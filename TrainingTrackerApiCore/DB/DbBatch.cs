// Module Name: DbBatch.cs
// Purpose: Async parameterized SQL queries for server-side batch paging, sorting, and filtering.
// Description: Injected via DI as Scoped, uses strict ORDER BY column whitelisting to prevent SQL injection.
// Author: Milan Bhadarka

using MySql.Data.MySqlClient;
using TrainingTrackerApiCore.Models.DTO;
using TrainingTrackerApiCore.Models.POCO;

namespace TrainingTrackerApiCore.DB
{
    /// <summary>
    /// Executes async custom MySQL queries for batch pagination.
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
        /// Retrieves a server-side filtered, sorted, and paginated slice of active batches.
        /// </summary>
        /// <remarks>
        /// Called from: BLBatch.GetPagedBatchesAsync()
        /// Process Logic:
        /// 1. Clamps page/pageSize bounds and maps sortBy through an explicit column whitelist.
        /// 2. Executes COUNT(*) and LIMIT/OFFSET parameterized SQL queries.
        /// 3. Materializes rows into dtoPagedResult&lt;Batch&gt;.
        /// </remarks>
        /// <param name="page">1-based page number.</param>
        /// <param name="pageSize">Records per page (clamped 1..100).</param>
        /// <param name="search">Optional batch name LIKE filter.</param>
        /// <param name="sortBy">Sort key (batchId, batchName, startDate, endDate).</param>
        /// <param name="sortDesc">Sort descending flag.</param>
        /// <returns>Paged batch result DTO.</returns>
        public async Task<dtoPagedResult<Batch>> GetPagedBatchesAsync(
            int page,
            int pageSize,
            string? search,
            string? sortBy,
            bool sortDesc)
        {
            page = page < 1 ? 1 : page;
            pageSize = pageSize < 1 ? 10 : (pageSize > 100 ? 100 : pageSize);
            int offset = (page - 1) * pageSize;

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

            using (var conn = await _connHelper.OpenMySqlConnectionAsync())
            {
                using (var countCmd = new MySqlCommand($"SELECT COUNT(*) FROM batches {whereClause};", conn))
                {
                    if (!string.IsNullOrWhiteSpace(search))
                    {
                        countCmd.Parameters.AddWithValue("@Search", $"%{search.Trim()}%");
                    }
                    totalCount = Convert.ToInt64(await countCmd.ExecuteScalarAsync());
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
                        dataCmd.Parameters.AddWithValue("@Search", $"%{search.Trim()}%");
                    }
                    dataCmd.Parameters.AddWithValue("@PageSize", pageSize);
                    dataCmd.Parameters.AddWithValue("@Offset", offset);

                    using var reader = (MySqlDataReader)await dataCmd.ExecuteReaderAsync();
                    int endIdx = reader.GetOrdinal("end_date");
                    while (await reader.ReadAsync())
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
