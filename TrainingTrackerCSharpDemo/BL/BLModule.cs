// Module Name: BLModule.cs
// Purpose: Business logic for syllabus modules and learning topics.
// Description: Implements the standardized 6-step BL lifecycle (ValidateBeforePresave, Presave,
//              ValidateBeforeSave, Save, AfterSave, Delete) for modules and topics, automatically
//              propagating new topics into trainee progress records inside transactions.
// Author: Milan Bhadarka

using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using ServiceStack.OrmLite;
using TrainingTrackerCSharpDemo.DB;
using TrainingTrackerCSharpDemo.Helpers;
using TrainingTrackerCSharpDemo.Models.DTO;
using TrainingTrackerCSharpDemo.Models.POCO;

namespace TrainingTrackerCSharpDemo.BL
{
    /// <summary>
    /// Manages syllabus modules and child topics using OrmLite transactions.
    /// </summary>
    public class BLModule
    {
        /// <summary>
        /// Retrieves all active syllabus modules.
        /// </summary>
        /// <remarks>
        /// Called from: CLModuleController.GetAllModules()
        /// Process Logic:
        /// 1. Queries active Module records from MySQL.
        /// </remarks>
        /// <returns>List of active Module POCOs.</returns>
        public List<Module> GetAllModules()
        {
            using (var db = DbConnectionHelper.OpenOrmLiteConnection())
            {
                return db.Select<Module>(m => m.IsActive);
            }
        }

        /// <summary>
        /// Retrieves all active topics belonging to active modules.
        /// </summary>
        /// <remarks>
        /// Called from: CLModuleController.GetTopics()
        /// Process Logic:
        /// 1. Queries active Topic records optionally filtered by moduleId.
        /// </remarks>
        /// <param name="moduleId">Optional module ID filter.</param>
        /// <returns>List of active Topic POCOs.</returns>
        public List<Topic> GetTopics(int? moduleId = null)
        {
            using (var db = DbConnectionHelper.OpenOrmLiteConnection())
            {
                return moduleId.HasValue
                    ? db.Select<Topic>(t => t.IsActive && t.ModuleId == moduleId.Value)
                    : db.Select<Topic>(t => t.IsActive);
            }
        }

        /// <summary>
        /// Creates a syllabus module through the full BL lifecycle.
        /// </summary>
        /// <remarks>
        /// Called from: CLModuleController.CreateModule()
        /// Process Logic:
        /// 1. Runs ValidateBeforePresave -> Presave -> ValidateBeforeSave -> Save -> AfterSave.
        /// </remarks>
        /// <param name="dto">Module DTO.</param>
        /// <returns>Created Module POCO.</returns>
        public Module CreateModule(dtoModule dto)
        {
            ValidateBeforePresave(dto);
            Module module = Presave(dto);

            using (var db = DbConnectionHelper.OpenOrmLiteConnection())
            using (var trans = db.OpenTransaction())
            {
                ValidateBeforeSave(db, module);
                Save(db, module);
                AfterSave(db, module);
                trans.Commit();
            }

            return module;
        }

        /// <summary>
        /// Creates a topic under a module and propagates progress entries inside a transaction.
        /// </summary>
        /// <remarks>
        /// Called from: CLModuleController.CreateTopic()
        /// Process Logic:
        /// 1. Runs ValidateBeforePresave -> Presave -> ValidateBeforeSave -> Save -> AfterSave.
        /// 2. Commits both Topic creation and Trainee progress seeding atomically.
        /// </remarks>
        /// <param name="dto">Topic DTO.</param>
        /// <returns>Created Topic POCO.</returns>
        public Topic CreateTopic(dtoTopic dto)
        {
            ValidateBeforePresave(dto);
            Topic topic = Presave(dto);

            using (var db = DbConnectionHelper.OpenOrmLiteConnection())
            using (var trans = db.OpenTransaction())
            {
                ValidateBeforeSave(db, topic);
                Save(db, topic);
                AfterSave(db, topic);
                trans.Commit();
            }

            return topic;
        }

        /// <summary>
        /// Stage 1 (Module): Validates dtoModule properties.
        /// </summary>
        /// <remarks>
        /// Called from: BLModule.CreateModule()
        /// Process Logic:
        /// 1. Validates DataAnnotations on dtoModule.
        /// </remarks>
        /// <param name="dto">Module DTO.</param>
        public void ValidateBeforePresave(dtoModule dto)
        {
            ValidationHelper.TraceStage(nameof(BLModule), nameof(ValidateBeforePresave), "Validating dtoModule");
            ValidationHelper.ValidateDto(dto);
        }

