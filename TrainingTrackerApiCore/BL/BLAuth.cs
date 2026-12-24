// Module Name: BLAuth.cs
// Purpose: DI-ready business logic for authentication, self-service profile, and Admin member CRUD.
// Description: Verifies PBKDF2 hashes, generates JWT tokens via JwtHelper, supports owner profile
//              updates and password changes, resolves roles dynamically by RoleName, and enforces
//              transactional Trainee progress seeding.
// Author: Milan Bhadarka

using System.Data;
using System.Security.Authentication;
using ServiceStack.OrmLite;
using TrainingTrackerApiCore.DB;
using TrainingTrackerApiCore.Helpers;
using TrainingTrackerApiCore.Models.DTO;
using TrainingTrackerApiCore.Models.POCO;

namespace TrainingTrackerApiCore.BL
{
    /// <summary>
    /// Handles authentication, owner profile updates, password changes, and Admin member CRUD (Scoped DI).
    /// </summary>
    public class BLAuth
    {
        private readonly DbConnectionHelper _connHelper;
        private readonly PasswordHelper _passwordHelper;
        private readonly JwtHelper _jwtHelper;
        private readonly ValidationHelper _validator;
        private readonly ApiMetrics _metrics;
        private readonly ILogger<BLAuth> _logger;

        /// <summary>
        /// Initializes BLAuth with DI-managed database, crypto, JWT, validation, metrics, and logger services.
        /// </summary>
        /// <param name="connHelper">Connection factory for OrmLite access.</param>
        /// <param name="passwordHelper">Salted PBKDF2 hashing and verification helper.</param>
        /// <param name="jwtHelper">JWT Bearer token generator.</param>
        /// <param name="validator">DataAnnotations DTO validator.</param>
        /// <param name="metrics">Application metrics recorder.</param>
        /// <param name="logger">Structured logger for auth events.</param>
        public BLAuth(
            DbConnectionHelper connHelper,
            PasswordHelper passwordHelper,
            JwtHelper jwtHelper,
            ValidationHelper validator,
            ApiMetrics metrics,
            ILogger<BLAuth> logger)
        {
            _connHelper = connHelper;
            _passwordHelper = passwordHelper;
            _jwtHelper = jwtHelper;
            _validator = validator;
            _metrics = metrics;
            _logger = logger;
        }

        /// <summary>
        /// Authenticates login credentials and returns a short-lived JWT + rotating refresh token pair.
        /// </summary>
        /// <remarks>
        /// Called from: CLAuthController.Login()
        /// Process Logic:
        /// 1. Validates dtoLogin via ValidateBeforePresave().
        /// 2. Looks up active member by normalized email and verifies PBKDF2 hash.
        /// 3. Resolves active role name, issues JWT + persisted hashed refresh token, records metric.
        /// </remarks>
        /// <param name="dto">User email and password login payload.</param>
        /// <returns>dtoLoginResponse containing access token, refresh token, and member metadata.</returns>
        public dtoLoginResponse Authenticate(dtoLogin dto)
        {
            ValidateBeforePresave(dto);

            using var db = _connHelper.OpenOrmLiteConnection();
            string normalizedEmail = dto.Email.Trim().ToLowerInvariant();
            var member = db.Single<Member>(m => m.Email == normalizedEmail && m.IsActive);

            if (member == null || !_passwordHelper.VerifyPassword(dto.Password, member.Password))
            {
                _logger.LogWarning("Failed login attempt for email {Email}", normalizedEmail);
                throw new AuthenticationException("Invalid email or password.");
            }

            var role = db.SingleById<Role>(member.RoleId);
            string roleName = role?.RoleName ?? "Trainee";
            dtoLoginResponse response = IssueTokenPair(db, member, roleName);

            _metrics.RecordLoginSuccess(roleName);
            _logger.LogInformation("Member {MemberId} logged in with role {RoleName}", member.MemberId, roleName);
            return response;
        }

