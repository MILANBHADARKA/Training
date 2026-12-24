// Module Name: BLBatch.cs
// Purpose: Business logic for batch CRUD, V2 projection, my-batch lookup, and module assignments.
// Description: Implements the 6-stage BL lifecycle, post-commit CacheHelper invalidation,
//              dynamic Trainee role lookup, and safe batch-module unassign guards.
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
        public List<dtoBatchV2> GetAllBatchesV2()
        {
            using (var db = DbConnectionHelper.OpenOrmLiteConnection())
            {
                var batches = db.Select<Batch>();
                var traineeRole = db.Single<Role>(r => r.RoleName == "Trainee");
                var trainees = traineeRole == null
                    ? new List<Member>()
                    : db.Select<Member>(m => m.IsActive && m.RoleId == traineeRole.RoleId);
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
                    throw new KeyNotFoundException($"Batch ID {id} was not found.");
                return batch;
            }
        }

        /// <summary>
        /// Retrieves the caller's own assigned batch, or null if unassigned.
        /// </summary>
        public Batch? GetMyBatch(int memberId)
        {
            using (var db = DbConnectionHelper.OpenOrmLiteConnection())
            {
                var member = db.Single<Member>(m => m.MemberId == memberId && m.IsActive);
                if (member?.BatchId == null) return null;
                return db.Single<Batch>(b => b.BatchId == member.BatchId.Value && b.IsActive);
            }
        }

        /// <summary>
        /// Retrieves active modules assigned to a batch along with topic counts.
        /// </summary>
        public List<dtoBatchModuleView> GetBatchModules(int batchId)
        {
            return DbBatch.GetBatchModules(batchId);
        }

        /// <summary>
        /// Creates or updates a training batch through the full BL lifecycle.
        /// </summary>
        public Batch SaveBatch(dtoBatch dto)
        {
            ValidateBeforePresave(dto);

            Batch batch;
            using (var db = DbConnectionHelper.OpenOrmLiteConnection())
            using (var trans = db.OpenTransaction())
            {
                batch = Presave(db, dto);
                ValidateBeforeSave(db, batch);
                Save(db, batch);
                AfterSave(db, batch);
                trans.Commit();
            }

            CacheHelper.Invalidate(AllBatchesCacheKey);
            return batch;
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
        /// Unassigns a module from a batch if no approved trainee history exists.
        /// </summary>
        public void UnassignModule(int batchId, int moduleId)
        {
            using (var db = DbConnectionHelper.OpenOrmLiteConnection())
            using (var trans = db.OpenTransaction())
            {
                var mapping = db.Single<BatchModule>(bm => bm.BatchId == batchId && bm.ModuleId == moduleId);
                if (mapping == null)
                    throw new KeyNotFoundException($"Module #{moduleId} is not assigned to Batch #{batchId}.");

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
        }

        /// <summary>
        /// Stage 1 (Batch): Validates dtoBatch rules and date bounds.
        /// </summary>
        public void ValidateBeforePresave(dtoBatch dto)
        {
            ValidationHelper.ValidateDto(dto);
            if (dto.EndDate.HasValue && dto.EndDate.Value.Date < dto.StartDate.Date)
                throw new ArgumentException("EndDate cannot be earlier than StartDate.");
        }

        /// <summary>
        /// Stage 1 (Assign): Validates dtoAssignBatchModule properties.
        /// </summary>
        public void ValidateBeforePresave(dtoAssignBatchModule dto) => ValidationHelper.ValidateDto(dto);

        /// <summary>
        /// Stage 2 (Batch): Maps dtoBatch onto a new or loaded Batch POCO.
        /// </summary>
        public Batch Presave(IDbConnection db, dtoBatch dto)
        {
            Batch? existing = dto.BatchId > 0 ? db.SingleById<Batch>(dto.BatchId) : null;
            if (dto.BatchId > 0 && (existing == null || !existing.IsActive))
                throw new KeyNotFoundException($"Active Batch ID {dto.BatchId} was not found.");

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
                throw new InvalidOperationException($"Batch '{batch.BatchName}' already exists.");
        }

        /// <summary>
        /// Stage 3 (Assign): Verifies active Batch, active Module, and duplicate mapping.
        /// </summary>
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
        /// Stage 4 (Batch): Inserts or updates Batch POCO in MySQL.
        /// </summary>
        public void Save(IDbConnection db, Batch batch)
        {
            if (batch.BatchId == 0)
                batch.BatchId = (int)db.Insert(batch, selectIdentity: true);
            else
                db.Update(batch);
        }

        /// <summary>
        /// Stage 4 (Assign): Inserts BatchModule mapping row.
        /// </summary>
        public void Save(IDbConnection db, BatchModule mapping)
        {
            mapping.BatchModuleId = (int)db.Insert(mapping, selectIdentity: true);
        }

        /// <summary>
        /// Stage 5 (Batch): Post-save hook (cache eviction runs strictly after trans.Commit()).
        /// </summary>
        public void AfterSave(IDbConnection db, Batch batch) { }

        /// <summary>
        /// Stage 5 (Assign): Seeds missing Progress rows for active Trainees in the batch.
        /// </summary>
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
        /// Stage 6: Soft-deletes a batch and clears cached batch list.
        /// </summary>
        public void Delete(int batchId)
        {
            using (var db = DbConnectionHelper.OpenOrmLiteConnection())
            {
                var batch = db.SingleById<Batch>(batchId);
                if (batch == null || !batch.IsActive)
                    throw new KeyNotFoundException($"Active Batch ID {batchId} was not found.");

                batch.IsActive = false;
                batch.UpdatedAt = DateTime.UtcNow;
                db.Update(batch);
            }

            CacheHelper.Invalidate(AllBatchesCacheKey);
        }
    }
}
