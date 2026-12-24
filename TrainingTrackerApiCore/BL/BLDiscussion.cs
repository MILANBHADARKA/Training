// Module Name: BLDiscussion.cs
// Purpose: DI-ready business logic for threaded batch/topic discussions.
// Description: Scopes Trainees strictly to their own batch for reads/writes, enforces author-only
//              edits, allows author or Admin/SrReconciler soft-deletes, and validates thread integrity.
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
    /// Manages batch discussion threads and replies with ownership and batch scoping rules (Scoped DI).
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
        /// Retrieves discussion threads visible to caller (Trainees strictly scoped to own batch).
        /// </summary>
        /// <remarks>
        /// Called from: CLDiscussionController.GetThreads()
        /// </remarks>
        /// <param name="callerMemberId">Authenticated caller member ID.</param>
        /// <param name="callerRole">Authenticated caller role name.</param>
        /// <param name="batchId">Optional batch ID filter (overridden for Trainees).</param>
        /// <param name="topicId">Optional topic ID filter.</param>
        /// <returns>List of joined discussion view DTOs.</returns>
        public Task<List<dtoDiscussionView>> GetThreadsAsync(int callerMemberId, string callerRole, int? batchId = null, int? topicId = null)
        {
            int? effectiveBatchId = batchId;
            if (string.Equals(callerRole, "Trainee", StringComparison.OrdinalIgnoreCase))
            {
                using var db = _connHelper.OpenOrmLiteConnection();
                var member = db.Single<Member>(m => m.MemberId == callerMemberId && m.IsActive);
                if (member?.BatchId == null) return Task.FromResult(new List<dtoDiscussionView>());
                effectiveBatchId = member.BatchId.Value;
            }

            return _dbDiscussion.GetDiscussionThreadsAsync(effectiveBatchId, topicId);
        }

        /// <summary>
        /// Creates a root discussion message or threaded reply (Trainees forced to their own batch).
        /// </summary>
        /// <remarks>
        /// Called from: CLDiscussionController.PostMessage()
        /// </remarks>
        /// <param name="dto">Discussion payload.</param>
        /// <param name="authorMemberId">Authenticated author member ID.</param>
        /// <param name="authorRole">Authenticated author role name.</param>
        /// <returns>Saved Discussion POCO.</returns>
        public Discussion PostMessage(dtoDiscussion dto, int authorMemberId, string authorRole)
        {
            ValidateBeforePresave(dto);

            using var db = _connHelper.OpenOrmLiteConnection();
            using var trans = db.OpenTransaction();

            int effectiveBatchId = dto.BatchId;
            if (string.Equals(authorRole, "Trainee", StringComparison.OrdinalIgnoreCase))
            {
                var member = db.Single<Member>(m => m.MemberId == authorMemberId && m.IsActive)
                    ?? throw new KeyNotFoundException($"Active Member ID {authorMemberId} was not found.");
                if (!member.BatchId.HasValue)
                    throw new InvalidOperationException("Trainee is not assigned to any batch.");
                effectiveBatchId = member.BatchId.Value;
            }

            Discussion post = Presave(dto, authorMemberId, effectiveBatchId);
            ValidateBeforeSave(db, post);
            Save(db, post);
            AfterSave(post);
            trans.Commit();
            return post;
        }

        /// <summary>
        /// Allows only the original author to edit their own active discussion message.
        /// </summary>
        /// <remarks>
        /// Called from: CLDiscussionController.UpdateMessage()
        /// </remarks>
        /// <param name="discussionId">Target discussion ID.</param>
        /// <param name="dto">Updated message DTO.</param>
        /// <param name="callerMemberId">Authenticated caller member ID.</param>
        /// <returns>Updated Discussion POCO.</returns>
        public Discussion UpdateMessage(int discussionId, dtoUpdateDiscussion dto, int callerMemberId)
        {
            _validator.ValidateOrThrow(dto);

            using var db = _connHelper.OpenOrmLiteConnection();
            var post = db.Single<Discussion>(d => d.DiscussionId == discussionId && d.IsActive)
                ?? throw new KeyNotFoundException($"Active Discussion ID {discussionId} was not found.");

            if (post.MemberId != callerMemberId)
                throw new UnauthorizedAccessException("Only the original author can edit this discussion message.");

            post.Message = dto.Message.Trim();
            post.UpdatedAt = DateTime.UtcNow;
            db.Update(post);
            return post;
        }

        /// <summary>
        /// Stage 1: Validates dtoDiscussion DataAnnotations.
        /// </summary>
        /// <param name="dto">Discussion DTO to validate.</param>
        public void ValidateBeforePresave(dtoDiscussion dto) => _validator.ValidateOrThrow(dto);

        /// <summary>
        /// Stage 2: Maps dtoDiscussion, author ID, and enforced batch ID into a Discussion POCO.
        /// </summary>
        /// <param name="dto">Validated discussion DTO.</param>
        /// <param name="authorMemberId">Authenticated author ID.</param>
        /// <param name="effectiveBatchId">Batch ID enforced by server.</param>
        /// <returns>New Discussion entity.</returns>
        public Discussion Presave(dtoDiscussion dto, int authorMemberId, int effectiveBatchId)
        {
            return new Discussion
            {
                BatchId = effectiveBatchId,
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
        /// <param name="db">Active OrmLite connection.</param>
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
        /// <param name="db">Active OrmLite connection.</param>
        /// <param name="post">Discussion entity to insert.</param>
        public void Save(IDbConnection db, Discussion post)
        {
            post.DiscussionId = (int)db.Insert(post, selectIdentity: true);
        }

        /// <summary>
        /// Stage 5: Post-save hook reserved for notifications or real-time broadcast events.
        /// </summary>
        /// <param name="post">Saved Discussion entity.</param>
        public void AfterSave(Discussion post) { }

        /// <summary>
        /// Stage 6 (Soft Delete): Allows author, Admin, or SrReconciler to soft-delete a post.
        /// </summary>
        /// <remarks>
        /// Called from: CLDiscussionController.DeleteMessage()
        /// </remarks>
        /// <param name="discussionId">Target discussion ID.</param>
        /// <param name="callerMemberId">Authenticated caller member ID.</param>
        /// <param name="callerRole">Authenticated caller role name.</param>
        public void Delete(int discussionId, int callerMemberId, string callerRole)
        {
            using var db = _connHelper.OpenOrmLiteConnection();
            var post = db.SingleById<Discussion>(discussionId);
            if (post == null || !post.IsActive)
                throw new KeyNotFoundException($"Active Discussion ID {discussionId} was not found.");

            bool isOwner = post.MemberId == callerMemberId;
            bool isModerator = string.Equals(callerRole, "Admin", StringComparison.OrdinalIgnoreCase)
                               || string.Equals(callerRole, "SrReconciler", StringComparison.OrdinalIgnoreCase);

            if (!isOwner && !isModerator)
                throw new UnauthorizedAccessException("Only the author, Admin, or SrReconciler can delete this discussion message.");

            post.IsActive = false;
            post.UpdatedAt = DateTime.UtcNow;
            db.Update(post);
        }
    }
}
