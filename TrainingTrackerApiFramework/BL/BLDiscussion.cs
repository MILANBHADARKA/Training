// Module Name: BLDiscussion.cs
// Purpose: Business logic for threaded batch/topic doubt discussions and replies.
// Description: Scopes Trainees strictly to their own batch, enforces author-only edits,
//              and allows author, Admin, or SrReconciler soft-deletes.
// Author: Milan Bhadarka

using System;
using System.Collections.Generic;
using System.Data;
using ServiceStack.OrmLite;
using TrainingTrackerApiFramework.DB;
using TrainingTrackerApiFramework.Helpers;
using TrainingTrackerApiFramework.Models.DTO;
using TrainingTrackerApiFramework.Models.POCO;

namespace TrainingTrackerApiFramework.BL
{
    /// <summary>
    /// Manages batch discussion threads and threaded replies.
    /// </summary>
    public class BLDiscussion
    {
        /// <summary>
        /// Retrieves discussions visible to caller (Trainees scoped strictly to their own batch).
        /// </summary>
        public List<dtoDiscussionView> GetThreads(int callerMemberId, string callerRole, int? batchId = null, int? topicId = null)
        {
            int? effectiveBatchId = batchId;
            if (string.Equals(callerRole, "Trainee", StringComparison.OrdinalIgnoreCase))
            {
                using (var db = DbConnectionHelper.OpenOrmLiteConnection())
                {
                    var member = db.Single<Member>(m => m.MemberId == callerMemberId && m.IsActive);
                    if (member?.BatchId == null) return new List<dtoDiscussionView>();
                    effectiveBatchId = member.BatchId.Value;
                }
            }

            return DbDiscussion.GetDiscussionThreads(effectiveBatchId, topicId);
        }

        /// <summary>
        /// Posts a doubt or reply through the full BL lifecycle (Trainees forced to own batch).
        /// </summary>
        public Discussion PostMessage(dtoDiscussion dto, int authorMemberId, string authorRole)
        {
            ValidateBeforePresave(dto);

            using (var db = DbConnectionHelper.OpenOrmLiteConnection())
            using (var trans = db.OpenTransaction())
            {
                int effectiveBatchId = dto.BatchId;
                if (string.Equals(authorRole, "Trainee", StringComparison.OrdinalIgnoreCase))
                {
                    var member = db.Single<Member>(m => m.MemberId == authorMemberId && m.IsActive);
                    if (member == null)
                        throw new KeyNotFoundException($"Active Member ID {authorMemberId} was not found.");
                    if (!member.BatchId.HasValue)
                        throw new InvalidOperationException("Trainee is not assigned to any batch.");
                    effectiveBatchId = member.BatchId.Value;
                }

                Discussion post = Presave(dto, authorMemberId, effectiveBatchId);
                ValidateBeforeSave(db, post);
                Save(db, post);
                AfterSave(db, post);
                trans.Commit();
                return post;
            }
        }

        /// <summary>
        /// Allows only the original author to edit their own active discussion message.
        /// </summary>
        public Discussion UpdateMessage(int discussionId, dtoUpdateDiscussion dto, int callerMemberId)
        {
            ValidationHelper.ValidateDto(dto);

            using (var db = DbConnectionHelper.OpenOrmLiteConnection())
            {
                var post = db.Single<Discussion>(d => d.DiscussionId == discussionId && d.IsActive);
                if (post == null)
                    throw new KeyNotFoundException($"Active Discussion ID {discussionId} was not found.");

                if (post.MemberId != callerMemberId)
                    throw new UnauthorizedAccessException("Only the original author can edit this discussion message.");

                post.Message = dto.Message.Trim();
                post.UpdatedAt = DateTime.UtcNow;
                db.Update(post);
                return post;
            }
        }

        /// <summary>
        /// Stage 1: Validates dtoDiscussion DataAnnotations.
        /// </summary>
        public void ValidateBeforePresave(dtoDiscussion dto) => ValidationHelper.ValidateDto(dto);

        /// <summary>
        /// Stage 2: Converts dtoDiscussion into Discussion POCO stamped with caller MemberId and enforced BatchId.
        /// </summary>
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
        /// Stage 3: Validates active Batch, optional Topic, and matching-batch Parent thread.
        /// </summary>
        public void ValidateBeforeSave(IDbConnection db, Discussion post)
        {
            if (!db.Exists<Batch>(b => b.BatchId == post.BatchId && b.IsActive))
                throw new KeyNotFoundException($"Active Batch ID {post.BatchId} was not found.");

            if (post.TopicId.HasValue && !db.Exists<Topic>(t => t.TopicId == post.TopicId.Value && t.IsActive))
                throw new KeyNotFoundException($"Active Topic ID {post.TopicId.Value} was not found.");

            if (post.ParentId.HasValue)
            {
                var parent = db.Single<Discussion>(d => d.DiscussionId == post.ParentId.Value && d.IsActive);
                if (parent == null)
                    throw new KeyNotFoundException($"Parent discussion ID {post.ParentId.Value} was not found.");

                if (parent.BatchId != post.BatchId)
                    throw new InvalidOperationException("Reply must target a parent discussion in the same batch.");
            }
        }

        /// <summary>
        /// Stage 4: Inserts Discussion POCO and populates generated DiscussionId.
        /// </summary>
        public void Save(IDbConnection db, Discussion post) => post.DiscussionId = (int)db.Insert(post, selectIdentity: true);

        /// <summary>
        /// Stage 5: Post-save hook after discussion creation.
        /// </summary>
        public void AfterSave(IDbConnection db, Discussion post) => CacheHelper.InvalidateByPrefix("discussions_");

        /// <summary>
        /// Stage 6: Soft-deletes a discussion post (author, Admin, or SrReconciler only).
        /// </summary>
        public void Delete(int discussionId, int callerMemberId, string callerRole)
        {
            using (var db = DbConnectionHelper.OpenOrmLiteConnection())
            {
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
}
