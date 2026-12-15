// Module Name: AuthController.cs
// Purpose: Authentication API controller for user registration, login, and identity resolution.
// Description: Implements endpoints for credentials validation, JWT Bearer token generation,
//              and caller identity extraction from security claims.
// Author: Milan Bhadarka

using System;
using System.Linq;
using System.Security.Claims;
using System.Web.Http;
using BasicApiDemoFramework.Data;
using BasicApiDemoFramework.Models;
using BasicApiDemoFramework.Services;
using ServiceStack.OrmLite;

namespace BasicApiDemoFramework.Controllers
{
    /// <summary>
    /// Manages user authentication, account registration, and active identity claims.
    /// </summary>
    [RoutePrefix("api/auth")]
    public class AuthController : ApiController
    {
        /// <summary>
        /// Authenticates user credentials and returns a signed JWT Bearer token.
        /// </summary>
        /// <remarks>
        /// Called from: Postman, Frontend UI Login Form
        /// Process Logic:
        /// 1. Validates incoming model state.
        /// 2. Queries 'members' table for matching email and password.
        /// 3. Retrieves corresponding role from 'roles' table.
        /// 4. Generates signed JWT token via JwtTokenService.
        /// 5. Returns LoginResponseDto wrapped in ApiResponse.
        /// </remarks>
        /// <param name="dto">User login credentials.</param>
        /// <returns>ApiResponse containing LoginResponseDto.</returns>
        [HttpPost]
        [Route("login")]
        [AllowAnonymous]
        public IHttpActionResult Login([FromBody] LoginRequestDto dto)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            using (var db = DatabaseConfig.OpenDbConnection())
            {
                var member = db.Single<Member>(m => m.Email == dto.Email && m.Password == dto.Password);
                if (member == null)
                {
                    return Ok(ApiResponse<LoginResponseDto>.Fail(
                        "Invalid email or password. Please check credentials.",
                        401));
                }

                var role = db.SingleById<Role>(member.RoleId);
                string roleName = role?.RoleName ?? "Trainee";

                var (token, expiresAt) = JwtTokenService.GenerateToken(member, roleName);

                var responseDto = new LoginResponseDto
                {
                    Token = token,
                    ExpiresAt = expiresAt,
                    MemberId = member.MemberId,
                    FullName = member.MemberName,
                    Email = member.Email,
                    Role = roleName
                };

                return Ok(ApiResponse<LoginResponseDto>.Ok(responseDto, "Authentication successful. Welcome!"));
            }
        }

        /// <summary>
        /// Registers a new member account into the system.
        /// </summary>
        /// <remarks>
        /// Called from: Admin Dashboard, Registration Page
        /// Process Logic:
        /// 1. Validates model requirements.
        /// 2. Verifies email uniqueness in database.
        /// 3. Inserts new Member record into 'members' table.
        /// 4. Returns newly created Member record.
        /// </remarks>
        /// <param name="dto">Member registration payload.</param>
        /// <returns>ApiResponse indicating creation outcome.</returns>
        [HttpPost]
        [Route("register")]
        [AllowAnonymous]
        public IHttpActionResult Register([FromBody] RegisterUserDto dto)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            using (var db = DatabaseConfig.OpenDbConnection())
            {
                bool emailExists = db.Exists<Member>(m => m.Email == dto.Email);
                if (emailExists)
                {
                    return Ok(ApiResponse<Member>.Fail(
                        $"A member with email '{dto.Email}' already exists.",
                        409));
                }

                var newMember = new Member
                {
                    MemberName = dto.MemberName,
                    Email = dto.Email,
                    Password = dto.Password,
                    RoleId = dto.RoleId,
                    BatchId = dto.BatchId,
                    PhoneNo = dto.PhoneNo,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                };

                long newId = db.Insert(newMember, selectIdentity: true);
                newMember.MemberId = (int)newId;

                return Ok(ApiResponse<Member>.Ok(newMember, "Member registered successfully.", 201));
            }
        }

        /// <summary>
        /// Retrieves the profile and security claims of currently logged-in user.
        /// </summary>
        /// <remarks>
        /// Called from: Authenticated client apps to verify active session
        /// Process Logic:
        /// 1. Extracts ClaimsPrincipal from active User context.
        /// 2. Reads NameIdentifier, Name, Email, and Role claims.
        /// 3. Returns identity summary payload.
        /// </remarks>
        /// <returns>ApiResponse containing current user profile claims.</returns>
        [HttpGet]
        [Route("me")]
        [Authorize]
        public IHttpActionResult GetCurrentUser()
        {
            var identity = User.Identity as ClaimsIdentity;
            if (identity == null)
            {
                return Ok(ApiResponse<object>.Fail("No active authenticated identity found.", 401));
            }

            var profile = new
            {
                MemberId = identity.FindFirst(ClaimTypes.NameIdentifier)?.Value,
                FullName = identity.FindFirst(ClaimTypes.Name)?.Value,
                Email = identity.FindFirst(ClaimTypes.Email)?.Value,
                Role = identity.FindFirst(ClaimTypes.Role)?.Value,
                BatchId = identity.FindFirst("batchId")?.Value,
                IsAuthenticated = identity.IsAuthenticated
            };

            return Ok(ApiResponse<object>.Ok(profile, "Current user profile resolved successfully."));
        }
    }
}
