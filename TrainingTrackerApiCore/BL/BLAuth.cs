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
        /// Registers a new member through the transactional BL lifecycle.
        /// </summary>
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
        public List<Member> GetAllActiveMembers()
        {
            using var db = _connHelper.OpenOrmLiteConnection();
            var list = db.Select<Member>(m => m.IsActive);
            foreach (var m in list) m.Password = "********";
            return list;
        }

        public void ValidateBeforePresave(dtoLogin dto) => _validator.ValidateOrThrow(dto);

        public void ValidateBeforePresave(dtoRegisterMember dto)
        {
            _validator.ValidateOrThrow(dto);
            if (dto.RoleId == 3 && !dto.BatchId.HasValue)
            {
                throw new ArgumentException("A Trainee account (RoleId = 3) must specify a BatchId.");
            }
        }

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

        public void Save(IDbConnection db, Member member)
        {
            long id = db.Insert(member, selectIdentity: true);
            member.MemberId = (int)id;
        }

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
