// Module Name: BLBatch.cs
// Purpose: DI-ready business logic for training batches, V2 enrichment, paging, and assignments.
// Description: Uses IMemoryCache, OrmLite transactions, DbBatch async pagination, and the 6-stage
//              company BL lifecycle.
// Author: Milan Bhadarka

using System.Data;
using Microsoft.Extensions.Caching.Memory;
using ServiceStack.OrmLite;
using TrainingTrackerApiCore.DB;
using TrainingTrackerApiCore.Helpers;
using TrainingTrackerApiCore.Models.DTO;
using TrainingTrackerApiCore.Models.POCO;

namespace TrainingTrackerApiCore.BL
{
    /// <summary>
    /// Manages training batch CRUD, V2 projection, caching, and module assignment logic (Scoped DI).
    /// </summary>
    public class BLBatch
    {
        private const string AllBatchesCacheKey = "core_batches_all_active";

        private readonly DbConnectionHelper _connHelper;
        private readonly DbBatch _dbBatch;
        private readonly IMemoryCache _cache;
        private readonly ValidationHelper _validator;

        /// <summary>
        /// Initializes BLBatch with DI-managed connection factory, DbBatch, IMemoryCache, and validator.
        /// </summary>
        /// <param name="connHelper">Connection factory for OrmLite access.</param>
        /// <param name="dbBatch">Async parameterized SQL helper for batch paging.</param>
        /// <param name="cache">In-memory cache for active batch list.</param>
        /// <param name="validator">DataAnnotations DTO validator.</param>
        public BLBatch(
            DbConnectionHelper connHelper,
            DbBatch dbBatch,
            IMemoryCache cache,
            ValidationHelper validator)
        {
            _connHelper = connHelper;
            _dbBatch = dbBatch;
            _cache = cache;
            _validator = validator;
        }

        /// <summary>
        /// Retrieves all active batches using a 60-second IMemoryCache entry.
        /// </summary>
        /// <remarks>
        /// Called from: CLBatchController.GetAll()
        /// Process Logic:
        /// 1. Returns cached active batch list if available.
        /// 2. Otherwise queries MySQL via OrmLite and caches for 60 seconds.
        /// </remarks>
        /// <returns>List of active Batch POCOs.</returns>
        public List<Batch> GetAllActive()
        {
            return _cache.GetOrCreate(AllBatchesCacheKey, entry =>
            {
                entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(60);
                using var db = _connHelper.OpenOrmLiteConnection();
                return db.Select<Batch>(b => b.IsActive);
            }) ?? new List<Batch>();
        }

        /// <summary>
        /// Builds enriched Version 2.0 batch projections including trainee counts and module counts.
        /// </summary>
        /// <remarks>
        /// Called from: CLBatchV2Controller.GetAllV2()
        /// Process Logic:
        /// 1. Loads batches, active trainees, and batch_modules mappings.
        /// 2. Projects each batch into dtoBatchV2 with computed BatchCode and StatusLabel.
        /// </remarks>
        /// <returns>List of enriched dtoBatchV2 records.</returns>
        public List<dtoBatchV2> GetAllBatchesV2()
        {
            using var db = _connHelper.OpenOrmLiteConnection();
            var batches = db.Select<Batch>();
            var trainees = db.Select<Member>(m => m.IsActive && m.RoleId == 3);
            var mappings = db.Select<BatchModule>();

            return batches.Select(b => new dtoBatchV2
            {
                BatchId = b.BatchId,
                BatchName = b.BatchName,
                BatchCode = $"BATCH-{b.BatchId:D4}",
                TotalTrainees = trainees.Count(t => t.BatchId == b.BatchId),
                AssignedModulesCount = mappings.Count(bm => bm.BatchId == b.BatchId),
                StartDate = b.StartDate,
                EndDate = b.EndDate,
                StatusLabel = !b.IsActive
                    ? "Archived"
                    : (b.EndDate.HasValue && b.EndDate.Value.Date < DateTime.Today ? "Completed" : "Active - In Progress"),
                ApiVersion = "v2.0"
            }).ToList();
        }