        /// <summary>
        /// Rotates an active refresh token into a new JWT access token and new refresh token.
        /// Detects reuse of revoked tokens and invalidates all sessions for that member.
        /// </summary>
        /// <remarks>
        /// Called from: CLAuthController.Refresh()
        /// Process Logic:
        /// 1. Hashes incoming refresh token with SHA-256 and looks it up inside a DB transaction.
        /// 2. Rejects unknown tokens with 401 AuthenticationException.
        /// 3. If token was already revoked (possible token theft/replay), revokes ALL active tokens
        ///    for that member, commits revocation, then throws 401 AuthenticationException.
        /// 4. Rejects expired tokens or inactive member accounts with 401.
        /// 5. Generates a new access + refresh token pair, marks old token revoked with
        ///    ReplacedByTokenHash, inserts new hashed token, and commits atomically.
        /// </remarks>
        /// <param name="dto">Payload carrying the raw refresh token.</param>
        /// <returns>New dtoLoginResponse containing rotated access and refresh tokens.</returns>
        public dtoLoginResponse RefreshAccessToken(dtoRefreshTokenRequest dto)
        {
            _validator.ValidateOrThrow(dto);
            string incomingHash = _jwtHelper.HashRefreshToken(dto.RefreshToken.Trim());

            using var db = _connHelper.OpenOrmLiteConnection();
            using var trans = db.OpenTransaction();

            var stored = db.Single<RefreshToken>(rt => rt.TokenHash == incomingHash);
            if (stored == null)
            {
                throw new AuthenticationException("Invalid refresh token.");
            }

            if (stored.RevokedAt.HasValue)
            {
                // Reuse detected! Commit full session revocation BEFORE throwing 401.
                RevokeAllActiveTokens(db, stored.MemberId);
                trans.Commit();
                _logger.LogWarning("Refresh token reuse detected for Member {MemberId}. All sessions revoked.", stored.MemberId);
                throw new AuthenticationException("Refresh token has already been revoked. All sessions have been signed out for security.");
            }

            if (stored.ExpiresAt <= DateTime.UtcNow)
            {
                stored.RevokedAt = DateTime.UtcNow;
                db.Update(stored);
                trans.Commit();
                throw new AuthenticationException("Refresh token has expired. Please log in again.");
            }

            var member = db.Single<Member>(m => m.MemberId == stored.MemberId && m.IsActive);
            if (member == null)
            {
                stored.RevokedAt = DateTime.UtcNow;
                db.Update(stored);
                trans.Commit();
                throw new AuthenticationException("Member account is inactive or no longer exists.");
            }

            var role = db.SingleById<Role>(member.RoleId);
            string roleName = role?.RoleName ?? "Trainee";

            var (newAccessToken, newAccessExpiry) = _jwtHelper.GenerateToken(member, roleName);
            var (newRawRefresh, newRefreshExpiry) = _jwtHelper.GenerateRefreshToken();
            string newHash = _jwtHelper.HashRefreshToken(newRawRefresh);

            stored.RevokedAt = DateTime.UtcNow;
            stored.ReplacedByTokenHash = newHash;
            db.Update(stored);

            db.Insert(new RefreshToken
            {
                MemberId = member.MemberId,
                TokenHash = newHash,
                ExpiresAt = newRefreshExpiry,
                CreatedAt = DateTime.UtcNow
            });

            trans.Commit();
            _logger.LogInformation("Rotated refresh token for Member {MemberId}", member.MemberId);

            return new dtoLoginResponse
            {
                Token = newAccessToken,
                ExpiresAt = newAccessExpiry,
                RefreshToken = newRawRefresh,
                RefreshTokenExpiresAt = newRefreshExpiry,
                MemberId = member.MemberId,
                MemberName = member.MemberName,
                Email = member.Email,
                RoleName = roleName,
                BatchId = member.BatchId
            };
        }

        /// <summary>
        /// Revokes a single refresh token during logout (safe even if already expired or revoked).
        /// </summary>
        /// <remarks>
        /// Called from: CLAuthController.Logout()
        /// </remarks>
        /// <param name="dto">Payload carrying raw refresh token to revoke.</param>
        public void Logout(dtoRefreshTokenRequest dto)
        {
            _validator.ValidateOrThrow(dto);
            string tokenHash = _jwtHelper.HashRefreshToken(dto.RefreshToken.Trim());

            using var db = _connHelper.OpenOrmLiteConnection();
            var stored = db.Single<RefreshToken>(rt => rt.TokenHash == tokenHash);
            if (stored != null && !stored.RevokedAt.HasValue)
            {
                stored.RevokedAt = DateTime.UtcNow;
                db.Update(stored);
                _logger.LogInformation("Member {MemberId} logged out (refresh token revoked).", stored.MemberId);
            }
        }

