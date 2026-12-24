// Module Name: BLBatch.cs
// Purpose: DI-ready business logic for training batches and batch-module assignments.
// Description: Uses IMemoryCache (invalidated strictly after transaction commit), OrmLite transactions,
//              dynamic Trainee role lookup, and safe batch-module unassign guards.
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
    /// Manages training batch CRUD, caching, and module assignment logic (Scoped DI).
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
        /// <param name="dbBatch">Async parameterized SQL helper for batch module views.</param>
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
        /// Retrieves a single active batch by primary key.
        /// </summary>
        /// <remarks>
        /// Called from: CLBatchController.GetById(), CLBatchController.GetMyBatch()
        /// </remarks>
        /// <param name="id">Batch ID.</param>
        /// <returns>Active Batch POCO.</returns>
        public Batch GetById(int id)
        {
            using var db = _connHelper.OpenOrmLiteConnection();
            return db.Single<Batch>(b => b.BatchId == id && b.IsActive)
                ?? throw new KeyNotFoundException($"Batch ID {id} was not found.");
        }

        /// <summary>
        /// Retrieves the caller's own assigned batch, or null if not assigned to one.
        /// </summary>
        /// <remarks>
        /// Called from: CLBatchController.GetMyBatch()
        /// </remarks>
        /// <param name="memberId">Authenticated caller member ID.</param>
        /// <returns>Active Batch POCO or null.</returns>
        public Batch? GetMyBatch(int memberId)
        {
            using var db = _connHelper.OpenOrmLiteConnection();
            var member = db.Single<Member>(m => m.MemberId == memberId && m.IsActive);
            if (member?.BatchId == null) return null;
            return db.Single<Batch>(b => b.BatchId == member.BatchId.Value && b.IsActive);
        }

        /// <summary>
        /// Retrieves modules assigned to a batch along with active topic counts.
        /// </summary>
        /// <remarks>
        /// Called from: CLBatchController.GetBatchModules()
        /// </remarks>
        /// <param name="batchId">Target batch ID.</param>
        /// <returns>List of dtoBatchModuleView records.</returns>
        public Task<List<dtoBatchModuleView>> GetBatchModulesAsync(int batchId)
        {
            return _dbBatch.GetBatchModulesAsync(batchId);
        }

        /// <summary>
        /// Creates or updates a training batch through the transactional 6-stage BL lifecycle.
        /// </summary>
        /// <remarks>
        /// Called from: CLBatchController.CreateBatch(), CLBatchController.UpdateBatch()
        /// Process Logic:
        /// 1. Validates, maps, saves, and commits transaction.
        /// 2. Invalidates IMemoryCache strictly after trans.Commit() succeeds.
        /// </remarks>
        /// <param name="dto">Batch create/update DTO.</param>
        /// <returns>Saved Batch POCO.</returns>
        public Batch SaveBatch(dtoBatch dto)
        {
            ValidateBeforePresave(dto);

            Batch batch;
            using (var db = _connHelper.OpenOrmLiteConnection())
            using (var trans = db.OpenTransaction())
            {
                batch = Presave(db, dto);
                ValidateBeforeSave(db, batch);
                Save(db, batch);
                AfterSave(db, batch);
                trans.Commit();
            }

            _cache.Remove(AllBatchesCacheKey);
            return batch;
        }

        /// <summary>
        /// Assigns a syllabus module to a batch and seeds Progress rows for enrolled trainees.
        /// </summary>
        /// <remarks>
        /// Called from: CLBatchController.AssignModule()
        /// </remarks>
        /// <param name="dto">Batch-module assignment DTO.</param>
        /// <returns>Saved BatchModule POCO.</returns>
        public BatchModule AssignModule(dtoAssignBatchModule dto)
        {
            ValidateBeforePresave(dto);
            BatchModule mapping = Presave(dto);

            using (var db = _connHelper.OpenOrmLiteConnection())
            using (var trans = db.OpenTransaction())
            {
                ValidateBeforeSave(db, mapping);
                Save(db, mapping);
                AfterSave(db, mapping);
                trans.Commit();
            }
            return mapping;
        }

        /// <summary>
        /// Unassigns a module from a batch, blocking deletion if approved progress history exists.
        /// </summary>
        /// <remarks>
        /// Called from: CLBatchController.UnassignModule()
        /// </remarks>
        /// <param name="batchId">Batch ID.</param>
        /// <param name="moduleId">Module ID.</param>
        public void UnassignModule(int batchId, int moduleId)
        {
            using var db = _connHelper.OpenOrmLiteConnection();
            using var trans = db.OpenTransaction();

            var mapping = db.Single<BatchModule>(bm => bm.BatchId == batchId && bm.ModuleId == moduleId)
                ?? throw new KeyNotFoundException($"Module #{moduleId} is not assigned to Batch #{batchId}.");

            var topicIds = db.Select<Topic>(t => t.ModuleId == moduleId).Select(t => t.TopicId).ToList();
            if (topicIds.Count > 0)
            {
                var memberIds = db.Select<Member>(m => m.BatchId == batchId).Select(m => m.MemberId).ToList();
                if (memberIds.Count > 0 && db.Exists<Progress>(p =>
                    p.IsActive &&
                    Sql.In(p.MemberId, memberIds) &&
                    Sql.In(p.TopicId, topicIds) &&
                    (p.JrReconcile == "Approved" || p.SrReconcile == "Approved")))
                {
                    throw new InvalidOperationException("Cannot unassign module because trainees already have approved progress history for it.");
                }
            }

            db.DeleteById<BatchModule>(mapping.BatchModuleId);
            trans.Commit();
        }

        /// <summary>
        /// Stage 1 (Batch): Validates dtoBatch DataAnnotations and date range ordering.
        /// </summary>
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
        /// <param name="dto">Assignment DTO to validate.</param>
        public void ValidateBeforePresave(dtoAssignBatchModule dto) => _validator.ValidateOrThrow(dto);

        /// <summary>
        /// Stage 2 (Batch): Loads existing batch for update or creates a new Batch POCO.
        /// </summary>
        /// <param name="db">Active OrmLite connection.</param>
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
        /// <param name="db">Active OrmLite connection.</param>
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
        /// <param name="db">Active OrmLite connection.</param>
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
        /// <param name="db">Active OrmLite connection.</param>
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
        /// <param name="db">Active OrmLite connection.</param>
        /// <param name="mapping">BatchModule entity to insert.</param>
        public void Save(IDbConnection db, BatchModule mapping)
        {
            mapping.BatchModuleId = (int)db.Insert(mapping, selectIdentity: true);
        }

        /// <summary>
        /// Stage 5 (Batch): Post-save hook (cache eviction executes after trans.Commit()).
        /// </summary>
        /// <param name="db">Active OrmLite connection.</param>
        /// <param name="batch">Saved Batch entity.</param>
        public void AfterSave(IDbConnection db, Batch batch) { }

        /// <summary>
        /// Stage 5 (Assign Module): Seeds missing Progress rows for every active Trainee in the batch.
        /// </summary>
        /// <param name="db">Active OrmLite connection.</param>
        /// <param name="mapping">Saved BatchModule mapping.</param>
        public void AfterSave(IDbConnection db, BatchModule mapping)
        {
            var traineeRole = db.Single<Role>(r => r.RoleName == "Trainee");
            if (traineeRole == null) return;

            var trainees = db.Select<Member>(m => m.IsActive && m.RoleId == traineeRole.RoleId && m.BatchId == mapping.BatchId);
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
                            SrReconcile = "Pending",
                            IsActive = true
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
            using (var db = _connHelper.OpenOrmLiteConnection())
            {
                var batch = db.SingleById<Batch>(batchId);
                if (batch == null || !batch.IsActive)
                {
                    throw new KeyNotFoundException($"Active Batch ID {batchId} was not found.");
                }

                batch.IsActive = false;
                batch.UpdatedAt = DateTime.UtcNow;
                db.Update(batch);
            }

            _cache.Remove(AllBatchesCacheKey);
        }
    }
}
