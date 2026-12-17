// Module Name: CLAuthController.cs
// Purpose: Request/Response Web API controller for authentication, registration, and member directory.
// Description: Thin CL controller handling HTTP routing, claims extraction, and RBAC attributes,
//              delegating PBKDF2 auth and transactional member registration to BLAuth.
// Author: Milan Bhadarka

using System.Net;
using System.Security.Claims;
using System.Web.Http;
using TrainingTrackerApiFramework.BL;
using TrainingTrackerApiFramework.Filters;
using TrainingTrackerApiFramework.Models;
using TrainingTrackerApiFramework.Models.DTO;

namespace TrainingTrackerApiFramework.Controllers
{
    /// <summary>
    /// Handles login, trainee/staff registration, current caller profile, and member listing.
    /// </summary>
    [RoutePrefix("api/auth")]
    public class CLAuthController : ApiController
    {
        private readonly BLAuth _blAuth = new BLAuth();

        /// <summary>
        /// Authenticates credentials against PBKDF2 hashes and issues a signed JWT Bearer token.
        /// </summary>
        /// <remarks>
        /// Called from: Swagger UI, Postman, Frontend Login Form
        /// Process Logic:
        /// 1. Validates dtoLogin payload.
        /// 2. Delegates PBKDF2 check &amp; JWT generation to BLAuth.Authenticate().
        /// 3. Returns dtoLoginResponse wrapped inside Response { IsError = false }.
        /// </remarks>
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
        /// Registers a new Trainee or staff member and auto-seeds batch topic progress rows.
        /// </summary>
        /// <remarks>
        /// Called from: Admin Portal, Registration Form
        /// Process Logic:
        /// 1. Delegates transactional registration lifecycle to BLAuth.RegisterMember().
        /// 2. Returns HTTP 201 Created with masked credentials.
        /// </remarks>
        /// <param name="dto">Member registration payload.</param>
        /// <returns>Standardized Response containing newly registered Member.</returns>
        [HttpPost]
        [Route("register")]
        [AllowAnonymous]
        public IHttpActionResult Register([FromBody] dtoRegisterMember dto)
        {
            var created = _blAuth.RegisterMember(dto);
            return Content(HttpStatusCode.Created, Response.Success(created, $"Member '{created.MemberName}' registered successfully."));
        }

        /// <summary>
        /// Returns active user profile extracted directly from verified JWT ClaimsPrincipal.
        /// </summary>
        /// <remarks>
        /// Called from: Authenticated Frontend Apps
        /// Process Logic:
        /// 1. Reads NameIdentifier, Name, Email, Role, and batchId claims from JWT Principal.
        /// 2. Returns profile inside Response.Success().
        /// </remarks>
        /// <returns>Current caller claims summary.</returns>
        [HttpGet]
        [Route("me")]
        [RoleAuthorize]
        public IHttpActionResult GetCurrentUser()
        {
            var identity = User.Identity as ClaimsIdentity;
            var profile = new
            {
                MemberId = identity?.FindFirst(ClaimTypes.NameIdentifier)?.Value,
                MemberName = identity?.FindFirst(ClaimTypes.Name)?.Value,
                Email = identity?.FindFirst(ClaimTypes.Email)?.Value,
                RoleName = identity?.FindFirst(ClaimTypes.Role)?.Value,
                BatchId = identity?.FindFirst("batchId")?.Value,
                IsAuthenticated = identity?.IsAuthenticated ?? false
            };

            return Ok(Response.Success(profile, "Active user profile resolved from JWT claims."));
        }

        /// <summary>
        /// Lists all active members with masked passwords. Restricted to Admin and Reconciler roles.
        /// </summary>
        /// <remarks>
        /// Called from: Admin / Reconciler Roster Grid
        /// Process Logic:
        /// 1. Enforces Admin or Reconciler RBAC attribute.
        /// 2. Calls BLAuth.GetAllActiveMembers().
        /// </remarks>
        /// <returns>Response containing sanitized member directory.</returns>
        [HttpGet]
        [Route("members")]
        [RoleAuthorize(Roles = "Admin,Reconciler")]
        public IHttpActionResult GetMembers()
        {
            var members = _blAuth.GetAllActiveMembers();
            return Ok(Response.Success(members, $"Loaded {members.Count} active member(s)."));
        }
    }
}