        /// <summary>
        /// Revokes all active refresh tokens for a member (sign out from all devices).
        /// </summary>
        /// <remarks>
        /// Called from: CLAuthController.LogoutAll()
        /// </remarks>
        /// <param name="memberId">Authenticated member ID.</param>
        /// <returns>Number of active sessions revoked.</returns>
        public int LogoutAll(int memberId)
        {
            using var db = _connHelper.OpenOrmLiteConnection();
            int count = RevokeAllActiveTokens(db, memberId);
            _logger.LogInformation("Revoked {Count} active refresh token(s) for Member {MemberId}.", count, memberId);
            return count;
        }

        /// <summary>
        /// Resolves full non-sensitive profile details for a member.
        /// </summary>
        /// <remarks>
        /// Called from: CLAuthController.GetCurrentUser(), CLMemberController.GetById()
        /// </remarks>
        /// <param name="memberId">Target member ID.</param>
        /// <param name="includeInactive">True when Admin views deactivated members.</param>
        /// <returns>dtoMemberProfile without password hash.</returns>
        public dtoMemberProfile GetProfile(int memberId, bool includeInactive = false)
        {
            using var db = _connHelper.OpenOrmLiteConnection();
            var member = includeInactive
                ? db.SingleById<Member>(memberId)
                : db.Single<Member>(m => m.MemberId == memberId && m.IsActive);

            if (member == null)
                throw new KeyNotFoundException($"Member ID {memberId} was not found.");

            var role = db.SingleById<Role>(member.RoleId);
            var batch = member.BatchId.HasValue ? db.SingleById<Batch>(member.BatchId.Value) : null;

            return MapProfile(member, role?.RoleName ?? "Unknown", batch?.BatchName);
        }

        /// <summary>
        /// Allows an authenticated owner to update only basic personal fields (name, phone).
        /// </summary>
        /// <remarks>
        /// Called from: CLAuthController.UpdateMyProfile()
        /// Process Logic:
        /// 1. Explicitly ignores RoleId, BatchId, Email, and IsActive to prevent privilege escalation.
        /// </remarks>
        /// <param name="memberId">Authenticated caller member ID.</param>
        /// <param name="dto">Basic profile update DTO.</param>
        /// <returns>Updated dtoMemberProfile.</returns>
        public dtoMemberProfile UpdateMyProfile(int memberId, dtoUpdateMyProfile dto)
        {
            _validator.ValidateOrThrow(dto);

            using (var db = _connHelper.OpenOrmLiteConnection())
            {
                var member = db.Single<Member>(m => m.MemberId == memberId && m.IsActive)
                    ?? throw new KeyNotFoundException($"Active Member ID {memberId} was not found.");

                member.MemberName = dto.MemberName.Trim();
                member.PhoneNo = string.IsNullOrWhiteSpace(dto.PhoneNo) ? null : dto.PhoneNo.Trim();
                member.UpdatedAt = DateTime.UtcNow;
                db.Update(member);
            }

            return GetProfile(memberId);
        }

        /// <summary>
        /// Allows an authenticated owner to change their password after verifying current password.
        /// </summary>
        /// <remarks>
        /// Called from: CLAuthController.ChangePassword()
        /// </remarks>
        /// <param name="memberId">Authenticated caller member ID.</param>
        /// <param name="dto">Current and new password DTO.</param>
        public void ChangePassword(int memberId, dtoChangePassword dto)
        {
            _validator.ValidateOrThrow(dto);

            using var db = _connHelper.OpenOrmLiteConnection();
            var member = db.Single<Member>(m => m.MemberId == memberId && m.IsActive)
                ?? throw new KeyNotFoundException($"Active Member ID {memberId} was not found.");

            if (!_passwordHelper.VerifyPassword(dto.CurrentPassword, member.Password))
                throw new AuthenticationException("Current password is incorrect.");

            member.Password = _passwordHelper.HashPassword(dto.NewPassword);
            member.UpdatedAt = DateTime.UtcNow;
            db.Update(member);
            RevokeAllActiveTokens(db, memberId);
            _logger.LogInformation("Member {MemberId} changed their password and revoked active sessions.", memberId);
        }

