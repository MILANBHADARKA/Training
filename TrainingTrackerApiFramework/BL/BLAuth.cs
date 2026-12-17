// Module Name: BLAuth.cs
// Purpose: Business logic for authentication and transactional member registration.
// Description: Verifies salted PBKDF2 passwords, issues signed JWT tokens via JwtHelper, and runs
//              ValidateBeforePresave -> Presave -> ValidateBeforeSave -> Save -> AfterSave for user registration.
// Author: Milan Bhadarka

using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Security.Authentication;
using ServiceStack.OrmLite;
using TrainingTrackerApiFramework.DB;
using TrainingTrackerApiFramework.Helpers;
using TrainingTrackerApiFramework.Models.DTO;
using TrainingTrackerApiFramework.Models.POCO;

namespace TrainingTrackerApiFramework.BL
{
    /// <summary>
    /// Handles authentication, JWT issuance, and member lifecycle management.
    /// </summary>
    public class BLAuth
    {
        /// <summary>
        /// Authenticates credentials and generates a signed JWT Bearer token.
        /// </summary>
        /// <remarks>
        /// Called from: CLAuthController.Login()
        /// Process Logic:
        /// 1. Validates dtoLogin via ValidateBeforePresave.
        /// 2. Looks up active Member and verifies PBKDF2 password hash.
        /// 3. Resolves role name and signs JWT token via JwtHelper.
        /// </remarks>
        /// <param name="dto">Login credentials DTO.</param>
        /// <returns>dtoLoginResponse containing JWT token and member claims.</returns>
        public dtoLoginResponse Authenticate(dtoLogin dto)
        {
            ValidateBeforePresave(dto);

            using (var db = DbConnectionHelper.OpenOrmLiteConnection())
            {
                var member = db.Single<Member>(m => m.Email == dto.Email.Trim().ToLowerInvariant() && m.IsActive);
                if (member == null || !PasswordHelper.VerifyPassword(dto.Password, member.Password))
                {
                    throw new AuthenticationException("Invalid email or password.");
                }

                var role = db.SingleById<Role>(member.RoleId);
                string roleName = role?.RoleName ?? "Trainee";

                var (token, expiresAt) = JwtHelper.GenerateToken(member, roleName);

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
        }

        /// <summary>
        /// Registers a new member through the full transactional BL lifecycle.
        /// </summary>
        /// <remarks>
        /// Called from: CLAuthController.Register()
        /// Process Logic:
        /// 1. ValidateBeforePresave(dto)
        /// 2. Presave(dto) -> hashes password with PBKDF2
        /// 3. ValidateBeforeSave(db, member) -> checks email uniqueness, RoleId, and BatchId
        /// 4. Save(db, member) -> inserts Member
        /// 5. AfterSave(db, member) -> seeds initial Progress rows inside transaction
        /// </remarks>
        /// <param name="dto">Registration DTO.</param>
        /// <returns>Created Member POCO with masked password.</returns>
        public Member RegisterMember(dtoRegisterMember dto)
        {
            ValidateBeforePresave(dto);
            Member member = Presave(dto);

            using (var db = DbConnectionHelper.OpenOrmLiteConnection())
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
        /// Retrieves active members with masked passwords.
        /// </summary>
        /// <remarks>
        /// Called from: CLAuthController.GetMembers()
        /// Process Logic:
        /// 1. Queries active members from MySQL and masks Password field.
        /// </remarks>
        /// <returns>List of Member POCOs with masked credentials.</returns>
        public List<Member> GetAllActiveMembers()
        {
            using (var db = DbConnectionHelper.OpenOrmLiteConnection())
            {
                var list = db.Select<Member>(m => m.IsActive);
                foreach (var m in list)
                {
                    m.Password = "********";
                }
                return list;
            }
        }

        /// <summary>
        /// Stage 1 (Login): Validates dtoLogin DataAnnotations.
        /// </summary>
        public void ValidateBeforePresave(dtoLogin dto)
        {
            ValidationHelper.ValidateDto(dto);
        }

        /// <summary>
        /// Stage 1 (Register): Validates dtoRegisterMember rules.
        /// </summary>
        public void ValidateBeforePresave(dtoRegisterMember dto)
        {
            ValidationHelper.ValidateDto(dto);
            if (dto.RoleId == 3 && !dto.BatchId.HasValue)
            {
                throw new ArgumentException("A Trainee account (RoleId = 3) must specify a BatchId.");
            }
        }

        /// <summary>
        /// Stage 2: Maps dtoRegisterMember into Member POCO with salted PBKDF2 hash.
        /// </summary>
        public Member Presave(dtoRegisterMember dto)
        {
            return new Member
            {
                MemberName = dto.MemberName.Trim(),
                Email = dto.Email.Trim().ToLowerInvariant(),
                Password = PasswordHelper.HashPassword(dto.Password),
                RoleId = dto.RoleId,
                BatchId = dto.BatchId,
                PhoneNo = string.IsNullOrWhiteSpace(dto.PhoneNo) ? null : dto.PhoneNo!.Trim(),
                IsActive = true,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };
        }

        /// <summary>
        /// Stage 3: Validates unique email, existing RoleId, and active BatchId.
        /// </summary>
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
        /// Stage 4: Persists Member POCO and populates generated MemberId.
        /// </summary>
        public void Save(IDbConnection db, Member member)
        {
            long newId = db.Insert(member, selectIdentity: true);
            member.MemberId = (int)newId;
        }

        /// <summary>
        /// Stage 5: Automatically inserts 'Not Started' Progress rows for a newly registered Trainee.
        /// </summary>
        public void AfterSave(IDbConnection db, Member member)
        {
            if (member.RoleId != 3 || !member.BatchId.HasValue)
            {
                return;
            }

            var moduleIds = db.Select<BatchModule>(bm => bm.BatchId == member.BatchId.Value)
                              .Select(bm => bm.ModuleId)
                              .ToList();

            if (moduleIds.Count == 0)
            {
                return;
            }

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
        }

        /// <summary>
        /// Stage 6: Soft-deletes a member account.
        /// </summary>
        public void Delete(int memberId)
        {
            using (var db = DbConnectionHelper.OpenOrmLiteConnection())
            {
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
}