        /// <summary>
        /// Retrieves a single active batch by primary key.
        /// </summary>
        /// <remarks>
        /// Called from: CLBatchController.GetById()
        /// </remarks>
        /// <param name="id">Batch ID.</param>
        /// <returns>Active Batch POCO.</returns>
        public Batch GetById(int id)
        {
            using var db = _connHelper.OpenOrmLiteConnection();
            var batch = db.Single<Batch>(b => b.BatchId == id && b.IsActive);
            if (batch == null)
            {
                throw new KeyNotFoundException($"Batch ID {id} was not found.");
            }
            return batch;
        }

        /// <summary>
        /// Retrieves server-side paged, filtered, and sorted active batches.
        /// </summary>
        /// <remarks>
        /// Called from: CLBatchController.GetPaged()
        /// Process Logic:
        /// 1. Delegates parameterized SQL LIMIT/OFFSET query to DbBatch.GetPagedBatchesAsync().
        /// </remarks>
        /// <param name="page">1-based page number.</param>
        /// <param name="pageSize">Records per page.</param>
        /// <param name="search">Optional batch name filter.</param>
        /// <param name="sortBy">Sort key.</param>
        /// <param name="sortDesc">Sort descending flag.</param>
        /// <returns>Paged batch result DTO.</returns>
        public Task<dtoPagedResult<Batch>> GetPagedBatchesAsync(int page, int pageSize, string? search, string? sortBy, bool sortDesc)
        {
            return _dbBatch.GetPagedBatchesAsync(page, pageSize, search, sortBy, sortDesc);
        }

        /// <summary>
        /// Creates or updates a training batch through the transactional 6-stage BL lifecycle.
        /// </summary>
        /// <remarks>
        /// Called from: CLBatchController.CreateBatch(), CLBatchController.UpdateBatch()
        /// Process Logic:
        /// 1. ValidateBeforePresave(dto)
        /// 2. Presave(db, dto)
        /// 3. ValidateBeforeSave(db, batch)
        /// 4. Save(db, batch)
        /// 5. AfterSave(db, batch) -> invalidates batch cache
        /// </remarks>
        /// <param name="dto">Batch create/update DTO.</param>
        /// <returns>Saved Batch POCO.</returns>
        public Batch SaveBatch(dtoBatch dto)
        {
            ValidateBeforePresave(dto);

            using var db = _connHelper.OpenOrmLiteConnection();
            using var trans = db.OpenTransaction();
            Batch batch = Presave(db, dto);
            ValidateBeforeSave(db, batch);
            Save(db, batch);
            AfterSave(db, batch);
            trans.Commit();
            return batch;
        }

        /// <summary>
        /// Assigns a syllabus module to a batch and seeds Progress rows for enrolled trainees.
        /// </summary>
        /// <remarks>
        /// Called from: CLBatchController.AssignModule()
        /// Process Logic:
        /// 1. ValidateBeforePresave(dto) -> Presave(dto)
        /// 2. ValidateBeforeSave(db, mapping) -> verifies batch, module, and uniqueness
        /// 3. Save(db, mapping) -> inserts batch_modules row
        /// 4. AfterSave(db, mapping) -> seeds missing Progress rows for batch trainees
        /// </remarks>
        /// <param name="dto">Batch-module assignment DTO.</param>
        /// <returns>Saved BatchModule POCO.</returns>
        public BatchModule AssignModule(dtoAssignBatchModule dto)
        {
            ValidateBeforePresave(dto);
            BatchModule mapping = Presave(dto);

            using var db = _connHelper.OpenOrmLiteConnection();
            using var trans = db.OpenTransaction();
            ValidateBeforeSave(db, mapping);
            Save(db, mapping);
            AfterSave(db, mapping);
            trans.Commit();
            return mapping;
        }

