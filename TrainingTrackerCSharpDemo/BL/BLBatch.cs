// Module Name: BLBatch.cs
// Purpose: Business logic for training batch management and batch-module assignments.
// Description: Implements ValidateBeforePresave, Presave, ValidateBeforeSave, Save, Delete, and
//              AfterSave lifecycle hooks with transactional progress seeding on module assignment.
// Author: Milan Bhadarka

using System;
using System.Collections.Generic;
using System.Data;
using ServiceStack.OrmLite;
using TrainingTrackerCSharpDemo.DB;
using TrainingTrackerCSharpDemo.Helpers;
using TrainingTrackerCSharpDemo.Models.DTO;
using TrainingTrackerCSharpDemo.Models.POCO;

namespace TrainingTrackerCSharpDemo.BL
{
    /// <summary>
    /// Manages batch creation, deactivation, and module assignment lifecycle logic.
    /// </summary>
    public class BLBatch
    {
        /// <summary>
        /// Retrieves all active batches.
        /// </summary>
        /// <remarks>
        /// Called from: CLBatchController.GetAll()
        /// Process Logic:
        /// 1. Queries active Batch records ordered by BatchId.
        /// </remarks>
        /// <returns>List of active Batch POCOs.</returns>
        public List<Batch> GetAllActive()
        {
            using (var db = DbConnectionHelper.OpenOrmLiteConnection())
            {
                return db.Select<Batch>(b => b.IsActive);
            }
        }

        /// <summary>
        /// Creates a new training batch using the standardized BL lifecycle.
        /// </summary>
        /// <remarks>
        /// Called from: CLBatchController.CreateBatch()
        /// Process Logic:
        /// 1. ValidateBeforePresave(dto)
        /// 2. Presave(dto)
        /// 3. ValidateBeforeSave(db, poco)
        /// 4. Save(db, poco)
        /// 5. AfterSave(db, poco)
        /// </remarks>
        /// <param name="dto">Batch creation DTO.</param>
        /// <returns>Saved Batch POCO.</returns>
        public Batch CreateBatch(dtoBatch dto)
        {
            ValidateBeforePresave(dto);
            Batch batch = Presave(dto);

            using (var db = DbConnectionHelper.OpenOrmLiteConnection())
            using (var trans = db.OpenTransaction())
            {
                ValidateBeforeSave(db, batch);
                Save(db, batch);
                AfterSave(db, batch);
                trans.Commit();
            }

            return batch;
        }

        /// <summary>
        /// Assigns a syllabus module to a batch and seeds trainee progress rows atomically.
        /// </summary>
        /// <remarks>
        /// Called from: CLBatchController.AssignModule()
        /// Process Logic:
        /// 1. ValidateBeforePresave(dto)
        /// 2. Presave(dto) -> BatchModule POCO
        /// 3. ValidateBeforeSave(db, mapping) -> checks Batch, Module, and uniqueness
        /// 4. Save(db, mapping) -> inserts BatchModule
        /// 5. AfterSave(db, mapping) -> inserts initial Progress rows for active batch Trainees
        /// </remarks>
        /// <param name="dto">Batch-module assignment DTO.</param>
        /// <returns>Created BatchModule mapping.</returns>
        public BatchModule AssignModuleToBatch(dtoAssignBatchModule dto)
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
        /// Stage 1: Validates dtoBatch input properties.
        /// </summary>
        /// <remarks>
        /// Called from: BLBatch.CreateBatch()
        /// Process Logic:
        /// 1. Runs DataAnnotations validation.
        /// 2. Ensures EndDate (when provided) is on or after StartDate.
        /// </remarks>
        /// <param name="dto">Batch DTO.</param>
        public void ValidateBeforePresave(dtoBatch dto)
        {
            ValidationHelper.TraceStage(nameof(BLBatch), nameof(ValidateBeforePresave), "Validating dtoBatch & date range");
            ValidationHelper.ValidateDto(dto);

            if (dto.EndDate.HasValue && dto.EndDate.Value.Date < dto.StartDate.Date)
            {
                throw new ArgumentException("End date cannot be earlier than start date.");
            }
        }

