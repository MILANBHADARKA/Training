// Module Name: BLDiscussion.cs
// Purpose: DI-ready business logic for threaded batch/topic discussions.
// Description: Implements the 6-stage BL lifecycle enforcing parent-reply batch integrity.
// Author: Milan Bhadarka

using System.Data;
using ServiceStack.OrmLite;
using TrainingTrackerApiCore.DB;
using TrainingTrackerApiCore.Helpers;
using TrainingTrackerApiCore.Models.DTO;
using TrainingTrackerApiCore.Models.POCO;

namespace TrainingTrackerApiCore.BL
{
    /// <summary>
    /// Manages batch discussion threads and threaded replies (Scoped DI).
    /// </summary>
    public class BLDiscussion
    {
        private readonly DbConnectionHelper _connHelper;
        private readonly DbDiscussion _dbDiscussion;
        private readonly ValidationHelper _validator;

        public BLDiscussion(DbConnectionHelper connHelper, DbDiscussion dbDiscussion, ValidationHelper validator)
        {
            _connHelper = connHelper;
            _dbDiscussion = dbDiscussion;
            _validator = validator;
        }

        public Task<List<dtoDiscussionView>> GetThreadsAsync(int? batchId = null) => _dbDiscussion.GetDiscussionThreadsAsync(batchId);

        public Discussion PostMessage(dtoDiscussion dto, int authorMemberId)
        {
            ValidateBeforePresave(dto);
            Discussion post = Presave(dto, authorMemberId);

            using var db = _connHelper.OpenOrmLiteConnection();
            using var trans = db.OpenTransaction();
            ValidateBeforeSave(db, post);
            Save(db, post);
            AfterSave(post);
            trans.Commit();
            return post;
        }

        public void ValidateBeforePresave(dtoDiscussion dto) => _validator.ValidateOrThrow(dto);

        public Discussion Presave(dtoDiscussion dto, int authorMemberId)
        {
            return new Discussion
            {
                BatchId = dto.BatchId,
                TopicId = dto.TopicId,
                ParentId = dto.ParentId,
                MemberId = authorMemberId,
                Message = dto.Message.Trim(),
                IsActive = true,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };
        }

        public void ValidateBeforeSave(IDbConnection db, Discussion post)
        {
            if (!db.Exists<Batch>(b => b.BatchId == post.BatchId && b.IsActive))
                throw new KeyNotFoundException($"Active Batch ID {post.BatchId} was not found.");

            if (post.TopicId.HasValue && !db.Exists<Topic>(t => t.TopicId == post.TopicId.Value && t.IsActive))
                throw new KeyNotFoundException($"Active Topic ID {post.TopicId.Value} was not found.");

            if (post.ParentId.HasValue)
            {
                var parent = db.Single<Discussion>(d => d.DiscussionId == post.ParentId.Value && d.IsActive)
                    ?? throw new KeyNotFoundException($"Parent discussion ID {post.ParentId.Value} was not found.");

                if (parent.BatchId != post.BatchId)
                    throw new InvalidOperationException("Reply must target a parent discussion in the same batch.");
            }
        }

        public void Save(IDbConnection db, Discussion post)
        {
            post.DiscussionId = (int)db.Insert(post, selectIdentity: true);
        }

        public void AfterSave(Discussion post) { }

        public void Delete(int discussionId)
        {
            using var db = _connHelper.OpenOrmLiteConnection();
            var post = db.SingleById<Discussion>(discussionId);
            if (post == null || !post.IsActive)
                throw new KeyNotFoundException($"Active Discussion ID {discussionId} was not found.");

            post.IsActive = false;
            post.UpdatedAt = DateTime.UtcNow;
            db.Update(post);
        }
    }
}
