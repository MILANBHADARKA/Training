// Module Name: CLAuthController.cs
// Purpose: Thin ASP.NET Core controller for authentication, registration, and member directory.
// Description: Receives BLAuth via constructor DI, applies Sliding Window rate limiting to Login,
//              and uses native [AllowAnonymous], [Authorize], and Policy-based RBAC.
// Author: Milan Bhadarka

using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using TrainingTrackerApiCore.BL;
using TrainingTrackerApiCore.Models;
using TrainingTrackerApiCore.Models.DTO;

namespace TrainingTrackerApiCore.Controllers
{
    /// <summary>
    /// Handles login, registration, current JWT profile, and member listing.
    /// </summary>
    [ApiController]
    [Route("api/auth")]
    public class CLAuthController : ControllerBase
    {
        private readonly BLAuth _blAuth;

        /// <summary>
        /// Initializes CLAuthController with DI-injected BLAuth service.
        /// </summary>
        /// <param name="blAuth">Authentication and member registration business logic.</param>
        public CLAuthController(BLAuth blAuth)
        {
            _blAuth = blAuth;
        }

        /// <summary>
        /// Authenticates user credentials (protected by Sliding Window rate limiter) and returns JWT.
        /// </summary>
        /// <remarks>
        /// Called from: Client HTTP POST /api/auth/login
        /// Process Logic:
        /// 1. Delegates credential verification and JWT signing to BLAuth.Authenticate().
        /// 2. Returns standardized Response envelope with token and profile metadata.
        /// </remarks>
        /// <param name="dto">User email and password payload.</param>
        /// <returns>HTTP 200 OK with dtoLoginResponse inside Response envelope.</returns>
        [HttpPost("login")]
        [AllowAnonymous]
        [EnableRateLimiting("LoginSlidingLimiter")]
        public IActionResult Login([FromBody] dtoLogin dto)
        {
            dtoLoginResponse result = _blAuth.Authenticate(dto);
            return Ok(Models.Response.Success(result, $"Welcome back, {result.MemberName}!"));
        }

        /// <summary>
        /// Registers a new member account and seeds trainee progress rows atomically.
        /// </summary>
        /// <remarks>
        /// Called from: Client HTTP POST /api/auth/register
        /// Process Logic:
        /// 1. Calls BLAuth.RegisterMember() inside a DB transaction.
        /// 2. Returns HTTP 201 Created with masked password in Response envelope.
        /// </remarks>
        /// <param name="dto">New member registration payload.</param>
        /// <returns>HTTP 201 Created with newly registered Member entity.</returns>
        [HttpPost("register")]
        [AllowAnonymous]
        public IActionResult Register([FromBody] dtoRegisterMember dto)
        {
            var created = _blAuth.RegisterMember(dto);
            return StatusCode(StatusCodes.Status201Created, Models.Response.Success(created, $"Member '{created.MemberName}' registered."));
        }

        /// <summary>
        /// Resolves active user identity claims from verified JWT token.
        /// </summary>
        /// <remarks>
        /// Called from: Client HTTP GET /api/auth/me
        /// Process Logic:
        /// 1. Reads NameIdentifier, Name, Email, Role, and batchId claims from HttpContext.User.
        /// </remarks>
        /// <returns>HTTP 200 OK with active user profile claims.</returns>
        [HttpGet("me")]
        [Authorize]
        public IActionResult GetCurrentUser()
        {
            var profile = new
            {
                MemberId = User.FindFirstValue(ClaimTypes.NameIdentifier),
                MemberName = User.FindFirstValue(ClaimTypes.Name),
                Email = User.FindFirstValue(ClaimTypes.Email),
                RoleName = User.FindFirstValue(ClaimTypes.Role),
                BatchId = User.FindFirstValue("batchId"),
                IsAuthenticated = User.Identity?.IsAuthenticated ?? false
            };

            return Ok(Models.Response.Success(profile, "Active user profile resolved from JWT claims."));
        }

        /// <summary>
        /// Lists all active members with masked credentials (Reconciler or Admin policy).
        /// </summary>
        /// <remarks>
        /// Called from: Client HTTP GET /api/auth/members
        /// Process Logic:
        /// 1. Protected by 'ReconcilerOrAdmin' policy.
        /// 2. Returns active members from BLAuth.GetAllActiveMembers() with masked passwords.
        /// </remarks>
        /// <returns>HTTP 200 OK with active Member list.</returns>
        [HttpGet("members")]
        [Authorize(Policy = "ReconcilerOrAdmin")]
        public IActionResult GetMembers()
        {
            var members = _blAuth.GetAllActiveMembers();
            return Ok(Models.Response.Success(members, $"Loaded {members.Count} active member(s)."));
        }
    }
}