        /// <summary>
        /// Lists members for Admin management with optional role, batch, and inactive filters.
        /// </summary>
        /// <remarks>
        /// Called from: CLMemberController.GetAll()
        /// </remarks>
        /// <param name="includeInactive">Include soft-deleted accounts.</param>
        /// <param name="roleId">Optional role filter.</param>
        /// <param name="batchId">Optional batch filter.</param>
        /// <returns>List of dtoMemberProfile records with no passwords exposed.</returns>
        public List<dtoMemberProfile> GetMembers(bool includeInactive = false, int? roleId = null, int? batchId = null)
        {
            using var db = _connHelper.OpenOrmLiteConnection();
            var members = includeInactive ? db.Select<Member>() : db.Select<Member>(m => m.IsActive);
            if (roleId.HasValue) members = members.Where(m => m.RoleId == roleId.Value).ToList();
            if (batchId.HasValue) members = members.Where(m => m.BatchId == batchId.Value).ToList();

            var roles = db.Select<Role>().ToDictionary(r => r.RoleId, r => r.RoleName);
            var batches = db.Select<Batch>().ToDictionary(b => b.BatchId, b => b.BatchName);

            return members
                .OrderBy(m => m.MemberId)
                .Select(m => MapProfile(
                    m,
                    roles.TryGetValue(m.RoleId, out var rName) ? rName : "Unknown",
                    m.BatchId.HasValue && batches.TryGetValue(m.BatchId.Value, out var bName) ? bName : null))
                .ToList();
        }

        /// <summary>
        /// Admin-only member creation through the transactional 6-stage BL lifecycle.
        /// </summary>
        /// <remarks>
        /// Called from: CLMemberController.Create()
        /// Process Logic:
        /// 1. ValidateBeforePresave(dto) -> Presave(dto)
        /// 2. ValidateBeforeSave(db, member) -> checks duplicate email, active role, Trainee batch rule
        /// 3. Save(db, member) -> AfterSave(db, member) seeds Progress rows for Trainees
        /// </remarks>
        /// <param name="dto">New member creation DTO.</param>
        /// <returns>Created dtoMemberProfile without password hash.</returns>
        public dtoMemberProfile CreateMember(dtoCreateMember dto)
        {
            ValidateBeforePresave(dto);
            Member member = Presave(dto);

            using (var db = _connHelper.OpenOrmLiteConnection())
            using (var trans = db.OpenTransaction())
            {
                ValidateBeforeSave(db, member);
                Save(db, member);
                AfterSave(db, member);
                trans.Commit();
            }

            return GetProfile(member.MemberId, includeInactive: true);
        }

        /// <summary>
        /// Admin-only full member update (name, email, role, batch, phone, active status).
        /// </summary>
        /// <remarks>
        /// Called from: CLMemberController.Update()
        /// Process Logic:
        /// 1. Prevents Admin from deactivating themselves via IsActive = false.
        /// 2. If a Trainee is assigned/moved to a batch, seeds any missing Progress rows atomically.
        /// </remarks>
        /// <param name="memberId">Target member ID.</param>
        /// <param name="dto">Admin member update payload.</param>
        /// <param name="callerAdminId">Authenticated Admin ID.</param>
        /// <returns>Updated dtoMemberProfile.</returns>
        public dtoMemberProfile UpdateMember(int memberId, dtoUpdateMember dto, int callerAdminId)
        {
            _validator.ValidateOrThrow(dto);

            if (memberId == callerAdminId && !dto.IsActive)
                throw new InvalidOperationException("You cannot deactivate your own Admin account.");

            using (var db = _connHelper.OpenOrmLiteConnection())
            using (var trans = db.OpenTransaction())
            {
                var existing = db.SingleById<Member>(memberId)
                    ?? throw new KeyNotFoundException($"Member ID {memberId} was not found.");

                existing.MemberName = dto.MemberName.Trim();
                existing.Email = dto.Email.Trim().ToLowerInvariant();
                existing.RoleId = dto.RoleId;
                existing.BatchId = dto.BatchId;
                existing.PhoneNo = string.IsNullOrWhiteSpace(dto.PhoneNo) ? null : dto.PhoneNo.Trim();
                existing.IsActive = dto.IsActive;
                existing.UpdatedAt = DateTime.UtcNow;

                ValidateBeforeSave(db, existing);
                db.Update(existing);
                if (!existing.IsActive)
                {
                    RevokeAllActiveTokens(db, existing.MemberId);
                }
                AfterSave(db, existing);
                trans.Commit();
            }

            return GetProfile(memberId, includeInactive: true);
        }

