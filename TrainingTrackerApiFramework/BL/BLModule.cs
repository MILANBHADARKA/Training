// Module Name: BLModule.cs
// Purpose: Business logic for syllabus modules and child topics CRUD with cache and progress sync.
// Description: Supports Trainee batch scoping, post-commit cache invalidation, and dynamic Trainee
//              role lookup when seeding progress rows.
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
        /// Retrieves active modules visible to caller (Trainees scoped to their own batch).
        /// </summary>
        public List<Module> GetModulesForCaller(int callerMemberId, string callerRole)
        {
            if (!string.Equals(callerRole, "Trainee", StringComparison.OrdinalIgnoreCase))
                return GetAllModules();

            using (var db = DbConnectionHelper.OpenOrmLiteConnection())
            {
                var member = db.Single<Member>(m => m.MemberId == callerMemberId && m.IsActive);
                if (member?.BatchId == null) return new List<Module>();

                var moduleIds = db.Select<BatchModule>(bm => bm.BatchId == member.BatchId.Value)
                                  .Select(bm => bm.ModuleId)
                                  .ToList();
                if (moduleIds.Count == 0) return new List<Module>();

                return db.Select<Module>(m => m.IsActive && Sql.In(m.ModuleId, moduleIds));
            }
        }

        /// <summary>
        /// Retrieves a single active module by ID, or null if not found.
        /// </summary>
        public Module? GetById(int id)
        {
            using (var db = DbConnectionHelper.OpenOrmLiteConnection())
            {
                return db.Single<Module>(m => m.ModuleId == id && m.IsActive);
            }
        }

        /// <summary>
        /// Checks whether a module is assigned to the specified member's batch.
        /// </summary>
        public bool IsModuleAssignedToMember(int memberId, int moduleId)
        {
            using (var db = DbConnectionHelper.OpenOrmLiteConnection())
            {
                var member = db.Single<Member>(m => m.MemberId == memberId && m.IsActive);
                if (member?.BatchId == null) return false;
                return db.Exists<BatchModule>(bm => bm.BatchId == member.BatchId.Value && bm.ModuleId == moduleId);
            }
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
        /// Retrieves active topics visible to caller (Trainees scoped to their own batch modules).
        /// </summary>
        public List<Topic> GetTopicsForCaller(int callerMemberId, string callerRole, int? moduleId = null)
        {
            if (!string.Equals(callerRole, "Trainee", StringComparison.OrdinalIgnoreCase))
                return GetTopics(moduleId);

            using (var db = DbConnectionHelper.OpenOrmLiteConnection())
            {
                var member = db.Single<Member>(m => m.MemberId == callerMemberId && m.IsActive);
                if (member?.BatchId == null) return new List<Topic>();

                var allowedIds = db.Select<BatchModule>(bm => bm.BatchId == member.BatchId.Value)
                                   .Select(bm => bm.ModuleId)
                                   .ToList();
                if (allowedIds.Count == 0) return new List<Topic>();

                if (moduleId.HasValue)
                {
                    if (!allowedIds.Contains(moduleId.Value)) return new List<Topic>();
                    return db.Select<Topic>(t => t.IsActive && t.ModuleId == moduleId.Value);
                }

                return db.Select<Topic>(t => t.IsActive && Sql.In(t.ModuleId, allowedIds));
            }
        }

        /// <summary>
        /// Retrieves a single active topic by ID.
        /// </summary>
        public Topic GetTopicById(int topicId)
        {
            using (var db = DbConnectionHelper.OpenOrmLiteConnection())
            {
                var topic = db.Single<Topic>(t => t.TopicId == topicId && t.IsActive);
                if (topic == null)
                    throw new KeyNotFoundException($"Active Topic ID {topicId} was not found.");
                return topic;
            }
        }

        /// <summary>
        /// Creates a new module via the full BL lifecycle.
        /// </summary>
        public Module CreateModule(dtoModule dto)
        {
            ValidateBeforePresave(dto);
            Module module = Presave(dto);
            module.ModuleId = 0;

            using (var db = DbConnectionHelper.OpenOrmLiteConnection())
            using (var trans = db.OpenTransaction())
            {
                ValidateBeforeSave(db, module);
                Save(db, module);
                AfterSave(db, module);
                trans.Commit();
            }

            CacheHelper.Invalidate(AllModulesCacheKey);
            return module;
        }

        /// <summary>
        /// Updates an existing syllabus module and invalidates cache after commit.
        /// </summary>
        public Module UpdateModule(int moduleId, dtoModule dto)
        {
            ValidateBeforePresave(dto);

            Module updated;
            using (var db = DbConnectionHelper.OpenOrmLiteConnection())
            using (var trans = db.OpenTransaction())
            {
                var existing = db.Single<Module>(m => m.ModuleId == moduleId && m.IsActive);
                if (existing == null)
                    throw new KeyNotFoundException($"Active Module ID {moduleId} was not found.");

                existing.ModuleName = dto.ModuleName.Trim();
                existing.Description = string.IsNullOrWhiteSpace(dto.Description) ? null : dto.Description!.Trim();
                existing.UpdatedAt = DateTime.UtcNow;

                ValidateBeforeSave(db, existing);
                db.Update(existing);
                AfterSave(db, existing);
                trans.Commit();
                updated = existing;
            }

            CacheHelper.Invalidate(AllModulesCacheKey);
            return updated;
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
        /// Updates an existing topic's module, name, and target hours.
        /// </summary>
        public Topic UpdateTopic(int topicId, dtoTopic dto)
        {
            ValidateBeforePresave(dto);

            using (var db = DbConnectionHelper.OpenOrmLiteConnection())
            using (var trans = db.OpenTransaction())
            {
                var existing = db.Single<Topic>(t => t.TopicId == topicId && t.IsActive);
                if (existing == null)
                    throw new KeyNotFoundException($"Active Topic ID {topicId} was not found.");

                existing.ModuleId = dto.ModuleId;
                existing.TopicName = dto.TopicName.Trim();
                existing.TargetHours = dto.TargetHours;
                existing.UpdatedAt = DateTime.UtcNow;

                ValidateBeforeSave(db, existing);
                db.Update(existing);
                trans.Commit();
                return existing;
            }
        }

        /// <summary>
        /// Stage 1 (Module): Validates dtoModule DataAnnotations.
        /// </summary>
        public void ValidateBeforePresave(dtoModule dto) => ValidationHelper.ValidateDto(dto);

        /// <summary>
        /// Stage 1 (Topic): Validates dtoTopic DataAnnotations.
        /// </summary>
        public void ValidateBeforePresave(dtoTopic dto) => ValidationHelper.ValidateDto(dto);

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
                throw new InvalidOperationException($"Module '{module.ModuleName}' already exists.");
        }

        /// <summary>
        /// Stage 3 (Topic): Checks parent module existence and unique topic name per module.
        /// </summary>
        public void ValidateBeforeSave(IDbConnection db, Topic topic)
        {
            if (!db.Exists<Module>(m => m.ModuleId == topic.ModuleId && m.IsActive))
                throw new KeyNotFoundException($"Active Module ID {topic.ModuleId} was not found.");

            if (db.Exists<Topic>(t => t.ModuleId == topic.ModuleId && t.TopicName == topic.TopicName && t.TopicId != topic.TopicId))
                throw new InvalidOperationException($"Topic '{topic.TopicName}' already exists in Module #{topic.ModuleId}.");
        }

        /// <summary>
        /// Stage 4 (Module): Persists Module POCO to MySQL.
        /// </summary>
        public void Save(IDbConnection db, Module module) => module.ModuleId = (int)db.Insert(module, selectIdentity: true);

        /// <summary>
        /// Stage 4 (Topic): Persists Topic POCO to MySQL.
        /// </summary>
        public void Save(IDbConnection db, Topic topic) => topic.TopicId = (int)db.Insert(topic, selectIdentity: true);

        /// <summary>
        /// Stage 5 (Module): Post-save hook (cache eviction runs strictly after trans.Commit()).
        /// </summary>
        public void AfterSave(IDbConnection db, Module module) { }

        /// <summary>
        /// Stage 5 (Topic): Seeds Progress rows for active Trainees in batches assigned parent module.
        /// </summary>
        public void AfterSave(IDbConnection db, Topic topic)
        {
            var batchIds = db.Select<BatchModule>(bm => bm.ModuleId == topic.ModuleId)
                             .Select(bm => bm.BatchId)
                             .ToList();
            if (batchIds.Count == 0) return;

            var traineeRole = db.Single<Role>(r => r.RoleName == "Trainee");
            if (traineeRole == null) return;

            var trainees = db.Select<Member>(m => m.IsActive && m.RoleId == traineeRole.RoleId && m.BatchId != null && Sql.In(m.BatchId, batchIds));
            foreach (var trainee in trainees)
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

        /// <summary>
        /// Stage 6: Soft-deletes a module and invalidates module cache.
        /// </summary>
        public void Delete(int moduleId)
        {
            using (var db = DbConnectionHelper.OpenOrmLiteConnection())
            {
                var module = db.SingleById<Module>(moduleId);
                if (module == null || !module.IsActive)
                    throw new KeyNotFoundException($"Active Module ID {moduleId} was not found.");

                module.IsActive = false;
                module.UpdatedAt = DateTime.UtcNow;
                db.Update(module);
            }

            CacheHelper.Invalidate(AllModulesCacheKey);
        }

        /// <summary>
        /// Stage 6: Soft-deletes a topic without breaking progress history.
        /// </summary>
        public void DeleteTopic(int topicId)
        {
            using (var db = DbConnectionHelper.OpenOrmLiteConnection())
            {
                var topic = db.SingleById<Topic>(topicId);
                if (topic == null || !topic.IsActive)
                    throw new KeyNotFoundException($"Active Topic ID {topicId} was not found.");

                topic.IsActive = false;
                topic.UpdatedAt = DateTime.UtcNow;
                db.Update(topic);
            }
        }
    }
}