        /// <summary>
        /// Stage 1 (Topic): Validates dtoTopic properties.
        /// </summary>
        /// <remarks>
        /// Called from: BLModule.CreateTopic()
        /// Process Logic:
        /// 1. Validates DataAnnotations including TargetHours &gt; 0.
        /// </remarks>
        /// <param name="dto">Topic DTO.</param>
        public void ValidateBeforePresave(dtoTopic dto)
        {
            ValidationHelper.TraceStage(nameof(BLModule), nameof(ValidateBeforePresave), "Validating dtoTopic");
            ValidationHelper.ValidateDto(dto);
        }

        /// <summary>
        /// Stage 2 (Module): Maps dtoModule to Module POCO.
        /// </summary>
        /// <remarks>
        /// Called from: BLModule.CreateModule()
        /// Process Logic:
        /// 1. Trims fields and sets default IsActive = true.
        /// </remarks>
        /// <param name="dto">Validated dtoModule.</param>
        /// <returns>Mapped Module POCO.</returns>
        public Module Presave(dtoModule dto)
        {
            ValidationHelper.TraceStage(nameof(BLModule), nameof(Presave), "Mapping dtoModule -> Module POCO");
            return new Module
            {
                ModuleId = dto.ModuleId,
                ModuleName = dto.ModuleName.Trim(),
                Description = string.IsNullOrWhiteSpace(dto.Description) ? null : dto.Description!.Trim(),
                IsActive = true,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };
        }

        /// <summary>
        /// Stage 2 (Topic): Maps dtoTopic to Topic POCO.
        /// </summary>
        /// <remarks>
        /// Called from: BLModule.CreateTopic()
        /// Process Logic:
        /// 1. Copies ModuleId, trimmed TopicName, TargetHours, and timestamps.
        /// </remarks>
        /// <param name="dto">Validated dtoTopic.</param>
        /// <returns>Mapped Topic POCO.</returns>
        public Topic Presave(dtoTopic dto)
        {
            ValidationHelper.TraceStage(nameof(BLModule), nameof(Presave), "Mapping dtoTopic -> Topic POCO");
            return new Topic
            {
                ModuleId = dto.ModuleId,
                TopicName = dto.TopicName.Trim(),
                TargetHours = dto.TargetHours,
                IsActive = true,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };
        }

        /// <summary>
        /// Stage 3 (Module): Checks unique module_name constraint.
        /// </summary>
        /// <remarks>
        /// Called from: BLModule.CreateModule()
        /// Process Logic:
        /// 1. Rejects duplicate module names.
        /// </remarks>
        /// <param name="db">Active DB connection.</param>
        /// <param name="module">Module POCO.</param>
        public void ValidateBeforeSave(IDbConnection db, Module module)
        {
            ValidationHelper.TraceStage(nameof(BLModule), nameof(ValidateBeforeSave), "Checking unique module_name");
            if (db.Exists<Module>(m => m.ModuleName == module.ModuleName && m.ModuleId != module.ModuleId))
            {
                throw new InvalidOperationException($"Module '{module.ModuleName}' already exists.");
            }
        }

        /// <summary>
        /// Stage 3 (Topic): Checks parent Module existence and unique topic per module.
        /// </summary>
        /// <remarks>
        /// Called from: BLModule.CreateTopic()
        /// Process Logic:
        /// 1. Confirms ModuleId exists and is active.
        /// 2. Checks uq_topic_per_module uniqueness.
        /// </remarks>
        /// <param name="db">Active DB connection.</param>
        /// <param name="topic">Topic POCO.</param>
        public void ValidateBeforeSave(IDbConnection db, Topic topic)
        {
            ValidationHelper.TraceStage(nameof(BLModule), nameof(ValidateBeforeSave), "Validating parent Module and topic uniqueness");
            if (!db.Exists<Module>(m => m.ModuleId == topic.ModuleId && m.IsActive))
            {
                throw new KeyNotFoundException($"Active Module ID {topic.ModuleId} not found.");
            }

            if (db.Exists<Topic>(t => t.ModuleId == topic.ModuleId && t.TopicName == topic.TopicName))
            {
                throw new InvalidOperationException($"Topic '{topic.TopicName}' already exists inside Module #{topic.ModuleId}.");
            }
        }

