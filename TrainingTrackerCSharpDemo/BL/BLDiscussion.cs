// Module Name: BLDiscussion.cs
// Purpose: Business logic for batch/topic doubt discussions and threaded replies.
// Description: Implements ValidateBeforePresave, Presave, ValidateBeforeSave, Save, AfterSave,
//              and Delete hooks for doubt threads with parent-reply integrity checks.
// Author: Milan Bhadarka

using System;
using System.Collections.Generic;
using System.Data;
using ServiceStack.OrmLite;
using TrainingTrackerCSharpDemo.DB;
using TrainingTrackerCSharpDemo.Helpers;
using TrainingTrackerCSharpDemo.Models.DTO;
using TrainingTrackerCSharpDemo.Models.POCO;

namespace TrainingTrackerCSharpDemo.BL
{
    /// <summary>
    /// Manages doubt questions and threaded replies across training batches.
    /// </summary>
    public class BLDiscussion
    {
        /// <summary>
        /// Retrieves active discussions and replies optionally filtered by batch ID.
        /// </summary>
        /// <remarks>
        /// Called from: CLDiscussionController.GetThreads()
        /// Process Logic:
        /// 1. Calls DbDiscussion.GetDiscussionThreads().
        /// </remarks>
        /// <param name="batchId">Optional batch ID filter.</param>
        /// <returns>List of dtoDiscussionView items.</returns>
        public List<dtoDiscussionView> GetDiscussions(int? batchId = null)
        {
            return DbDiscussion.GetDiscussionThreads(batchId);
        }

        /// <summary>
        /// Posts a new doubt question or reply through the standardized BL lifecycle.
        /// </summary>
        /// <remarks>
        /// Called from: CLDiscussionController.PostMessage()
        /// Process Logic:
        /// 1. ValidateBeforePresave(dto)
        /// 2. Presave(dto, session)
        /// 3. ValidateBeforeSave(db, poco)
        /// 4. Save(db, poco)
        /// 5. AfterSave(db, poco)
        /// </remarks>
        /// <param name="dto">Discussion DTO.</param>
        /// <param name="session">Authenticated caller session.</param>
        /// <returns>Created Discussion POCO.</returns>
        public Discussion PostDiscussion(dtoDiscussion dto, dtoUserSession session)
        {
            ValidateBeforePresave(dto);
            Discussion discussion = Presave(dto, session);

            using (var db = DbConnectionHelper.OpenOrmLiteConnection())
            using (var trans = db.OpenTransaction())
            {
                ValidateBeforeSave(db, discussion);
                Save(db, discussion);
                AfterSave(db, discussion);
                trans.Commit();
            }

            return discussion;
        }

        /// <summary>
        /// Stage 1: Validates dtoDiscussion DataAnnotations.
        /// </summary>
        /// <remarks>
        /// Called from: BLDiscussion.PostDiscussion()
        /// Process Logic:
        /// 1. Executes ValidationHelper.ValidateDto(dto).
        /// </remarks>
        /// <param name="dto">Discussion DTO.</param>
        public void ValidateBeforePresave(dtoDiscussion dto)
        {
            ValidationHelper.TraceStage(nameof(BLDiscussion), nameof(ValidateBeforePresave), "Validating dtoDiscussion");
            ValidationHelper.ValidateDto(dto);
        }

        /// <summary>
        /// Stage 2: Converts dtoDiscussion into Discussion POCO stamped with caller MemberId.
        /// </summary>
        /// <remarks>
        /// Called from: BLDiscussion.PostDiscussion()
        /// Process Logic:
        /// 1. Maps BatchId, optional TopicId, optional ParentId, trimmed Message, and MemberId from session.
        /// </remarks>
        /// <param name="dto">Validated dtoDiscussion.</param>
        /// <param name="session">Authenticated caller session.</param>
        /// <returns>Mapped Discussion POCO.</returns>
        public Discussion Presave(dtoDiscussion dto, dtoUserSession session)
        {
            ValidationHelper.TraceStage(nameof(BLDiscussion), nameof(Presave), "Mapping dtoDiscussion -> Discussion POCO");
            return new Discussion
            {
                BatchId = dto.BatchId,
                TopicId = dto.TopicId,
                ParentId = dto.ParentId,
                MemberId = session.MemberId,
                Message = dto.Message.Trim(),
                IsActive = true,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };
        }

