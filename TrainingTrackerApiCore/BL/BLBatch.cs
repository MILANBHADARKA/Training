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

        public List<Batch> GetAllActive()
        {
            return _cache.GetOrCreate(AllBatchesCacheKey, entry =>
            {
                entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(60);
                using var db = _connHelper.OpenOrmLiteConnection();
                return db.Select<Batch>(b => b.IsActive);
            }) ?? new List<Batch>();
        }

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

        public Task<dtoPagedResult<Batch>> GetPagedBatchesAsync(int page, int pageSize, string? search, string? sortBy, bool sortDesc)
        {
            return _dbBatch.GetPagedBatchesAsync(page, pageSize, search, sortBy, sortDesc);
        }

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

        public void ValidateBeforePresave(dtoBatch dto)
        {
            _validator.ValidateOrThrow(dto);
            if (dto.EndDate.HasValue && dto.EndDate.Value.Date < dto.StartDate.Date)
            {
                throw new ArgumentException("EndDate cannot be earlier than StartDate.");
            }
        }

        public void ValidateBeforePresave(dtoAssignBatchModule dto) => _validator.ValidateOrThrow(dto);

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

        public BatchModule Presave(dtoAssignBatchModule dto)
        {
            return new BatchModule
            {
                BatchId = dto.BatchId,
                ModuleId = dto.ModuleId,
                AssignedAt = DateTime.UtcNow
            };
        }

        public void ValidateBeforeSave(IDbConnection db, Batch batch)
        {
            if (db.Exists<Batch>(b => b.BatchName == batch.BatchName && b.BatchId != batch.BatchId))
            {
                throw new InvalidOperationException($"Batch '{batch.BatchName}' already exists.");
            }
        }

        public void ValidateBeforeSave(IDbConnection db, BatchModule mapping)
        {
            if (!db.Exists<Batch>(b => b.BatchId == mapping.BatchId && b.IsActive))
                throw new KeyNotFoundException($"Active Batch ID {mapping.BatchId} was not found.");

            if (!db.Exists<Module>(m => m.ModuleId == mapping.ModuleId && m.IsActive))
                throw new KeyNotFoundException($"Active Module ID {mapping.ModuleId} was not found.");

            if (db.Exists<BatchModule>(bm => bm.BatchId == mapping.BatchId && bm.ModuleId == mapping.ModuleId))
                throw new InvalidOperationException("This module is already assigned to the specified batch.");
        }

        public void Save(IDbConnection db, Batch batch)
        {
            if (batch.BatchId == 0)
                batch.BatchId = (int)db.Insert(batch, selectIdentity: true);
            else
                db.Update(batch);
        }

        public void Save(IDbConnection db, BatchModule mapping)
        {
            mapping.BatchModuleId = (int)db.Insert(mapping, selectIdentity: true);
        }

        public void AfterSave(IDbConnection db, Batch batch) => _cache.Remove(AllBatchesCacheKey);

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