        /// <summary>
        /// Stage 4 (Module): Saves Module POCO to MySQL.
        /// </summary>
        /// <remarks>
        /// Called from: BLModule.CreateModule()
        /// Process Logic:
        /// 1. Inserts Module via OrmLite and populates ModuleId.
        /// </remarks>
        /// <param name="db">Transactional DB connection.</param>
        /// <param name="module">Module POCO.</param>
        public void Save(IDbConnection db, Module module)
        {
            ValidationHelper.TraceStage(nameof(BLModule), nameof(Save), "Inserting Module into 'modules'");
            long id = db.Insert(module, selectIdentity: true);
            module.ModuleId = (int)id;
        }

        /// <summary>
        /// Stage 4 (Topic): Saves Topic POCO to MySQL.
        /// </summary>
        /// <remarks>
        /// Called from: BLModule.CreateTopic()
        /// Process Logic:
        /// 1. Inserts Topic via OrmLite and populates TopicId.
        /// </remarks>
        /// <param name="db">Transactional DB connection.</param>
        /// <param name="topic">Topic POCO.</param>
        public void Save(IDbConnection db, Topic topic)
        {
            ValidationHelper.TraceStage(nameof(BLModule), nameof(Save), "Inserting Topic into 'topics'");
            long id = db.Insert(topic, selectIdentity: true);
            topic.TopicId = (int)id;
        }

        /// <summary>
        /// Stage 5 (Module): Post-save trace after module insert.
        /// </summary>
        /// <remarks>
        /// Called from: BLModule.CreateModule()
        /// Process Logic:
        /// 1. Emits trace confirmation.
        /// </remarks>
        /// <param name="db">Transactional DB connection.</param>
        /// <param name="module">Saved Module POCO.</param>
        public void AfterSave(IDbConnection db, Module module)
        {
            ValidationHelper.TraceStage(nameof(BLModule), nameof(AfterSave), $"Module #{module.ModuleId} created");
        }

        /// <summary>
        /// Stage 5 (Topic): Seeds Progress rows for active trainees in batches assigned to parent module.
        /// </summary>
        /// <remarks>
        /// Called from: BLModule.CreateTopic()
        /// Process Logic:
        /// 1. Finds all batches assigned to topic.ModuleId via batch_modules.
        /// 2. Finds all active Trainees in those batches.
        /// 3. Inserts initial 'Not Started' Progress rows atomically.
        /// </remarks>
        /// <param name="db">Transactional DB connection.</param>
        /// <param name="topic">Saved Topic POCO.</param>
        public void AfterSave(IDbConnection db, Topic topic)
        {
            var batchIds = db.Select<BatchModule>(bm => bm.ModuleId == topic.ModuleId)
                             .Select(bm => bm.BatchId)
                             .ToList();

            int seeded = 0;
            if (batchIds.Count > 0)
            {
                var trainees = db.Select<Member>(m => m.IsActive && m.RoleId == 3 && m.BatchId != null && Sql.In(m.BatchId, batchIds));
                foreach (var trainee in trainees)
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
                    seeded++;
                }
            }

            ValidationHelper.TraceStage(nameof(BLModule), nameof(AfterSave), $"Seeded {seeded} Progress rows for new Topic #{topic.TopicId}");
        }

        /// <summary>
        /// Stage 6: Soft-deletes a module by setting IsActive = false.
        /// </summary>
        /// <remarks>
        /// Called from: CLModuleController.DeleteModule()
        /// Process Logic:
        /// 1. Loads Module by ID and updates IsActive = false.
        /// </remarks>
        /// <param name="moduleId">Target module ID.</param>
        public void Delete(int moduleId)
        {
            ValidationHelper.TraceStage(nameof(BLModule), nameof(Delete), $"Soft-deleting Module #{moduleId}");
            using (var db = DbConnectionHelper.OpenOrmLiteConnection())
            {
                var module = db.SingleById<Module>(moduleId);
                if (module == null)
                {
                    throw new KeyNotFoundException($"Module ID {moduleId} not found.");
                }

                module.IsActive = false;
                module.UpdatedAt = DateTime.UtcNow;
                db.Update(module);
            }
        }
    }
}
