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

        public CLAuthController(BLAuth blAuth)
        {
            _blAuth = blAuth;
        }

        /// <summary>
        /// Authenticates user credentials (protected by Sliding Window rate limiter) and returns JWT.
        /// </summary>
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
        [HttpGet("members")]
        [Authorize(Policy = "ReconcilerOrAdmin")]
        public IActionResult GetMembers()
        {
            var members = _blAuth.GetAllActiveMembers();
            return Ok(Models.Response.Success(members, $"Loaded {members.Count} active member(s)."));
        }
    }
}
