// Module Name: BLDiscussion.cs
// Purpose: Business logic for threaded batch/topic doubt discussions and replies.
// Description: Implements ValidateBeforePresave, Presave, ValidateBeforeSave, Save, AfterSave,
//              and soft-Delete operations enforcing parent-child batch integrity.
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
        /// Retrieves active discussions optionally filtered by batch ID.
        /// </summary>
        public List<dtoDiscussionView> GetThreads(int? batchId = null)
        {
            return DbDiscussion.GetDiscussionThreads(batchId);
        }

        /// <summary>
        /// Posts a doubt or reply through the full BL lifecycle inside a transaction.
        /// </summary>
        public Discussion PostMessage(dtoDiscussion dto, int authorMemberId)
        {
            ValidateBeforePresave(dto);
            Discussion post = Presave(dto, authorMemberId);

            using (var db = DbConnectionHelper.OpenOrmLiteConnection())
            using (var trans = db.OpenTransaction())
            {
                ValidateBeforeSave(db, post);
                Save(db, post);
                AfterSave(db, post);
                trans.Commit();
            }

            return post;
        }

        /// <summary>
        /// Stage 1: Validates dtoDiscussion DataAnnotations.
        /// </summary>
        public void ValidateBeforePresave(dtoDiscussion dto)
        {
            ValidationHelper.ValidateDto(dto);
        }

        /// <summary>
        /// Stage 2: Converts dtoDiscussion into Discussion POCO stamped with caller MemberId.
        /// </summary>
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
        /// Stage 3: Validates active Batch, optional Topic, and matching-batch Parent thread.
        /// </summary>
        public void ValidateBeforeSave(IDbConnection db, Discussion post)
        {
            if (!db.Exists<Batch>(b => b.BatchId == post.BatchId && b.IsActive))
            {
                throw new KeyNotFoundException($"Active Batch ID {post.BatchId} was not found.");
            }

            if (post.TopicId.HasValue && !db.Exists<Topic>(t => t.TopicId == post.TopicId.Value && t.IsActive))
            {
                throw new KeyNotFoundException($"Active Topic ID {post.TopicId.Value} was not found.");
            }

            if (post.ParentId.HasValue)
            {
                var parent = db.Single<Discussion>(d => d.DiscussionId == post.ParentId.Value && d.IsActive);
                if (parent == null)
                {
                    throw new KeyNotFoundException($"Parent discussion ID {post.ParentId.Value} was not found.");
                }

                if (parent.BatchId != post.BatchId)
                {
                    throw new InvalidOperationException("Reply must target a parent discussion in the same batch.");
                }
            }
        }

        /// <summary>
        /// Stage 4: Inserts Discussion POCO and populates generated DiscussionId.
        /// </summary>
        public void Save(IDbConnection db, Discussion post)
        {
            long id = db.Insert(post, selectIdentity: true);
            post.DiscussionId = (int)id;
        }

        /// <summary>
        /// Stage 5: Post-save hook after discussion creation.
        /// </summary>
        public void AfterSave(IDbConnection db, Discussion post)
        {
            CacheHelper.InvalidateByPrefix("discussions_");
        }

        /// <summary>
        /// Stage 6: Soft-deletes a discussion post.
        /// </summary>
        public void Delete(int discussionId)
        {
            using (var db = DbConnectionHelper.OpenOrmLiteConnection())
            {
                var post = db.SingleById<Discussion>(discussionId);
                if (post == null || !post.IsActive)
                {
                    throw new KeyNotFoundException($"Active Discussion ID {discussionId} was not found.");
                }

                post.IsActive = false;
                post.UpdatedAt = DateTime.UtcNow;
                db.Update(post);
            }
        }
    }
}