        /// <summary>
        /// Stage 3: Validates Batch, optional Topic, and optional Parent thread reference.
        /// </summary>
        /// <remarks>
        /// Called from: BLDiscussion.PostDiscussion()
        /// Process Logic:
        /// 1. Confirms active Batch exists.
        /// 2. If TopicId specified, confirms Topic exists and is active.
        /// 3. If ParentId specified, confirms parent Discussion exists in the same Batch.
        /// </remarks>
        /// <param name="db">Active DB connection.</param>
        /// <param name="discussion">Discussion POCO.</param>
        public void ValidateBeforeSave(IDbConnection db, Discussion discussion)
        {
            ValidationHelper.TraceStage(nameof(BLDiscussion), nameof(ValidateBeforeSave), "Checking Batch, Topic, and Parent thread integrity");

            if (!db.Exists<Batch>(b => b.BatchId == discussion.BatchId && b.IsActive))
            {
                throw new KeyNotFoundException($"Active Batch ID {discussion.BatchId} not found.");
            }

            if (discussion.TopicId.HasValue && !db.Exists<Topic>(t => t.TopicId == discussion.TopicId.Value && t.IsActive))
            {
                throw new KeyNotFoundException($"Active Topic ID {discussion.TopicId.Value} not found.");
            }

            if (discussion.ParentId.HasValue)
            {
                var parent = db.Single<Discussion>(d => d.DiscussionId == discussion.ParentId.Value && d.IsActive);
                if (parent == null)
                {
                    throw new KeyNotFoundException($"Parent discussion ID {discussion.ParentId.Value} not found.");
                }

                if (parent.BatchId != discussion.BatchId)
                {
                    throw new InvalidOperationException("Reply must belong to the same batch as the parent discussion.");
                }
            }
        }

        /// <summary>
        /// Stage 4: Inserts Discussion POCO into MySQL.
        /// </summary>
        /// <remarks>
        /// Called from: BLDiscussion.PostDiscussion()
        /// Process Logic:
        /// 1. Inserts row and stores generated DiscussionId.
        /// </remarks>
        /// <param name="db">Transactional DB connection.</param>
        /// <param name="discussion">Validated Discussion POCO.</param>
        public void Save(IDbConnection db, Discussion discussion)
        {
            ValidationHelper.TraceStage(nameof(BLDiscussion), nameof(Save), "Inserting post into 'discussions'");
            long id = db.Insert(discussion, selectIdentity: true);
            discussion.DiscussionId = (int)id;
        }

        /// <summary>
        /// Stage 5: Post-save hook confirming thread creation.
        /// </summary>
        /// <remarks>
        /// Called from: BLDiscussion.PostDiscussion()
        /// Process Logic:
        /// 1. Emits completion trace for discussion post.
        /// </remarks>
        /// <param name="db">Transactional DB connection.</param>
        /// <param name="discussion">Saved Discussion POCO.</param>
        public void AfterSave(IDbConnection db, Discussion discussion)
        {
            ValidationHelper.TraceStage(nameof(BLDiscussion), nameof(AfterSave), $"Discussion #{discussion.DiscussionId} posted");
        }

        /// <summary>
        /// Stage 6: Soft-deletes a discussion message.
        /// </summary>
        /// <remarks>
        /// Called from: Moderation / Admin delete flow
        /// Process Logic:
        /// 1. Sets IsActive = false on matching Discussion record.
        /// </remarks>
        /// <param name="discussionId">Discussion ID.</param>
        public void Delete(int discussionId)
        {
            ValidationHelper.TraceStage(nameof(BLDiscussion), nameof(Delete), $"Soft-deleting Discussion #{discussionId}");
            using (var db = DbConnectionHelper.OpenOrmLiteConnection())
            {
                var post = db.SingleById<Discussion>(discussionId);
                if (post == null)
                {
                    throw new KeyNotFoundException($"Discussion ID {discussionId} not found.");
                }

                post.IsActive = false;
                post.UpdatedAt = DateTime.UtcNow;
                db.Update(post);
            }
        }
    }
}
