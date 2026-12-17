// Module Name: BLModule.cs
// Purpose: Business logic for syllabus modules and child topics with cache & progress sync.
// Description: Implements the standardized 6-step BL lifecycle for modules and topics inside
//              transactions, automatically seeding progress rows for assigned batch trainees.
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
    /// Manages syllabus modules and topics using transactional BL lifecycle hooks.
    /// </summary>
    public class BLModule
    {
        private const string AllModulesCacheKey = "modules_all_active_v1";

        /// <summary>
        /// Retrieves all active modules (cached in server MemoryCache).
        /// </summary>
        public List<Module> GetAllModules()
        {
            return CacheHelper.GetOrSet(AllModulesCacheKey, () =>
            {
                using (var db = DbConnectionHelper.OpenOrmLiteConnection())
                {
                    return db.Select<Module>(m => m.IsActive);
                }
            }, durationSeconds: 60);
        }

        /// <summary>
        /// Retrieves active topics optionally filtered by module ID.
        /// </summary>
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
        /// Creates a new module via the full BL lifecycle.
        /// </summary>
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
        /// Creates a new topic and seeds progress rows atomically.
        /// </summary>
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
        /// Stage 1 (Module): Validates dtoModule DataAnnotations.
        /// </summary>
        public void ValidateBeforePresave(dtoModule dto)
        {
            ValidationHelper.ValidateDto(dto);
        }

        /// <summary>
        /// Stage 1 (Topic): Validates dtoTopic DataAnnotations.
        /// </summary>
        public void ValidateBeforePresave(dtoTopic dto)
        {
            ValidationHelper.ValidateDto(dto);
        }

        /// <summary>
        /// Stage 2 (Module): Maps dtoModule to Module POCO.
        /// </summary>
        public Module Presave(dtoModule dto)
        {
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
        public Topic Presave(dtoTopic dto)
        {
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
        /// Stage 3 (Module): Checks unique module_name before save.
        /// </summary>
        public void ValidateBeforeSave(IDbConnection db, Module module)
        {
            if (db.Exists<Module>(m => m.ModuleName == module.ModuleName && m.ModuleId != module.ModuleId))
            {
                throw new InvalidOperationException($"Module '{module.ModuleName}' already exists.");
            }
        }

        /// <summary>
        /// Stage 3 (Topic): Checks parent module existence and unique topic name per module.
        /// </summary>
        public void ValidateBeforeSave(IDbConnection db, Topic topic)
        {
            if (!db.Exists<Module>(m => m.ModuleId == topic.ModuleId && m.IsActive))
            {
                throw new KeyNotFoundException($"Active Module ID {topic.ModuleId} was not found.");
            }

            if (db.Exists<Topic>(t => t.ModuleId == topic.ModuleId && t.TopicName == topic.TopicName))
            {
                throw new InvalidOperationException($"Topic '{topic.TopicName}' already exists in Module #{topic.ModuleId}.");
            }
        }

        /// <summary>
        /// Stage 4 (Module): Persists Module POCO to MySQL.
        /// </summary>
        public void Save(IDbConnection db, Module module)
        {
            long id = db.Insert(module, selectIdentity: true);
            module.ModuleId = (int)id;
        }

        /// <summary>
        /// Stage 4 (Topic): Persists Topic POCO to MySQL.
        /// </summary>
        public void Save(IDbConnection db, Topic topic)
        {
            long id = db.Insert(topic, selectIdentity: true);
            topic.TopicId = (int)id;
        }

        /// <summary>
        /// Stage 5 (Module): Invalidates module cache on creation.
        /// </summary>
        public void AfterSave(IDbConnection db, Module module)
        {
            CacheHelper.Invalidate(AllModulesCacheKey);
        }

        /// <summary>
        /// Stage 5 (Topic): Seeds Progress rows for active trainees in batches assigned parent module.
        /// </summary>
        public void AfterSave(IDbConnection db, Topic topic)
        {
            var batchIds = db.Select<BatchModule>(bm => bm.ModuleId == topic.ModuleId)
                             .Select(bm => bm.BatchId)
                             .ToList();

            if (batchIds.Count == 0)
            {
                return;
            }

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
            }
        }

        /// <summary>
        /// Stage 6: Soft-deletes a module and invalidates module cache.
        /// </summary>
        public void Delete(int moduleId)
        {
            using (var db = DbConnectionHelper.OpenOrmLiteConnection())
            {
                var module = db.SingleById<Module>(moduleId);
                if (module == null || !module.IsActive)
                {
                    throw new KeyNotFoundException($"Active Module ID {moduleId} was not found.");
                }

                module.IsActive = false;
                module.UpdatedAt = DateTime.UtcNow;
                db.Update(module);
            }

            CacheHelper.Invalidate(AllModulesCacheKey);
        }
    }
}