        /// <summary>
        /// Stage 1 (Batch): Validates dtoBatch DataAnnotations and date range ordering.
        /// </summary>
        /// <remarks>
        /// Called from: BLBatch.SaveBatch()
        /// </remarks>
        /// <param name="dto">Batch DTO to validate.</param>
        public void ValidateBeforePresave(dtoBatch dto)
        {
            _validator.ValidateOrThrow(dto);
            if (dto.EndDate.HasValue && dto.EndDate.Value.Date < dto.StartDate.Date)
            {
                throw new ArgumentException("EndDate cannot be earlier than StartDate.");
            }
        }

        /// <summary>
        /// Stage 1 (Assign Module): Validates dtoAssignBatchModule DataAnnotations.
        /// </summary>
        /// <remarks>
        /// Called from: BLBatch.AssignModule()
        /// </remarks>
        /// <param name="dto">Assignment DTO to validate.</param>
        public void ValidateBeforePresave(dtoAssignBatchModule dto) => _validator.ValidateOrThrow(dto);

        /// <summary>
        /// Stage 2 (Batch): Loads existing batch for update or creates a new Batch POCO.
        /// </summary>
        /// <remarks>
        /// Called from: BLBatch.SaveBatch()
        /// </remarks>
        /// <param name="db">Active OrmLite transactional connection.</param>
        /// <param name="dto">Validated batch DTO.</param>
        /// <returns>Mapped Batch POCO ready to save.</returns>
        public Batch Presave(IDbConnection db, dtoBatch dto)
        {
            Batch? existing = dto.BatchId > 0 ? db.SingleById<Batch>(dto.BatchId) : null;
            if (dto.BatchId > 0 && (existing == null || !existing.IsActive))
            {
                throw new KeyNotFoundException($"Active Batch ID {dto.BatchId} was not found.");
            }

            Batch target = existing ?? new Batch { CreatedAt = DateTime.UtcNow, IsActive = true };
            target.BatchName = dto.BatchName.Trim();
            target.StartDate = dto.StartDate.Date;
            target.EndDate = dto.EndDate?.Date;
            target.UpdatedAt = DateTime.UtcNow;
            return target;
        }

        /// <summary>
        /// Stage 2 (Assign Module): Maps dtoAssignBatchModule to a BatchModule POCO.
        /// </summary>
        /// <remarks>
        /// Called from: BLBatch.AssignModule()
        /// </remarks>
        /// <param name="dto">Validated assignment DTO.</param>
        /// <returns>New BatchModule POCO.</returns>
        public BatchModule Presave(dtoAssignBatchModule dto)
        {
            return new BatchModule
            {
                BatchId = dto.BatchId,
                ModuleId = dto.ModuleId,
                AssignedAt = DateTime.UtcNow
            };
        }

        /// <summary>
        /// Stage 3 (Batch): Ensures BatchName uniqueness across batches.
        /// </summary>
        /// <remarks>
        /// Called from: BLBatch.SaveBatch()
        /// </remarks>
        /// <param name="db">Active OrmLite transactional connection.</param>
        /// <param name="batch">Prepared Batch POCO.</param>
        public void ValidateBeforeSave(IDbConnection db, Batch batch)
        {
            if (db.Exists<Batch>(b => b.BatchName == batch.BatchName && b.BatchId != batch.BatchId))
            {
                throw new InvalidOperationException($"Batch '{batch.BatchName}' already exists.");
            }
        }

        /// <summary>
        /// Stage 3 (Assign Module): Ensures batch/module exist and mapping is not duplicated.
        /// </summary>
        /// <remarks>
        /// Called from: BLBatch.AssignModule()
        /// </remarks>
        /// <param name="db">Active OrmLite transactional connection.</param>
        /// <param name="mapping">Prepared BatchModule POCO.</param>
        public void ValidateBeforeSave(IDbConnection db, BatchModule mapping)
        {
            if (!db.Exists<Batch>(b => b.BatchId == mapping.BatchId && b.IsActive))
                throw new KeyNotFoundException($"Active Batch ID {mapping.BatchId} was not found.");

            if (!db.Exists<Module>(m => m.ModuleId == mapping.ModuleId && m.IsActive))
                throw new KeyNotFoundException($"Active Module ID {mapping.ModuleId} was not found.");

            if (db.Exists<BatchModule>(bm => bm.BatchId == mapping.BatchId && bm.ModuleId == mapping.ModuleId))
                throw new InvalidOperationException("This module is already assigned to the specified batch.");
        }

