// Module Name: BLBatch.cs
// Purpose: Business logic for batch CRUD, V2 projection, DevExtreme paging, and module assignments.
// Description: Implements the 6-stage BL lifecycle, transactional batch_modules progress seeding,
//              MemoryCache management, and server-side paged batch queries via DbBatch.
// Author: Milan Bhadarka

using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using ServiceStack.OrmLite;
using TrainingTrackerApiFramework.DB;
using TrainingTrackerApiFramework.Helpers;
using TrainingTrackerApiFramework.Models.DTO;
using TrainingTrackerApiFramework.Models.POCO;

namespace TrainingTrackerApiFramework.BL
{
    /// <summary>
    /// Manages training batch workflows, V2 enrichment, caching, and module assignment logic.
    /// </summary>
    public class BLBatch
    {
        private const string AllBatchesCacheKey = "batches_all_active_v1";

        /// <summary>
        /// Retrieves all active batches using server-side MemoryCache.
        /// </summary>
        /// <remarks>
        /// Called from: CLBatchController.GetAll()
        /// Process Logic:
        /// 1. Checks CacheHelper for cached active batch list.
        /// 2. Queries MySQL on cache miss and caches for 60 seconds.
        /// </remarks>
        /// <returns>List of active Batch POCOs.</returns>
        public List<Batch> GetAllActive()
        {
            return CacheHelper.GetOrSet(AllBatchesCacheKey, () =>
            {
                using (var db = DbConnectionHelper.OpenOrmLiteConnection())
                {
                    return db.Select<Batch>(b => b.IsActive);
                }
            }, durationSeconds: 60);
        }

        /// <summary>
        /// Retrieves enriched Version 2.0 batch metrics including trainee and assigned module counts.
        /// </summary>
        /// <remarks>
        /// Called from: CLBatchV2Controller.GetAllV2()
        /// Process Logic:
        /// 1. Queries Batches, active Trainees, and BatchModules.
        /// 2. Projects into dtoBatchV2 contracts.
        /// </remarks>
        /// <returns>List of dtoBatchV2 items.</returns>
        public List<dtoBatchV2> GetAllBatchesV2()
        {
            using (var db = DbConnectionHelper.OpenOrmLiteConnection())
            {
                var batches = db.Select<Batch>();
                var trainees = db.Select<Member>(m => m.IsActive && m.RoleId == 3);
                var mappings = db.Select<BatchModule>();

                return batches.Select(b =>
                {
                    int traineeCount = trainees.Count(t => t.BatchId == b.BatchId);
                    int moduleCount = mappings.Count(bm => bm.BatchId == b.BatchId);
                    string label = !b.IsActive
                        ? "Archived"
                        : (b.EndDate.HasValue && b.EndDate.Value.Date < DateTime.Today ? "Completed" : "Active - In Progress");

                    return new dtoBatchV2
                    {
                        BatchId = b.BatchId,
                        BatchName = b.BatchName,
                        BatchCode = $"BATCH-{b.BatchId:D4}",
                        TotalTrainees = traineeCount,
                        AssignedModulesCount = moduleCount,
                        StartDate = b.StartDate,
                        EndDate = b.EndDate,
                        StatusLabel = label,
                        ApiVersion = "v2.0"
                    };
                }).ToList();
            }
        }

        /// <summary>
        /// Retrieves a single active batch by primary key.
        /// </summary>
        public Batch GetById(int id)
        {
            using (var db = DbConnectionHelper.OpenOrmLiteConnection())
            {
                var batch = db.Single<Batch>(b => b.BatchId == id && b.IsActive);
                if (batch == null)
                {
                    throw new KeyNotFoundException($"Batch ID {id} was not found.");
                }
                return batch;
            }
        }

        /// <summary>
        /// Retrieves a server-side filtered, sorted, and paginated slice of active batches.
        /// </summary>
        public dtoPagedResult<Batch> GetPagedBatches(int page, int pageSize, string? search, string? sortBy, bool sortDesc)
        {
            return DbBatch.GetPagedBatches(page, pageSize, search, sortBy, sortDesc);
        }