        /// <summary>
        /// Stage 1 (Assignment): Validates dtoAssignBatchModule DTO.
        /// </summary>
        /// <remarks>
        /// Called from: BLBatch.AssignModuleToBatch()
        /// Process Logic:
        /// 1. Validates BatchId and ModuleId DataAnnotations.
        /// </remarks>
        /// <param name="dto">Assignment DTO.</param>
        public void ValidateBeforePresave(dtoAssignBatchModule dto)
        {
            ValidationHelper.TraceStage(nameof(BLBatch), nameof(ValidateBeforePresave), "Validating dtoAssignBatchModule");
            ValidationHelper.ValidateDto(dto);
        }

        /// <summary>
        /// Stage 2: Maps dtoBatch into Batch POCO.
        /// </summary>
        /// <remarks>
        /// Called from: BLBatch.CreateBatch()
        /// Process Logic:
        /// 1. Trims BatchName and maps dates and active status.
        /// </remarks>
        /// <param name="dto">Validated dtoBatch.</param>
        /// <returns>Mapped Batch POCO.</returns>
        public Batch Presave(dtoBatch dto)
        {
            ValidationHelper.TraceStage(nameof(BLBatch), nameof(Presave), "Mapping dtoBatch -> Batch POCO");
            return new Batch
            {
                BatchId = dto.BatchId,
                BatchName = dto.BatchName.Trim(),
                StartDate = dto.StartDate.Date,
                EndDate = dto.EndDate?.Date,
                IsActive = true,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };
        }

        /// <summary>
        /// Stage 2 (Assignment): Maps dtoAssignBatchModule into BatchModule POCO.
        /// </summary>
        /// <remarks>
        /// Called from: BLBatch.AssignModuleToBatch()
        /// Process Logic:
        /// 1. Maps BatchId, ModuleId, and UTC assignment timestamp.
        /// </remarks>
        /// <param name="dto">Validated assignment DTO.</param>
        /// <returns>Mapped BatchModule POCO.</returns>
        public BatchModule Presave(dtoAssignBatchModule dto)
        {
            ValidationHelper.TraceStage(nameof(BLBatch), nameof(Presave), "Mapping dtoAssignBatchModule -> BatchModule POCO");
            return new BatchModule
            {
                BatchId = dto.BatchId,
                ModuleId = dto.ModuleId,
                AssignedAt = DateTime.UtcNow
            };
        }

        /// <summary>
        /// Stage 3: Checks Batch uniqueness prior to insert/update.
        /// </summary>
        /// <remarks>
        /// Called from: BLBatch.CreateBatch()
        /// Process Logic:
        /// 1. Checks if another batch already uses the same BatchName.
        /// </remarks>
        /// <param name="db">Active database connection.</param>
        /// <param name="batch">Batch POCO.</param>
        public void ValidateBeforeSave(IDbConnection db, Batch batch)
        {
            ValidationHelper.TraceStage(nameof(BLBatch), nameof(ValidateBeforeSave), "Checking unique batch_name");
            if (db.Exists<Batch>(b => b.BatchName == batch.BatchName && b.BatchId != batch.BatchId))
            {
                throw new InvalidOperationException($"Batch '{batch.BatchName}' already exists.");
            }
        }

        /// <summary>
        /// Stage 3 (Assignment): Validates active Batch, active Module, and duplicate assignment.
        /// </summary>
        /// <remarks>
        /// Called from: BLBatch.AssignModuleToBatch()
        /// Process Logic:
        /// 1. Verifies target Batch is active.
        /// 2. Verifies target Module is active.
        /// 3. Prevents duplicate entry in batch_modules.
        /// </remarks>
        /// <param name="db">Active database connection.</param>
        /// <param name="mapping">BatchModule POCO.</param>
        public void ValidateBeforeSave(IDbConnection db, BatchModule mapping)
        {
            ValidationHelper.TraceStage(nameof(BLBatch), nameof(ValidateBeforeSave), "Validating Batch, Module, and duplicate mapping");

            if (!db.Exists<Batch>(b => b.BatchId == mapping.BatchId && b.IsActive))
            {
                throw new KeyNotFoundException($"Active Batch ID {mapping.BatchId} not found.");
            }

            if (!db.Exists<Module>(m => m.ModuleId == mapping.ModuleId && m.IsActive))
            {
                throw new KeyNotFoundException($"Active Module ID {mapping.ModuleId} not found.");
            }

            if (db.Exists<BatchModule>(bm => bm.BatchId == mapping.BatchId && bm.ModuleId == mapping.ModuleId))
            {
                throw new InvalidOperationException("This module is already assigned to the selected batch.");
            }
        }

