// Module Name: BLAuth.cs
// Purpose: DI-ready business logic for authentication and transactional member registration.
// Description: Verifies PBKDF2 hashes, generates JWT tokens via JwtHelper, logs structured events,
//              records login metrics, and executes the 6-stage BL lifecycle for member registration.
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
    /// Handles authentication, JWT issuance, and member registration lifecycle (Scoped DI).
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
        /// <param name="connHelper">Connection factory for OrmLite and MySQL access.</param>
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
        /// Authenticates login credentials and returns a signed JWT Bearer token.
        /// </summary>
        /// <remarks>
        /// Called from: CLAuthController.Login()
        /// Process Logic:
        /// 1. Validates dtoLogin via ValidateBeforePresave().
        /// 2. Looks up active member by normalized email and verifies PBKDF2 password hash.
        /// 3. Resolves role name, generates signed JWT, records login metric, and logs event.
        /// </remarks>
        /// <param name="dto">User email and password login payload.</param>
        /// <returns>dtoLoginResponse containing JWT token, expiry, and member metadata.</returns>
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
            var (token, expiresAt) = _jwtHelper.GenerateToken(member, roleName);

            _metrics.RecordLoginSuccess(roleName);
            _logger.LogInformation("Member {MemberId} logged in with role {RoleName}", member.MemberId, roleName);

            return new dtoLoginResponse
            {
                Token = token,
                ExpiresAt = expiresAt,
                MemberId = member.MemberId,
                MemberName = member.MemberName,
                Email = member.Email,
                RoleName = roleName,
                BatchId = member.BatchId
            };
        }

        /// <summary>
        /// Registers a new member through the transactional 6-stage BL lifecycle.
        /// </summary>
        /// <remarks>
        /// Called from: CLAuthController.Register()
        /// Process Logic:
        /// 1. ValidateBeforePresave(dto)
        /// 2. Presave(dto) -> hashes password and maps Member POCO
        /// 3. ValidateBeforeSave(db, member) -> checks duplicate email, role, and batch
        /// 4. Save(db, member) -> inserts Member record
        /// 5. AfterSave(db, member) -> seeds Progress rows when registering a Trainee
        /// 6. Masks password before returning Member to caller
        /// </remarks>
        /// <param name="dto">New member registration DTO.</param>
        /// <returns>Created Member entity with masked password.</returns>
        public Member RegisterMember(dtoRegisterMember dto)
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

            member.Password = "********";
            return member;
        }

        /// <summary>
        /// Lists all active members with masked credentials.
        /// </summary>
        /// <remarks>
        /// Called from: CLAuthController.GetMembers()
        /// Process Logic:
        /// 1. Queries active members via OrmLite.
        /// 2. Replaces stored password hashes with masked placeholder before returning.
        /// </remarks>
        /// <returns>List of active Member POCOs with masked passwords.</returns>
        public List<Member> GetAllActiveMembers()
        {
            using var db = _connHelper.OpenOrmLiteConnection();
            var list = db.Select<Member>(m => m.IsActive);
            foreach (var m in list) m.Password = "********";
            return list;
        }

        /// <summary>
        /// Stage 1 (Login): Validates login DTO DataAnnotations.
        /// </summary>
        /// <remarks>
        /// Called from: BLAuth.Authenticate()
        /// </remarks>
        /// <param name="dto">Login payload to validate.</param>
        public void ValidateBeforePresave(dtoLogin dto) => _validator.ValidateOrThrow(dto);

        /// <summary>
        /// Stage 1 (Register): Validates registration DTO rules and Trainee BatchId requirement.
        /// </summary>
        /// <remarks>
        /// Called from: BLAuth.RegisterMember()
        /// Process Logic:
        /// 1. Runs DataAnnotations validation.
        /// 2. Ensures RoleId 3 (Trainee) provides a valid BatchId.
        /// </remarks>
        /// <param name="dto">Registration DTO to validate.</param>
        public void ValidateBeforePresave(dtoRegisterMember dto)
        {
            _validator.ValidateOrThrow(dto);
            if (dto.RoleId == 3 && !dto.BatchId.HasValue)
            {
                throw new ArgumentException("A Trainee account (RoleId = 3) must specify a BatchId.");
            }
        }

        /// <summary>
        /// Stage 2 (Register): Maps dtoRegisterMember into a Member POCO with hashed password.
        /// </summary>
        /// <remarks>
        /// Called from: BLAuth.RegisterMember()
        /// </remarks>
        /// <param name="dto">Validated registration payload.</param>
        /// <returns>New Member entity ready for persistence.</returns>
        public Member Presave(dtoRegisterMember dto)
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
        /// Stage 3 (Register): Verifies email uniqueness, role existence, and active batch assignment.
        /// </summary>
        /// <remarks>
        /// Called from: BLAuth.RegisterMember()
        /// Process Logic:
        /// 1. Rejects duplicate email addresses with InvalidOperationException (409).
        /// 2. Confirms RoleId and optional BatchId exist and are active.
        /// </remarks>
        /// <param name="db">Active OrmLite transactional connection.</param>
        /// <param name="member">Prepared Member POCO.</param>
        public void ValidateBeforeSave(IDbConnection db, Member member)
        {
            if (db.Exists<Member>(m => m.Email == member.Email))
            {
                throw new InvalidOperationException($"Email '{member.Email}' is already registered.");
            }

            if (!db.Exists<Role>(r => r.RoleId == member.RoleId))
            {
                throw new KeyNotFoundException($"RoleId {member.RoleId} does not exist.");
            }

            if (member.BatchId.HasValue && !db.Exists<Batch>(b => b.BatchId == member.BatchId.Value && b.IsActive))
            {
                throw new KeyNotFoundException($"Active Batch ID {member.BatchId.Value} was not found.");
            }
        }

        /// <summary>
        /// Stage 4 (Register): Inserts Member record and captures auto-generated MemberId.
        /// </summary>
        /// <remarks>
        /// Called from: BLAuth.RegisterMember()
        /// </remarks>
        /// <param name="db">Active OrmLite transactional connection.</param>
        /// <param name="member">Member entity to insert.</param>
        public void Save(IDbConnection db, Member member)
        {
            long id = db.Insert(member, selectIdentity: true);
            member.MemberId = (int)id;
        }

        /// <summary>
        /// Stage 5 (Register): Seeds initial 'Not Started' Progress rows for newly registered Trainees.
        /// </summary>
        /// <remarks>
        /// Called from: BLAuth.RegisterMember()
        /// Process Logic:
        /// 1. Skips non-Trainee accounts or members without a BatchId.
        /// 2. Loads modules assigned to the batch via batch_modules.
        /// 3. Inserts default Progress rows for every active topic in those modules.
        /// </remarks>
        /// <param name="db">Active OrmLite transactional connection.</param>
        /// <param name="member">Newly inserted Member POCO.</param>
        public void AfterSave(IDbConnection db, Member member)
        {
            if (member.RoleId != 3 || !member.BatchId.HasValue)
            {
                return;
            }

            var moduleIds = db.Select<BatchModule>(bm => bm.BatchId == member.BatchId.Value)
                              .Select(bm => bm.ModuleId)
                              .ToList();

            if (moduleIds.Count == 0) return;

            var topics = db.Select<Topic>(t => t.IsActive && Sql.In(t.ModuleId, moduleIds));
            foreach (var topic in topics)
            {
                db.Insert(new Progress
                {
                    MemberId = member.MemberId,
                    TopicId = topic.TopicId,
                    HoursSpent = 0.00m,
                    Status = "Not Started",
                    JrReconcile = "Pending",
                    SrReconcile = "Pending"
                });
            }

            _logger.LogInformation("Seeded {TopicCount} Progress rows for new Trainee {MemberId}", topics.Count, member.MemberId);
        }

        /// <summary>
        /// Stage 6 (Soft Delete): Deactivates an active member without breaking historical records.
        /// </summary>
        /// <remarks>
        /// Called from: Future admin member-management endpoints.
        /// Process Logic:
        /// 1. Verifies member exists and is active.
        /// 2. Sets IsActive = false and persists update.
        /// </remarks>
        /// <param name="memberId">Target member ID.</param>
        public void Delete(int memberId)
        {
            using var db = _connHelper.OpenOrmLiteConnection();
            var member = db.SingleById<Member>(memberId);
            if (member == null || !member.IsActive)
            {
                throw new KeyNotFoundException($"Active Member ID {memberId} was not found.");
            }

            member.IsActive = false;
            member.UpdatedAt = DateTime.UtcNow;
            db.Update(member);
        }
    }
}