        /// <summary>
        /// Creates or updates a training batch through the full BL lifecycle.
        /// </summary>
        public Batch SaveBatch(dtoBatch dto)
        {
            ValidateBeforePresave(dto);

            using (var db = DbConnectionHelper.OpenOrmLiteConnection())
            using (var trans = db.OpenTransaction())
            {
                Batch batch = Presave(db, dto);
                ValidateBeforeSave(db, batch);
                Save(db, batch);
                AfterSave(db, batch);
                trans.Commit();
                return batch;
            }
        }

        /// <summary>
        /// Assigns a syllabus module to a batch and seeds trainee progress rows atomically.
        /// </summary>
        public BatchModule AssignModule(dtoAssignBatchModule dto)
        {
            ValidateBeforePresave(dto);
            BatchModule mapping = Presave(dto);

            using (var db = DbConnectionHelper.OpenOrmLiteConnection())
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
        /// Stage 1 (Batch): Validates dtoBatch rules and date bounds.
        /// </summary>
        public void ValidateBeforePresave(dtoBatch dto)
        {
            ValidationHelper.ValidateDto(dto);
            if (dto.EndDate.HasValue && dto.EndDate.Value.Date < dto.StartDate.Date)
            {
                throw new ArgumentException("EndDate cannot be earlier than StartDate.");
            }
        }

        /// <summary>
        /// Stage 1 (Assign): Validates dtoAssignBatchModule properties.
        /// </summary>
        public void ValidateBeforePresave(dtoAssignBatchModule dto)
        {
            ValidationHelper.ValidateDto(dto);
        }

        /// <summary>
        /// Stage 2 (Batch): Maps dtoBatch onto a new or loaded Batch POCO.
        /// </summary>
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
        /// Stage 2 (Assign): Maps dtoAssignBatchModule onto BatchModule POCO.
        /// </summary>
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
        /// Stage 3 (Batch): Ensures batch_name uniqueness before DB save.
        /// </summary>
        public void ValidateBeforeSave(IDbConnection db, Batch batch)
        {
            if (db.Exists<Batch>(b => b.BatchName == batch.BatchName && b.BatchId != batch.BatchId))
            {
                throw new InvalidOperationException($"Batch '{batch.BatchName}' already exists.");
            }
        }

        /// <summary>
        /// Stage 3 (Assign): Verifies active Batch, active Module, and duplicate mapping.
        /// </summary>
        public void ValidateBeforeSave(IDbConnection db, BatchModule mapping)
        {
            if (!db.Exists<Batch>(b => b.BatchId == mapping.BatchId && b.IsActive))
            {
                throw new KeyNotFoundException($"Active Batch ID {mapping.BatchId} was not found.");
            }

            if (!db.Exists<Module>(m => m.ModuleId == mapping.ModuleId && m.IsActive))
            {
                throw new KeyNotFoundException($"Active Module ID {mapping.ModuleId} was not found.");
            }

            if (db.Exists<BatchModule>(bm => bm.BatchId == mapping.BatchId && bm.ModuleId == mapping.ModuleId))
            {
                throw new InvalidOperationException("This module is already assigned to the specified batch.");
            }
        }

        /// <summary>
        /// Stage 4 (Batch): Inserts or updates Batch POCO in MySQL.
        /// </summary>
        public void Save(IDbConnection db, Batch batch)
        {
            if (batch.BatchId == 0)
            {
                long id = db.Insert(batch, selectIdentity: true);
                batch.BatchId = (int)id;
            }
            else
            {
                db.Update(batch);
            }
        }

        /// <summary>
        /// Stage 4 (Assign): Inserts BatchModule mapping row.
        /// </summary>
        public void Save(IDbConnection db, BatchModule mapping)
        {
            long id = db.Insert(mapping, selectIdentity: true);
            mapping.BatchModuleId = (int)id;
        }

        /// <summary>
        /// Stage 5 (Batch): Invalidates cached active batch list after mutation.
        /// </summary>
        public void AfterSave(IDbConnection db, Batch batch)
        {
            CacheHelper.Invalidate(AllBatchesCacheKey);
        }

        /// <summary>
        /// Stage 5 (Assign): Seeds missing Progress rows for active Trainees in the batch.
        /// </summary>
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
        /// Stage 6: Soft-deletes a batch and clears cached batch list.
        /// </summary>
        public void Delete(int batchId)
        {
            using (var db = DbConnectionHelper.OpenOrmLiteConnection())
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

            CacheHelper.Invalidate(AllBatchesCacheKey);
        }
    }
}