        /// <summary>
        /// Stage 1 (Login): Validates login DTO DataAnnotations.
        /// </summary>
        /// <param name="dto">Login DTO.</param>
        public void ValidateBeforePresave(dtoLogin dto) => _validator.ValidateOrThrow(dto);

        /// <summary>
        /// Stage 1 (Create Member): Validates dtoCreateMember DataAnnotations.
        /// </summary>
        /// <param name="dto">Create member DTO.</param>
        public void ValidateBeforePresave(dtoCreateMember dto) => _validator.ValidateOrThrow(dto);

        /// <summary>
        /// Stage 2 (Create Member): Maps dtoCreateMember into a Member POCO with hashed password.
        /// </summary>
        /// <param name="dto">Validated create DTO.</param>
        /// <returns>New Member POCO.</returns>
        public Member Presave(dtoCreateMember dto)
        {
            return new Member
            {
                MemberName = dto.MemberName.Trim(),
                Email = dto.Email.Trim().ToLowerInvariant(),
                Password = _passwordHelper.HashPassword(dto.Password),
                RoleId = dto.RoleId,
                BatchId = dto.BatchId,
                PhoneNo = string.IsNullOrWhiteSpace(dto.PhoneNo) ? null : dto.PhoneNo.Trim(),
                IsActive = true,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };
        }

        /// <summary>
        /// Stage 3 (Member): Validates email uniqueness, active role existence, and Trainee BatchId rule.
        /// </summary>
        /// <param name="db">Active OrmLite connection.</param>
        /// <param name="member">Prepared Member POCO.</param>
        public void ValidateBeforeSave(IDbConnection db, Member member)
        {
            if (db.Exists<Member>(m => m.Email == member.Email && m.MemberId != member.MemberId))
                throw new InvalidOperationException($"Email '{member.Email}' is already registered.");

            var role = db.Single<Role>(r => r.RoleId == member.RoleId && r.IsActive)
                ?? throw new KeyNotFoundException($"Active RoleId {member.RoleId} does not exist.");

            if (string.Equals(role.RoleName, "Trainee", StringComparison.OrdinalIgnoreCase) && !member.BatchId.HasValue)
                throw new ArgumentException("A Trainee account must specify a BatchId.");

            if (member.BatchId.HasValue && !db.Exists<Batch>(b => b.BatchId == member.BatchId.Value && b.IsActive))
                throw new KeyNotFoundException($"Active Batch ID {member.BatchId.Value} was not found.");
        }

        /// <summary>
        /// Stage 4 (Create Member): Inserts Member record and captures generated MemberId.
        /// </summary>
        /// <param name="db">Active OrmLite connection.</param>
        /// <param name="member">Member POCO to insert.</param>
        public void Save(IDbConnection db, Member member)
        {
            member.MemberId = (int)db.Insert(member, selectIdentity: true);
        }

        /// <summary>
        /// Stage 5 (Member): Seeds missing 'Not Started' Progress rows when member role is Trainee.
        /// </summary>
        /// <remarks>
        /// Called from: BLAuth.CreateMember(), BLAuth.UpdateMember()
        /// Process Logic:
        /// 1. Looks up role name dynamically (no hardcoded RoleId!).
        /// 2. Inserts missing Progress rows for every active topic mapped to the Trainee's batch.
        /// </remarks>
        /// <param name="db">Active OrmLite connection.</param>
        /// <param name="member">Saved Member POCO.</param>
        public void AfterSave(IDbConnection db, Member member)
        {
            var role = db.SingleById<Role>(member.RoleId);
            if (role == null || !string.Equals(role.RoleName, "Trainee", StringComparison.OrdinalIgnoreCase) || !member.BatchId.HasValue)
            {
                return;
            }

            var moduleIds = db.Select<BatchModule>(bm => bm.BatchId == member.BatchId.Value)
                              .Select(bm => bm.ModuleId)
                              .ToList();
            if (moduleIds.Count == 0) return;

            var topics = db.Select<Topic>(t => t.IsActive && Sql.In(t.ModuleId, moduleIds));
            int seeded = 0;
            foreach (var topic in topics)
            {
                if (!db.Exists<Progress>(p => p.MemberId == member.MemberId && p.TopicId == topic.TopicId))
                {
                    db.Insert(new Progress
                    {
                        MemberId = member.MemberId,
                        TopicId = topic.TopicId,
                        HoursSpent = 0.00m,
                        Status = "Not Started",
                        JrReconcile = "Pending",
                        SrReconcile = "Pending",
                        IsActive = true
                    });
                    seeded++;
                }
            }

            if (seeded > 0)
            {
                _logger.LogInformation("Seeded {TopicCount} Progress rows for Trainee {MemberId}", seeded, member.MemberId);
            }
        }

