// Module Name: CLTraineeController.cs
// Purpose: Thin ASP.NET Core controller serving personal Trainee dashboard, syllabus, and rejections.
// Description: Aggregates caller-scoped data from BLAnalytics using JWT NameIdentifier claim so
//              frontend pages load cleanly in single HTTP requests without exposing other users' data.
// Author: Milan Bhadarka

using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TrainingTrackerApiCore.BL;

namespace TrainingTrackerApiCore.Controllers
{
    /// <summary>
    /// Provides personal dashboard KPIs, syllabus progress tree, and rejection feedback for callers.
    /// </summary>
    [ApiController]
    [Route("api/trainee")]
    [Authorize]
    public class CLTraineeController : ControllerBase
    {
        private readonly BLAnalytics _blAnalytics;

        /// <summary>
        /// Initializes CLTraineeController with DI-injected BLAnalytics service.
        /// </summary>
        /// <param name="blAnalytics">Analytics and trainee view business logic.</param>
        public CLTraineeController(BLAnalytics blAnalytics)
        {
            _blAnalytics = blAnalytics;
        }

        /// <summary>
        /// Returns personal KPI metrics (topics, status counts, hours spent vs target, overall %).
        /// </summary>
        /// <remarks>
        /// Called from: Client HTTP GET /api/trainee/dashboard
        /// </remarks>
        /// <returns>HTTP 200 OK with dtoTraineeDashboard.</returns>
        [HttpGet("dashboard")]
        public async Task<IActionResult> GetDashboard()
        {
            int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out int memberId);
            var dashboard = await _blAnalytics.GetMemberReportAsync(memberId);
            return Ok(Models.Response.Success(dashboard, "Personal dashboard loaded."));
        }

        /// <summary>
        /// Returns nested modules -&gt; topics -&gt; current progress state for the caller's assigned batch.
        /// </summary>
        /// <remarks>
        /// Called from: Client HTTP GET /api/trainee/my-syllabus
        /// </remarks>
        /// <returns>HTTP 200 OK with dtoSyllabusModuleView list.</returns>
        [HttpGet("my-syllabus")]
        public async Task<IActionResult> GetMySyllabus()
        {
            int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out int memberId);
            var syllabus = await _blAnalytics.GetTraineeSyllabusAsync(memberId);
            return Ok(Models.Response.Success(syllabus, $"Loaded {syllabus.Count} syllabus module(s)."));
        }

        /// <summary>
        /// Returns topics rejected at Junior or Senior tier with reviewer remarks for rework.
        /// </summary>
        /// <remarks>
        /// Called from: Client HTTP GET /api/trainee/my-rejections
        /// </remarks>
        /// <returns>HTTP 200 OK with rejected dtoProgressView list.</returns>
        [HttpGet("my-rejections")]
        public async Task<IActionResult> GetMyRejections()
        {
            int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out int memberId);
            var rejections = await _blAnalytics.GetMyRejectionsAsync(memberId);
            return Ok(Models.Response.Success(rejections, $"Found {rejections.Count} rejected topic(s)."));
        }
    }
}