        /// <summary>
        /// Stage 4: Inserts or updates Batch POCO in MySQL.
        /// </summary>
        /// <remarks>
        /// Called from: BLBatch.CreateBatch()
        /// Process Logic:
        /// 1. Inserts Batch when BatchId == 0 or updates existing record.
        /// </remarks>
        /// <param name="db">Transactional DB connection.</param>
        /// <param name="batch">Validated Batch POCO.</param>
        public void Save(IDbConnection db, Batch batch)
        {
            ValidationHelper.TraceStage(nameof(BLBatch), nameof(Save), "Saving Batch into 'batches' table");
            if (batch.BatchId == 0)
            {
                long newId = db.Insert(batch, selectIdentity: true);
                batch.BatchId = (int)newId;
            }
            else
            {
                db.Update(batch);
            }
        }

        /// <summary>
        /// Stage 4 (Assignment): Inserts BatchModule mapping into MySQL.
        /// </summary>
        /// <remarks>
        /// Called from: BLBatch.AssignModuleToBatch()
        /// Process Logic:
        /// 1. Inserts BatchModule row and captures identity.
        /// </remarks>
        /// <param name="db">Transactional DB connection.</param>
        /// <param name="mapping">Validated BatchModule POCO.</param>
        public void Save(IDbConnection db, BatchModule mapping)
        {
            ValidationHelper.TraceStage(nameof(BLBatch), nameof(Save), "Inserting into 'batch_modules' table");
            long id = db.Insert(mapping, selectIdentity: true);
            mapping.BatchModuleId = (int)id;
        }

        /// <summary>
        /// Stage 5: Post-save hook for Batch creation.
        /// </summary>
        /// <remarks>
        /// Called from: BLBatch.CreateBatch()
        /// Process Logic:
        /// 1. Logs completion trace for newly created batch.
        /// </remarks>
        /// <param name="db">Transactional DB connection.</param>
        /// <param name="batch">Saved Batch POCO.</param>
        public void AfterSave(IDbConnection db, Batch batch)
        {
            ValidationHelper.TraceStage(nameof(BLBatch), nameof(AfterSave), $"Batch #{batch.BatchId} persisted cleanly");
        }

        /// <summary>
        /// Stage 5 (Assignment): Seeds 'Not Started' Progress rows for all active Trainees in the batch
        /// across all topics of the newly assigned module.
        /// </summary>
        /// <remarks>
        /// Called from: BLBatch.AssignModuleToBatch()
        /// Process Logic:
        /// 1. Loads active Trainees belonging to mapping.BatchId.
        /// 2. Loads active Topics belonging to mapping.ModuleId.
        /// 3. Inserts missing Progress records inside the same transaction.
        /// </remarks>
        /// <param name="db">Transactional DB connection.</param>
        /// <param name="mapping">Saved BatchModule POCO.</param>
        public void AfterSave(IDbConnection db, BatchModule mapping)
        {
            var trainees = db.Select<Member>(m => m.IsActive && m.RoleId == 3 && m.BatchId == mapping.BatchId);
            var topics = db.Select<Topic>(t => t.IsActive && t.ModuleId == mapping.ModuleId);
            int createdCount = 0;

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
                        createdCount++;
                    }
                }
            }

            ValidationHelper.TraceStage(nameof(BLBatch), nameof(AfterSave), $"Seeded {createdCount} Progress rows across {trainees.Count} trainees");
        }

        /// <summary>
        /// Stage 6: Soft-deletes a batch by setting IsActive = false.
        /// </summary>
        /// <remarks>
        /// Called from: CLBatchController.DeleteBatch()
        /// Process Logic:
        /// 1. Finds Batch by ID.
        /// 2. Sets IsActive = false and updates timestamp.
        /// </remarks>
        /// <param name="batchId">Batch primary key ID.</param>
        public void Delete(int batchId)
        {
            ValidationHelper.TraceStage(nameof(BLBatch), nameof(Delete), $"Deactivating Batch #{batchId}");
            using (var db = DbConnectionHelper.OpenOrmLiteConnection())
            {
                var batch = db.SingleById<Batch>(batchId);
                if (batch == null)
                {
                    throw new KeyNotFoundException($"Batch ID {batchId} not found.");
                }

                batch.IsActive = false;
                batch.UpdatedAt = DateTime.UtcNow;
                db.Update(batch);
            }
        }
    }
}