        /// <summary>
        /// Stage 6 (Soft Delete): Deactivates an active member (blocking Admin self-delete).
        /// </summary>
        /// <remarks>
        /// Called from: CLMemberController.Delete()
        /// </remarks>
        /// <param name="memberId">Target member ID.</param>
        /// <param name="callerAdminId">Authenticated Admin ID.</param>
        public void Delete(int memberId, int callerAdminId)
        {
            if (memberId == callerAdminId)
                throw new InvalidOperationException("You cannot delete your own Admin account.");

            using var db = _connHelper.OpenOrmLiteConnection();
            var member = db.SingleById<Member>(memberId);
            if (member == null || !member.IsActive)
                throw new KeyNotFoundException($"Active Member ID {memberId} was not found.");

            member.IsActive = false;
            member.UpdatedAt = DateTime.UtcNow;
            db.Update(member);
            RevokeAllActiveTokens(db, memberId);
        }

        /// <summary>
        /// Issues a new JWT access token and opaque refresh token, persisting only its SHA-256 hash.
        /// </summary>
        /// <param name="db">Open OrmLite connection.</param>
        /// <param name="member">Authenticated Member POCO.</param>
        /// <param name="roleName">Resolved role name.</param>
        /// <returns>dtoLoginResponse carrying both tokens and expiry timestamps.</returns>
        private dtoLoginResponse IssueTokenPair(IDbConnection db, Member member, string roleName)
        {
            var (accessToken, accessExpiry) = _jwtHelper.GenerateToken(member, roleName);
            var (rawRefresh, refreshExpiry) = _jwtHelper.GenerateRefreshToken();
            string tokenHash = _jwtHelper.HashRefreshToken(rawRefresh);

            db.Insert(new RefreshToken
            {
                MemberId = member.MemberId,
                TokenHash = tokenHash,
                ExpiresAt = refreshExpiry,
                CreatedAt = DateTime.UtcNow
            });

            return new dtoLoginResponse
            {
                Token = accessToken,
                ExpiresAt = accessExpiry,
                RefreshToken = rawRefresh,
                RefreshTokenExpiresAt = refreshExpiry,
                MemberId = member.MemberId,
                MemberName = member.MemberName,
                Email = member.Email,
                RoleName = roleName,
                BatchId = member.BatchId
            };
        }

        /// <summary>
        /// Marks all active (unrevoked) refresh tokens for a member as revoked.
        /// </summary>
        /// <param name="db">Open OrmLite connection.</param>
        /// <param name="memberId">Target member ID.</param>
        /// <returns>Count of revoked token records.</returns>
        private static int RevokeAllActiveTokens(IDbConnection db, int memberId)
        {
            var activeTokens = db.Select<RefreshToken>(rt => rt.MemberId == memberId && rt.RevokedAt == null);
            DateTime now = DateTime.UtcNow;
            foreach (var rt in activeTokens)
            {
                rt.RevokedAt = now;
                db.Update(rt);
            }
            return activeTokens.Count;
        }

        /// <summary>
        /// Projects a Member POCO into a password-free dtoMemberProfile.
        /// </summary>
        /// <param name="member">Member entity.</param>
        /// <param name="roleName">Resolved role name.</param>
        /// <param name="batchName">Optional resolved batch name.</param>
        /// <returns>dtoMemberProfile contract.</returns>
        private static dtoMemberProfile MapProfile(Member member, string roleName, string? batchName)
        {
            return new dtoMemberProfile
            {
                MemberId = member.MemberId,
                MemberName = member.MemberName,
                Email = member.Email,
                RoleId = member.RoleId,
                RoleName = roleName,
                BatchId = member.BatchId,
                BatchName = batchName,
                PhoneNo = member.PhoneNo,
                IsActive = member.IsActive
            };
        }
    }
}