        /// <summary>
        /// Stage 4 (Batch): Inserts a new Batch or updates an existing Batch record.
        /// </summary>
        /// <remarks>
        /// Called from: BLBatch.SaveBatch()
        /// </remarks>
        /// <param name="db">Active OrmLite transactional connection.</param>
        /// <param name="batch">Batch entity to persist.</param>
        public void Save(IDbConnection db, Batch batch)
        {
            if (batch.BatchId == 0)
                batch.BatchId = (int)db.Insert(batch, selectIdentity: true);
            else
                db.Update(batch);
        }

        /// <summary>
        /// Stage 4 (Assign Module): Inserts a BatchModule mapping and captures its ID.
        /// </summary>
        /// <remarks>
        /// Called from: BLBatch.AssignModule()
        /// </remarks>
        /// <param name="db">Active OrmLite transactional connection.</param>
        /// <param name="mapping">BatchModule entity to insert.</param>
        public void Save(IDbConnection db, BatchModule mapping)
        {
            mapping.BatchModuleId = (int)db.Insert(mapping, selectIdentity: true);
        }

        /// <summary>
        /// Stage 5 (Batch): Evicts the cached active batch list so subsequent reads stay fresh.
        /// </summary>
        /// <remarks>
        /// Called from: BLBatch.SaveBatch()
        /// </remarks>
        /// <param name="db">Active OrmLite transactional connection.</param>
        /// <param name="batch">Saved Batch entity.</param>
        public void AfterSave(IDbConnection db, Batch batch) => _cache.Remove(AllBatchesCacheKey);

        /// <summary>
        /// Stage 5 (Assign Module): Seeds missing Progress rows for every active trainee in the batch.
        /// </summary>
        /// <remarks>
        /// Called from: BLBatch.AssignModule()
        /// Process Logic:
        /// 1. Loads active trainees in the target batch and active topics in the assigned module.
        /// 2. Inserts a 'Not Started' Progress row for each missing (member, topic) pair.
        /// </remarks>
        /// <param name="db">Active OrmLite transactional connection.</param>
        /// <param name="mapping">Saved BatchModule mapping.</param>
        public void AfterSave(IDbConnection db, BatchModule mapping)
        {
            var trainees = db.Select<Member>(m => m.IsActive && m.RoleId == 3 && m.BatchId == mapping.BatchId);
            var topics = db.Select<Topic>(t => t.IsActive && t.ModuleId == mapping.ModuleId);

            foreach (var trainee in trainees)
            {
                foreach (var topic in topics)
                {
                    if (!db.Exists<Progress>(p => p.MemberId == trainee.MemberId && p.TopicId == topic.TopicId))
                    {
                        db.Insert(new Progress
                        {
                            MemberId = trainee.MemberId,
                            TopicId = topic.TopicId,
                            HoursSpent = 0.00m,
                            Status = "Not Started",
                            JrReconcile = "Pending",
                            SrReconcile = "Pending"
                        });
                    }
                }
            }
        }

        /// <summary>
        /// Stage 6 (Soft Delete): Deactivates an active batch and invalidates the batch cache.
        /// </summary>
        /// <remarks>
        /// Called from: CLBatchController.DeleteBatch()
        /// </remarks>
        /// <param name="batchId">Target batch ID.</param>
        public void Delete(int batchId)
        {
            using var db = _connHelper.OpenOrmLiteConnection();
            var batch = db.SingleById<Batch>(batchId);
            if (batch == null || !batch.IsActive)
            {
                throw new KeyNotFoundException($"Active Batch ID {batchId} was not found.");
            }

            batch.IsActive = false;
            batch.UpdatedAt = DateTime.UtcNow;
            db.Update(batch);
            _cache.Remove(AllBatchesCacheKey);
        }
    }
}
