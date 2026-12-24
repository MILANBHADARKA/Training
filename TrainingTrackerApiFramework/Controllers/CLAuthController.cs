// Module Name: CLAuthController.cs
// Purpose: Request/Response Web API controller for authentication and owner self-service profile.
// Description: Handles login, current profile read, basic profile update (name/phone only),
//              and password changes. Member CRUD moved to Admin-only CLMemberController.
// Author: Milan Bhadarka

using System.Security.Claims;
using System.Web.Http;
using TrainingTrackerApiFramework.BL;
using TrainingTrackerApiFramework.Filters;
using TrainingTrackerApiFramework.Models;
using TrainingTrackerApiFramework.Models.DTO;

namespace TrainingTrackerApiFramework.Controllers
{
    /// <summary>
    /// Handles login and authenticated owner self-service profile operations.
    /// </summary>
    [RoutePrefix("api/auth")]
    public class CLAuthController : ApiController
    {
        private readonly BLAuth _blAuth = new BLAuth();

        /// <summary>
        /// Authenticates credentials against PBKDF2 hashes and issues a signed JWT Bearer token.
        /// </summary>
        /// <param name="dto">Login email and password.</param>
        /// <returns>Standardized Response containing JWT token and user summary.</returns>
        [HttpPost]
        [Route("login")]
        [AllowAnonymous]
        public IHttpActionResult Login([FromBody] dtoLogin dto)
        {
            dtoLoginResponse result = _blAuth.Authenticate(dto);
            return Ok(Response.Success(result, $"Welcome back, {result.MemberName}!"));
        }

        /// <summary>
        /// Returns active user profile including role and batch name.
        /// </summary>
        /// <returns>Response containing dtoMemberProfile.</returns>
        [HttpGet]
        [Route("me")]
        [RoleAuthorize]
        public IHttpActionResult GetCurrentUser()
        {
            var identity = User.Identity as ClaimsIdentity;
            int.TryParse(identity?.FindFirst(ClaimTypes.NameIdentifier)?.Value, out int memberId);
            var profile = _blAuth.GetProfile(memberId);
            return Ok(Response.Success(profile, "Active user profile loaded."));
        }

        /// <summary>
        /// Allows authenticated owner to update only basic fields (memberName, phoneNo).
        /// </summary>
        /// <param name="dto">Basic profile update DTO.</param>
        [HttpPut]
        [Route("me")]
        [RoleAuthorize]
        public IHttpActionResult UpdateMyProfile([FromBody] dtoUpdateMyProfile dto)
        {
            var identity = User.Identity as ClaimsIdentity;
            int.TryParse(identity?.FindFirst(ClaimTypes.NameIdentifier)?.Value, out int memberId);
            var updated = _blAuth.UpdateMyProfile(memberId, dto);
            return Ok(Response.Success(updated, "Your profile has been updated."));
        }

        /// <summary>
        /// Allows authenticated owner to change their password after verifying current password.
        /// </summary>
        /// <param name="dto">Current and new password DTO.</param>
        [HttpPut]
        [Route("me/password")]
        [RoleAuthorize]
        public IHttpActionResult ChangePassword([FromBody] dtoChangePassword dto)
        {
            var identity = User.Identity as ClaimsIdentity;
            int.TryParse(identity?.FindFirst(ClaimTypes.NameIdentifier)?.Value, out int memberId);
            _blAuth.ChangePassword(memberId, dto);
            return Ok(Response.Success(new { Updated = true }, "Password updated successfully."));
        }
    }
}
