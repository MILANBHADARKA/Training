// Module Name: BLModule.cs
// Purpose: DI-ready business logic for syllabus modules and topics.
// Description: Shared by CLModuleController and Minimal APIs, supporting full CRUD, Trainee batch
//              scoping, post-commit IMemoryCache invalidation, and dynamic Trainee progress seeding.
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
    /// Manages syllabus modules and child topics with role-scoped reads (Scoped DI).
    /// </summary>
    public class BLModule
    {
        private const string AllModulesCacheKey = "core_modules_all_active";

        private readonly DbConnectionHelper _connHelper;
        private readonly IMemoryCache _cache;
        private readonly ValidationHelper _validator;

        /// <summary>
        /// Initializes BLModule with DI-managed connection factory, IMemoryCache, and validator.
        /// </summary>
        /// <param name="connHelper">Connection factory for OrmLite access.</param>
        /// <param name="cache">In-memory cache for active module list.</param>
        /// <param name="validator">DataAnnotations DTO validator.</param>
        public BLModule(DbConnectionHelper connHelper, IMemoryCache cache, ValidationHelper validator)
        {
            _connHelper = connHelper;
            _cache = cache;
            _validator = validator;
        }

        /// <summary>
        /// Retrieves all active syllabus modules using a 60-second IMemoryCache entry.
        /// </summary>
        /// <remarks>
        /// Called from: CLModuleController.GetAllModules()
        /// </remarks>
        /// <returns>List of active Module POCOs.</returns>
        public List<Module> GetAllModules()
        {
            return _cache.GetOrCreate(AllModulesCacheKey, entry =>
            {
                entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(60);
                using var db = _connHelper.OpenOrmLiteConnection();
                return db.Select<Module>(m => m.IsActive);
            }) ?? new List<Module>();
        }

        /// <summary>
        /// Retrieves active modules visible to caller (Trainees scoped strictly to their own batch).
        /// </summary>
        /// <remarks>
        /// Called from: CLModuleController.GetAllModules()
        /// </remarks>
        /// <param name="callerMemberId">Authenticated caller member ID.</param>
        /// <param name="callerRole">Authenticated caller role name.</param>
        /// <returns>List of permitted active Module POCOs.</returns>
        public List<Module> GetModulesForCaller(int callerMemberId, string callerRole)
        {
            if (!string.Equals(callerRole, "Trainee", StringComparison.OrdinalIgnoreCase))
            {
                return GetAllModules();
            }

            using var db = _connHelper.OpenOrmLiteConnection();
            var member = db.Single<Member>(m => m.MemberId == callerMemberId && m.IsActive);
            if (member?.BatchId == null) return new List<Module>();

            var moduleIds = db.Select<BatchModule>(bm => bm.BatchId == member.BatchId.Value)
                              .Select(bm => bm.ModuleId)
                              .ToList();
            if (moduleIds.Count == 0) return new List<Module>();

            return db.Select<Module>(m => m.IsActive && Sql.In(m.ModuleId, moduleIds));
        }

        /// <summary>
        /// Retrieves a single active module by ID, or null if not found.
        /// </summary>
        /// <remarks>
        /// Called from: CLModuleController.GetById(), TrainingMinimalEndpoints.MapTrainingMinimalEndpoints()
        /// </remarks>
        /// <param name="id">Module ID.</param>
        /// <returns>Matching active Module POCO or null.</returns>
        public Module? GetById(int id)
        {
            using var db = _connHelper.OpenOrmLiteConnection();
            return db.Single<Module>(m => m.ModuleId == id && m.IsActive);
        }

        /// <summary>
        /// Checks whether a module is assigned to the specified member's batch.
        /// </summary>
        /// <remarks>
        /// Called from: CLModuleController.GetById(), CLModuleController.GetTopicById()
        /// </remarks>
        /// <param name="memberId">Trainee member ID.</param>
        /// <param name="moduleId">Module ID to verify.</param>
        /// <returns>True when assigned to member's batch.</returns>
        public bool IsModuleAssignedToMember(int memberId, int moduleId)
        {
            using var db = _connHelper.OpenOrmLiteConnection();
            var member = db.Single<Member>(m => m.MemberId == memberId && m.IsActive);
            if (member?.BatchId == null) return false;
            return db.Exists<BatchModule>(bm => bm.BatchId == member.BatchId.Value && bm.ModuleId == moduleId);
        }

        /// <summary>
        /// Retrieves active learning topics, optionally scoped to a specific module.
        /// </summary>
        /// <remarks>
        /// Called from: TrainingMinimalEndpoints.MapTrainingMinimalEndpoints()
        /// </remarks>
        /// <param name="moduleId">Optional parent module filter.</param>
        /// <returns>List of active Topic POCOs.</returns>
        public List<Topic> GetTopics(int? moduleId = null)
        {
            using var db = _connHelper.OpenOrmLiteConnection();
            return moduleId.HasValue
                ? db.Select<Topic>(t => t.IsActive && t.ModuleId == moduleId.Value)
                : db.Select<Topic>(t => t.IsActive);
        }

        /// <summary>
        /// Retrieves active topics visible to caller (Trainees restricted to own batch's assigned modules).
        /// </summary>
        /// <remarks>
        /// Called from: CLModuleController.GetTopics()
        /// </remarks>
        /// <param name="callerMemberId">Authenticated caller member ID.</param>
        /// <param name="callerRole">Authenticated caller role name.</param>
        /// <param name="moduleId">Optional parent module filter.</param>
        /// <returns>List of permitted active Topic POCOs.</returns>
        public List<Topic> GetTopicsForCaller(int callerMemberId, string callerRole, int? moduleId = null)
        {
            if (!string.Equals(callerRole, "Trainee", StringComparison.OrdinalIgnoreCase))
            {
                return GetTopics(moduleId);
            }

            using var db = _connHelper.OpenOrmLiteConnection();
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

        /// <summary>
        /// Retrieves a single active topic by ID.
        /// </summary>
        /// <remarks>
        /// Called from: CLModuleController.GetTopicById()
        /// </remarks>
        /// <param name="topicId">Topic ID.</param>
        /// <returns>Matching active Topic POCO.</returns>
        public Topic GetTopicById(int topicId)
        {
            using var db = _connHelper.OpenOrmLiteConnection();
            return db.Single<Topic>(t => t.TopicId == topicId && t.IsActive)
                ?? throw new KeyNotFoundException($"Active Topic ID {topicId} was not found.");
        }

        /// <summary>
        /// Creates a syllabus module through the transactional 6-stage BL lifecycle.
        /// </summary>
        /// <remarks>
        /// Called from: CLModuleController.CreateModule(), TrainingMinimalEndpoints.MapTrainingMinimalEndpoints()
        /// </remarks>
        /// <param name="dto">Module payload DTO.</param>
        /// <returns>Created Module POCO.</returns>
        public Module CreateModule(dtoModule dto)
        {
            ValidateBeforePresave(dto);
            Module module = Presave(dto);
            module.ModuleId = 0;

            using (var db = _connHelper.OpenOrmLiteConnection())
            using (var trans = db.OpenTransaction())
            {
                ValidateBeforeSave(db, module);
                Save(db, module);
                AfterSave(db, module);
                trans.Commit();
            }

            _cache.Remove(AllModulesCacheKey);
            return module;
        }

        /// <summary>
        /// Updates an existing syllabus module and invalidates the module cache after commit.
        /// </summary>
        /// <remarks>
        /// Called from: CLModuleController.UpdateModule()
        /// </remarks>
        /// <param name="moduleId">Target module ID.</param>
        /// <param name="dto">Updated module DTO.</param>
        /// <returns>Updated Module POCO.</returns>
        public Module UpdateModule(int moduleId, dtoModule dto)
        {
            ValidateBeforePresave(dto);

            Module updated;
            using (var db = _connHelper.OpenOrmLiteConnection())
            using (var trans = db.OpenTransaction())
            {
                var existing = db.Single<Module>(m => m.ModuleId == moduleId && m.IsActive)
                    ?? throw new KeyNotFoundException($"Active Module ID {moduleId} was not found.");

                existing.ModuleName = dto.ModuleName.Trim();
                existing.Description = string.IsNullOrWhiteSpace(dto.Description) ? null : dto.Description.Trim();
                existing.UpdatedAt = DateTime.UtcNow;

                ValidateBeforeSave(db, existing);
                db.Update(existing);
                AfterSave(db, existing);
                trans.Commit();
                updated = existing;
            }

            _cache.Remove(AllModulesCacheKey);
            return updated;
        }

        /// <summary>
        /// Creates a topic under a module and seeds Progress rows for assigned batch trainees.
        /// </summary>
        /// <remarks>
        /// Called from: CLModuleController.CreateTopic()
        /// </remarks>
        /// <param name="dto">Topic payload DTO.</param>
        /// <returns>Created Topic POCO.</returns>
        public Topic CreateTopic(dtoTopic dto)
        {
            ValidateBeforePresave(dto);
            Topic topic = Presave(dto);

            using (var db = _connHelper.OpenOrmLiteConnection())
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
        /// Updates an existing topic's name, module assignment, and target hours.
        /// </summary>
        /// <remarks>
        /// Called from: CLModuleController.UpdateTopic()
        /// </remarks>
        /// <param name="topicId">Target topic ID.</param>
        /// <param name="dto">Updated topic DTO.</param>
        /// <returns>Updated Topic POCO.</returns>
        public Topic UpdateTopic(int topicId, dtoTopic dto)
        {
            ValidateBeforePresave(dto);

            Topic updated;
            using (var db = _connHelper.OpenOrmLiteConnection())
            using (var trans = db.OpenTransaction())
            {
                var existing = db.Single<Topic>(t => t.TopicId == topicId && t.IsActive)
                    ?? throw new KeyNotFoundException($"Active Topic ID {topicId} was not found.");

                existing.ModuleId = dto.ModuleId;
                existing.TopicName = dto.TopicName.Trim();
                existing.TargetHours = dto.TargetHours;
                existing.UpdatedAt = DateTime.UtcNow;

                ValidateBeforeSave(db, existing);
                db.Update(existing);
                trans.Commit();
                updated = existing;
            }
            return updated;
        }

        /// <summary>
        /// Stage 1 (Module): Validates dtoModule DataAnnotations.
        /// </summary>
        /// <param name="dto">Module DTO to validate.</param>
        public void ValidateBeforePresave(dtoModule dto) => _validator.ValidateOrThrow(dto);

        /// <summary>
        /// Stage 1 (Topic): Validates dtoTopic DataAnnotations.
        /// </summary>
        /// <param name="dto">Topic DTO to validate.</param>
        public void ValidateBeforePresave(dtoTopic dto) => _validator.ValidateOrThrow(dto);

        /// <summary>
        /// Stage 2 (Module): Maps dtoModule to a Module POCO.
        /// </summary>
        /// <param name="dto">Validated module DTO.</param>
        /// <returns>New Module entity.</returns>
        public Module Presave(dtoModule dto)
        {
            return new Module
            {
                ModuleId = dto.ModuleId,
                ModuleName = dto.ModuleName.Trim(),
                Description = string.IsNullOrWhiteSpace(dto.Description) ? null : dto.Description.Trim(),
                IsActive = true,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };
        }

        /// <summary>
        /// Stage 2 (Topic): Maps dtoTopic to a Topic POCO.
        /// </summary>
        /// <param name="dto">Validated topic DTO.</param>
        /// <returns>New Topic entity.</returns>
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
        /// Stage 3 (Module): Ensures ModuleName is unique.
        /// </summary>
        /// <param name="db">Active OrmLite connection.</param>
        /// <param name="module">Prepared Module POCO.</param>
        public void ValidateBeforeSave(IDbConnection db, Module module)
        {
            if (db.Exists<Module>(m => m.ModuleName == module.ModuleName && m.ModuleId != module.ModuleId))
                throw new InvalidOperationException($"Module '{module.ModuleName}' already exists.");
        }

        /// <summary>
        /// Stage 3 (Topic): Ensures parent module is active and topic name is unique within it.
        /// </summary>
        /// <param name="db">Active OrmLite connection.</param>
        /// <param name="topic">Prepared Topic POCO.</param>
        public void ValidateBeforeSave(IDbConnection db, Topic topic)
        {
            if (!db.Exists<Module>(m => m.ModuleId == topic.ModuleId && m.IsActive))
                throw new KeyNotFoundException($"Active Module ID {topic.ModuleId} was not found.");

            if (db.Exists<Topic>(t => t.ModuleId == topic.ModuleId && t.TopicName == topic.TopicName && t.TopicId != topic.TopicId))
                throw new InvalidOperationException($"Topic '{topic.TopicName}' already exists inside Module #{topic.ModuleId}.");
        }

        /// <summary>
        /// Stage 4 (Module): Inserts Module record and captures generated ModuleId.
        /// </summary>
        /// <param name="db">Active OrmLite connection.</param>
        /// <param name="module">Module entity to insert.</param>
        public void Save(IDbConnection db, Module module)
        {
            module.ModuleId = (int)db.Insert(module, selectIdentity: true);
        }

        /// <summary>
        /// Stage 4 (Topic): Inserts Topic record and captures generated TopicId.
        /// </summary>
        /// <param name="db">Active OrmLite connection.</param>
        /// <param name="topic">Topic entity to insert.</param>
        public void Save(IDbConnection db, Topic topic)
        {
            topic.TopicId = (int)db.Insert(topic, selectIdentity: true);
        }

        /// <summary>
        /// Stage 5 (Module): Post-save hook (cache eviction runs after trans.Commit()).
        /// </summary>
        /// <param name="db">Active OrmLite connection.</param>
        /// <param name="module">Saved Module entity.</param>
        public void AfterSave(IDbConnection db, Module module) { }

        /// <summary>
        /// Stage 5 (Topic): Seeds 'Not Started' Progress rows for active Trainees whose batches use this module.
        /// </summary>
        /// <param name="db">Active OrmLite connection.</param>
        /// <param name="topic">Saved Topic entity.</param>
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
        /// Stage 6 (Soft Delete): Deactivates an active module and clears the module cache.
        /// </summary>
        /// <remarks>
        /// Called from: CLModuleController.DeleteModule()
        /// </remarks>
        /// <param name="moduleId">Target module ID.</param>
        public void Delete(int moduleId)
        {
            using (var db = _connHelper.OpenOrmLiteConnection())
            {
                var module = db.SingleById<Module>(moduleId);
                if (module == null || !module.IsActive)
                    throw new KeyNotFoundException($"Active Module ID {moduleId} was not found.");

                module.IsActive = false;
                module.UpdatedAt = DateTime.UtcNow;
                db.Update(module);
            }

            _cache.Remove(AllModulesCacheKey);
        }

        /// <summary>
        /// Stage 6 (Soft Delete): Deactivates an active topic without breaking progress history.
        /// </summary>
        /// <remarks>
        /// Called from: CLModuleController.DeleteTopic()
        /// </remarks>
        /// <param name="topicId">Target topic ID.</param>
        public void DeleteTopic(int topicId)
        {
            using var db = _connHelper.OpenOrmLiteConnection();
            var topic = db.SingleById<Topic>(topicId);
            if (topic == null || !topic.IsActive)
                throw new KeyNotFoundException($"Active Topic ID {topicId} was not found.");

            topic.IsActive = false;
            topic.UpdatedAt = DateTime.UtcNow;
            db.Update(topic);
        }
    }
}
