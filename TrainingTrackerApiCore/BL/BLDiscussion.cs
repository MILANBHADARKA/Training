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

        /// <summary>
        /// Initializes BLDiscussion with DI-managed connection factory, DbDiscussion, and validator.
        /// </summary>
        /// <param name="connHelper">Connection factory for OrmLite access.</param>
        /// <param name="dbDiscussion">Async SQL helper for discussion thread queries.</param>
        /// <param name="validator">DataAnnotations DTO validator.</param>
        public BLDiscussion(DbConnectionHelper connHelper, DbDiscussion dbDiscussion, ValidationHelper validator)
        {
            _connHelper = connHelper;
            _dbDiscussion = dbDiscussion;
            _validator = validator;
        }

        /// <summary>
        /// Retrieves active discussion threads, optionally filtered by batch.
        /// </summary>
        /// <remarks>
        /// Called from: CLDiscussionController.GetThreads()
        /// </remarks>
        /// <param name="batchId">Optional batch ID filter.</param>
        /// <returns>List of joined discussion view DTOs.</returns>
        public Task<List<dtoDiscussionView>> GetThreadsAsync(int? batchId = null) => _dbDiscussion.GetDiscussionThreadsAsync(batchId);

        /// <summary>
        /// Creates a root discussion message or threaded reply via the 6-stage BL lifecycle.
        /// </summary>
        /// <remarks>
        /// Called from: CLDiscussionController.PostMessage()
        /// Process Logic:
        /// 1. ValidateBeforePresave(dto) -> Presave(dto, authorMemberId)
        /// 2. ValidateBeforeSave(db, post) -> verifies batch, optional topic, and parent batch match
        /// 3. Save(db, post) -> AfterSave(post)
        /// </remarks>
        /// <param name="dto">Discussion payload.</param>
        /// <param name="authorMemberId">Authenticated author member ID.</param>
        /// <returns>Saved Discussion POCO.</returns>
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

        /// <summary>
        /// Stage 1: Validates dtoDiscussion DataAnnotations.
        /// </summary>
        /// <remarks>
        /// Called from: BLDiscussion.PostMessage()
        /// </remarks>
        /// <param name="dto">Discussion DTO to validate.</param>
        public void ValidateBeforePresave(dtoDiscussion dto) => _validator.ValidateOrThrow(dto);

        /// <summary>
        /// Stage 2: Maps dtoDiscussion and caller MemberId into a Discussion POCO.
        /// </summary>
        /// <remarks>
        /// Called from: BLDiscussion.PostMessage()
        /// </remarks>
        /// <param name="dto">Validated discussion DTO.</param>
        /// <param name="authorMemberId">Authenticated author ID.</param>
        /// <returns>New Discussion entity.</returns>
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

        /// <summary>
        /// Stage 3: Ensures referenced batch, optional topic, and parent reply belong together.
        /// </summary>
        /// <remarks>
        /// Called from: BLDiscussion.PostMessage()
        /// </remarks>
        /// <param name="db">Active OrmLite transactional connection.</param>
        /// <param name="post">Prepared Discussion POCO.</param>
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

        /// <summary>
        /// Stage 4: Inserts the Discussion row and captures its generated DiscussionId.
        /// </summary>
        /// <remarks>
        /// Called from: BLDiscussion.PostMessage()
        /// </remarks>
        /// <param name="db">Active OrmLite transactional connection.</param>
        /// <param name="post">Discussion entity to insert.</param>
        public void Save(IDbConnection db, Discussion post)
        {
            post.DiscussionId = (int)db.Insert(post, selectIdentity: true);
        }

        /// <summary>
        /// Stage 5: Post-save hook reserved for notifications or real-time broadcast events.
        /// </summary>
        /// <remarks>
        /// Called from: BLDiscussion.PostMessage()
        /// </remarks>
        /// <param name="post">Saved Discussion entity.</param>
        public void AfterSave(Discussion post) { }

        /// <summary>
        /// Stage 6 (Soft Delete): Marks an active discussion message inactive.
        /// </summary>
        /// <remarks>
        /// Called from: CLDiscussionController.DeleteMessage()
        /// </remarks>
        /// <param name="discussionId">Target discussion ID.</param>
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
