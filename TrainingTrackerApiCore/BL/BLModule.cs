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

        public BLModule(DbConnectionHelper connHelper, IMemoryCache cache, ValidationHelper validator)
        {
            _connHelper = connHelper;
            _cache = cache;
            _validator = validator;
        }

        public List<Module> GetAllModules()
        {
            return _cache.GetOrCreate(AllModulesCacheKey, entry =>
            {
                entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(60);
                using var db = _connHelper.OpenOrmLiteConnection();
                return db.Select<Module>(m => m.IsActive);
            }) ?? new List<Module>();
        }

        public Module? GetById(int id)
        {
            using var db = _connHelper.OpenOrmLiteConnection();
            return db.Single<Module>(m => m.ModuleId == id && m.IsActive);
        }

        public List<Topic> GetTopics(int? moduleId = null)
        {
            using var db = _connHelper.OpenOrmLiteConnection();
            return moduleId.HasValue
                ? db.Select<Topic>(t => t.IsActive && t.ModuleId == moduleId.Value)
                : db.Select<Topic>(t => t.IsActive);
        }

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

        public void ValidateBeforePresave(dtoModule dto) => _validator.ValidateOrThrow(dto);
        public void ValidateBeforePresave(dtoTopic dto) => _validator.ValidateOrThrow(dto);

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

        public void ValidateBeforeSave(IDbConnection db, Module module)
        {
            if (db.Exists<Module>(m => m.ModuleName == module.ModuleName && m.ModuleId != module.ModuleId))
                throw new InvalidOperationException($"Module '{module.ModuleName}' already exists.");
        }

        public void ValidateBeforeSave(IDbConnection db, Topic topic)
        {
            if (!db.Exists<Module>(m => m.ModuleId == topic.ModuleId && m.IsActive))
                throw new KeyNotFoundException($"Active Module ID {topic.ModuleId} was not found.");

            if (db.Exists<Topic>(t => t.ModuleId == topic.ModuleId && t.TopicName == topic.TopicName))
                throw new InvalidOperationException($"Topic '{topic.TopicName}' already exists inside Module #{topic.ModuleId}.");
        }

        public void Save(IDbConnection db, Module module)
        {
            module.ModuleId = (int)db.Insert(module, selectIdentity: true);
        }

        public void Save(IDbConnection db, Topic topic)
        {
            topic.TopicId = (int)db.Insert(topic, selectIdentity: true);
        }

        public void AfterSave(IDbConnection db, Module module) => _cache.Remove(AllModulesCacheKey);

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
