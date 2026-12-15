// Module Name: CLDiscussionController.cs
// Purpose: Request/Response controller for batch/topic doubt discussions and replies.
// Description: Allows authenticated Trainees, Reconcilers, and Admins to view discussion threads,
//              post new doubts, and reply to existing discussion threads.
// Author: Milan Bhadarka

using System;
using TrainingTrackerCSharpDemo.BL;
using TrainingTrackerCSharpDemo.Models;
using TrainingTrackerCSharpDemo.Models.DTO;

namespace TrainingTrackerCSharpDemo.Controllers
{
    /// <summary>
    /// Controller managing doubt Q&amp;A threads across training batches.
    /// </summary>
    public class CLDiscussionController : CLBaseController
    {
        private readonly BLDiscussion _blDiscussion = new BLDiscussion();

        /// <summary>
        /// Retrieves discussion threads optionally filtered by batch ID.
        /// </summary>
        /// <remarks>
        /// Called from: Terminal Discussion Board menu
        /// Process Logic:
        /// 1. Authenticates user session.
        /// 2. Delegates query to BLDiscussion.GetDiscussions().
        /// </remarks>
        /// <param name="session">Authenticated user session.</param>
        /// <param name="batchId">Optional batch ID filter.</param>
        /// <returns>Response containing discussion thread view models.</returns>
        public Response GetThreads(dtoUserSession? session, int? batchId = null)
        {
            return ExecuteAuthorized(session, Array.Empty<string>(), () =>
            {
                var threads = _blDiscussion.GetDiscussions(batchId);
                return Response.Success(threads, $"Loaded {threads.Count} discussion message(s).");
            });
        }

        /// <summary>
        /// Posts a new doubt question or reply onto an existing thread.
        /// </summary>
        /// <remarks>
        /// Called from: Terminal Discussion Board menu
        /// Process Logic:
        /// 1. Authenticates user session.
        /// 2. Runs BLDiscussion.PostDiscussion() lifecycle.
        /// </remarks>
        /// <param name="session">Authenticated caller session.</param>
        /// <param name="dto">Discussion DTO.</param>
        /// <returns>Response containing saved Discussion POCO.</returns>
        public Response PostMessage(dtoUserSession? session, dtoDiscussion dto)
        {
            return ExecuteAuthorized(session, Array.Empty<string>(), () =>
            {
                var saved = _blDiscussion.PostDiscussion(dto, session!);
                string label = saved.ParentId.HasValue ? "Reply posted" : "Doubt posted";
                return Response.Success(saved, $"{label} (Discussion ID: {saved.DiscussionId}).");
            });
        }
    }
}
