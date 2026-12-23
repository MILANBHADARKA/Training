// Module Name: BLModule.cs
// Purpose: DI-ready business logic for syllabus modules and topics.
// Description: Shared by both CLModuleController and Minimal APIs, implementing IMemoryCache and
//              the 6-stage BL lifecycle with transactional trainee progress seeding.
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
    /// Manages syllabus modules and child topics (Scoped DI).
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
        /// Retrieves a single active module by ID, or null if not found.
        /// </summary>
        /// <remarks>
        /// Called from: TrainingMinimalEndpoints.MapTrainingMinimalEndpoints()
        /// </remarks>
        /// <param name="id">Module ID.</param>
        /// <returns>Matching active Module POCO or null.</returns>
        public Module? GetById(int id)
        {
            using var db = _connHelper.OpenOrmLiteConnection();
            return db.Single<Module>(m => m.ModuleId == id && m.IsActive);
        }

        /// <summary>
        /// Retrieves active learning topics, optionally scoped to a specific module.
        /// </summary>
        /// <remarks>
        /// Called from: CLModuleController.GetTopics(), TrainingMinimalEndpoints.MapTrainingMinimalEndpoints()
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
        /// Creates a syllabus module through the transactional 6-stage BL lifecycle.
        /// </summary>
        /// <remarks>
        /// Called from: CLModuleController.CreateModule(), TrainingMinimalEndpoints.MapTrainingMinimalEndpoints()
        /// Process Logic:
        /// 1. ValidateBeforePresave(dto) -> Presave(dto)
        /// 2. ValidateBeforeSave(db, module) -> Save(db, module) -> AfterSave(db, module)
        /// </remarks>
        /// <param name="dto">Module payload DTO.</param>
        /// <returns>Created Module POCO.</returns>
        public Module CreateModule(dtoModule dto)
        {
            ValidateBeforePresave(dto);
            Module module = Presave(dto);

            using var db = _connHelper.OpenOrmLiteConnection();
            using var trans = db.OpenTransaction();
            ValidateBeforeSave(db, module);
            Save(db, module);
            AfterSave(db, module);
            trans.Commit();
            return module;
        }

        /// <summary>
        /// Creates a topic under a module and seeds Progress rows for assigned batch trainees.
        /// </summary>
        /// <remarks>
        /// Called from: CLModuleController.CreateTopic()
        /// Process Logic:
        /// 1. ValidateBeforePresave(dto) -> Presave(dto)
        /// 2. ValidateBeforeSave(db, topic) -> Save(db, topic) -> AfterSave(db, topic)
        /// </remarks>
        /// <param name="dto">Topic payload DTO.</param>
        /// <returns>Created Topic POCO.</returns>
        public Topic CreateTopic(dtoTopic dto)
        {
            ValidateBeforePresave(dto);
            Topic topic = Presave(dto);

            using var db = _connHelper.OpenOrmLiteConnection();
            using var trans = db.OpenTransaction();
            ValidateBeforeSave(db, topic);
            Save(db, topic);
            AfterSave(db, topic);
            trans.Commit();
            return topic;
        }

        /// <summary>
        /// Stage 1 (Module): Validates dtoModule DataAnnotations.
        /// </summary>
        /// <remarks>
        /// Called from: BLModule.CreateModule()
        /// </remarks>
        /// <param name="dto">Module DTO to validate.</param>
        public void ValidateBeforePresave(dtoModule dto) => _validator.ValidateOrThrow(dto);

        /// <summary>
        /// Stage 1 (Topic): Validates dtoTopic DataAnnotations.
        /// </summary>
        /// <remarks>
        /// Called from: BLModule.CreateTopic()
        /// </remarks>
        /// <param name="dto">Topic DTO to validate.</param>
        public void ValidateBeforePresave(dtoTopic dto) => _validator.ValidateOrThrow(dto);

        /// <summary>
        /// Stage 2 (Module): Maps dtoModule to a Module POCO.
        /// </summary>
        /// <remarks>
        /// Called from: BLModule.CreateModule()
        /// </remarks>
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
        /// <remarks>
        /// Called from: BLModule.CreateTopic()
        /// </remarks>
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
        /// <remarks>
        /// Called from: BLModule.CreateModule()
        /// </remarks>
        /// <param name="db">Active OrmLite transactional connection.</param>
        /// <param name="module">Prepared Module POCO.</param>
        public void ValidateBeforeSave(IDbConnection db, Module module)
        {
            if (db.Exists<Module>(m => m.ModuleName == module.ModuleName && m.ModuleId != module.ModuleId))
                throw new InvalidOperationException($"Module '{module.ModuleName}' already exists.");
        }

        /// <summary>
        /// Stage 3 (Topic): Ensures parent module is active and topic name is unique within it.
        /// </summary>
        /// <remarks>
        /// Called from: BLModule.CreateTopic()
        /// </remarks>
        /// <param name="db">Active OrmLite transactional connection.</param>
        /// <param name="topic">Prepared Topic POCO.</param>
        public void ValidateBeforeSave(IDbConnection db, Topic topic)
        {
            if (!db.Exists<Module>(m => m.ModuleId == topic.ModuleId && m.IsActive))
                throw new KeyNotFoundException($"Active Module ID {topic.ModuleId} was not found.");

            if (db.Exists<Topic>(t => t.ModuleId == topic.ModuleId && t.TopicName == topic.TopicName))
                throw new InvalidOperationException($"Topic '{topic.TopicName}' already exists inside Module #{topic.ModuleId}.");
        }

        /// <summary>
        /// Stage 4 (Module): Inserts Module record and captures generated ModuleId.
        /// </summary>
        /// <remarks>
        /// Called from: BLModule.CreateModule()
        /// </remarks>
        /// <param name="db">Active OrmLite transactional connection.</param>
        /// <param name="module">Module entity to insert.</param>
        public void Save(IDbConnection db, Module module)
        {
            module.ModuleId = (int)db.Insert(module, selectIdentity: true);
        }

        /// <summary>
        /// Stage 4 (Topic): Inserts Topic record and captures generated TopicId.
        /// </summary>
        /// <remarks>
        /// Called from: BLModule.CreateTopic()
        /// </remarks>
        /// <param name="db">Active OrmLite transactional connection.</param>
        /// <param name="topic">Topic entity to insert.</param>
        public void Save(IDbConnection db, Topic topic)
        {
            topic.TopicId = (int)db.Insert(topic, selectIdentity: true);
        }

        /// <summary>
        /// Stage 5 (Module): Invalidates cached active module list.
        /// </summary>
        /// <remarks>
        /// Called from: BLModule.CreateModule()
        /// </remarks>
        /// <param name="db">Active OrmLite transactional connection.</param>
        /// <param name="module">Saved Module entity.</param>
        public void AfterSave(IDbConnection db, Module module) => _cache.Remove(AllModulesCacheKey);

        /// <summary>
        /// Stage 5 (Topic): Seeds 'Not Started' Progress rows for trainees whose batches use this module.
        /// </summary>
        /// <remarks>
        /// Called from: BLModule.CreateTopic()
        /// Process Logic:
        /// 1. Finds all batches mapped to topic.ModuleId.
        /// 2. Inserts a default Progress record for each active trainee in those batches.
        /// </remarks>
        /// <param name="db">Active OrmLite transactional connection.</param>
        /// <param name="topic">Saved Topic entity.</param>
        public void AfterSave(IDbConnection db, Topic topic)
        {
            var batchIds = db.Select<BatchModule>(bm => bm.ModuleId == topic.ModuleId)
                             .Select(bm => bm.BatchId)
                             .ToList();

            if (batchIds.Count == 0) return;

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
        /// Stage 6 (Soft Delete): Deactivates an active module and clears the module cache.
        /// </summary>
        /// <remarks>
        /// Called from: CLModuleController.DeleteModule()
        /// </remarks>
        /// <param name="moduleId">Target module ID.</param>
        public void Delete(int moduleId)
        {
            using var db = _connHelper.OpenOrmLiteConnection();
            var module = db.SingleById<Module>(moduleId);
            if (module == null || !module.IsActive)
                throw new KeyNotFoundException($"Active Module ID {moduleId} was not found.");

            module.IsActive = false;
            module.UpdatedAt = DateTime.UtcNow;
            db.Update(module);
            _cache.Remove(AllModulesCacheKey);
        }
    }
}
