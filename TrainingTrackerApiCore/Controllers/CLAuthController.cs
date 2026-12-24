// Module Name: CLAuthController.cs
// Purpose: Thin ASP.NET Core controller for authentication and owner self-service profile endpoints.
// Description: Handles login (Sliding Window rate limited), current profile read, basic profile
//              update (name/phone only), and password changes. Member creation moved to Admin-only
//              CLMemberController to prevent anonymous privilege escalation.
// Author: Milan Bhadarka

using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using TrainingTrackerApiCore.BL;
using TrainingTrackerApiCore.Models.DTO;

namespace TrainingTrackerApiCore.Controllers
{
    /// <summary>
    /// Handles login and authenticated owner self-service profile operations.
    /// </summary>
    [ApiController]
    [Route("api/auth")]
    public class CLAuthController : ControllerBase
    {
        private readonly BLAuth _blAuth;

        /// <summary>
        /// Initializes CLAuthController with DI-injected BLAuth service.
        /// </summary>
        /// <param name="blAuth">Authentication and profile business logic.</param>
        public CLAuthController(BLAuth blAuth)
        {
            _blAuth = blAuth;
        }

        /// <summary>
        /// Authenticates user credentials (Sliding Window rate limited) and returns JWT + refresh token.
        /// </summary>
        /// <remarks>
        /// Called from: Client HTTP POST /api/auth/login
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
        /// Rotates an active refresh token into a new JWT access token and new refresh token.
        /// </summary>
        /// <remarks>
        /// Called from: Client HTTP POST /api/auth/refresh
        /// Process Logic:
        /// 1. Accepts raw refreshToken even after access token has expired.
        /// 2. Delegates SHA-256 lookup, reuse detection, and atomic rotation to BLAuth.
        /// </remarks>
        /// <param name="dto">Refresh token request payload.</param>
        /// <returns>HTTP 200 OK with rotated access and refresh tokens.</returns>
        [HttpPost("refresh")]
        [AllowAnonymous]
        [EnableRateLimiting("GeneralApiLimiter")]
        public IActionResult Refresh([FromBody] dtoRefreshTokenRequest dto)
        {
            dtoLoginResponse result = _blAuth.RefreshAccessToken(dto);
            return Ok(Models.Response.Success(result, "Access token refreshed successfully."));
        }

        /// <summary>
        /// Logs out the current session by revoking the supplied refresh token.
        /// </summary>
        /// <remarks>
        /// Called from: Client HTTP POST /api/auth/logout
        /// </remarks>
        /// <param name="dto">Refresh token to revoke.</param>
        /// <returns>HTTP 200 OK confirming logout.</returns>
        [HttpPost("logout")]
        [AllowAnonymous]
        public IActionResult Logout([FromBody] dtoRefreshTokenRequest dto)
        {
            _blAuth.Logout(dto);
            return Ok(Models.Response.Success(new { LoggedOut = true }, "Session logged out successfully."));
        }

        /// <summary>
        /// Revokes all active refresh tokens for the authenticated member (sign out all devices).
        /// </summary>
        /// <remarks>
        /// Called from: Client HTTP POST /api/auth/logout-all
        /// </remarks>
        /// <returns>HTTP 200 OK with count of revoked sessions.</returns>
        [HttpPost("logout-all")]
        [Authorize]
        public IActionResult LogoutAll()
        {
            int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out int memberId);
            int revokedCount = _blAuth.LogoutAll(memberId);
            return Ok(Models.Response.Success(new { RevokedSessions = revokedCount },
                $"Signed out from {revokedCount} active session(s)."));
        }

        /// <summary>
        /// Retrieves the authenticated owner's full non-sensitive profile (including role and batch name).
        /// </summary>
        /// <remarks>
        /// Called from: Client HTTP GET /api/auth/me
        /// </remarks>
        /// <returns>HTTP 200 OK with dtoMemberProfile.</returns>
        [HttpGet("me")]
        [Authorize]
        public IActionResult GetCurrentUser()
        {
            int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out int memberId);
            var profile = _blAuth.GetProfile(memberId);
            return Ok(Models.Response.Success(profile, "Active user profile loaded."));
        }

        /// <summary>
        /// Allows the authenticated owner to update only basic fields (memberName, phoneNo).
        /// </summary>
        /// <remarks>
        /// Called from: Client HTTP PUT /api/auth/me
        /// </remarks>
        /// <param name="dto">Basic profile update DTO.</param>
        /// <returns>HTTP 200 OK with updated dtoMemberProfile.</returns>
        [HttpPut("me")]
        [Authorize]
        public IActionResult UpdateMyProfile([FromBody] dtoUpdateMyProfile dto)
        {
            int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out int memberId);
            var updated = _blAuth.UpdateMyProfile(memberId, dto);
            return Ok(Models.Response.Success(updated, "Your profile has been updated."));
        }

        /// <summary>
        /// Allows the authenticated owner to change their password after verifying current password.
        /// </summary>
        /// <remarks>
        /// Called from: Client HTTP PUT /api/auth/me/password
        /// </remarks>
        /// <param name="dto">Current and new password DTO.</param>
        /// <returns>HTTP 200 OK confirming password change.</returns>
        [HttpPut("me/password")]
        [Authorize]
        public IActionResult ChangePassword([FromBody] dtoChangePassword dto)
        {
            int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out int memberId);
            _blAuth.ChangePassword(memberId, dto);
            return Ok(Models.Response.Success(new { Updated = true }, "Password updated successfully."));
        }
    }
}
