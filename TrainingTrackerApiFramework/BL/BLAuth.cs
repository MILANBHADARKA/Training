// Module Name: BLAuth.cs
// Purpose: Business logic for authentication, owner profile self-service, and Admin member CRUD.
// Description: Verifies salted PBKDF2 passwords, issues signed JWT tokens via JwtHelper, resolves
//              roles dynamically by RoleName, blocks Admin self-deletion, and seeds trainee progress.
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
    /// Handles authentication, owner profile updates, password changes, and Admin member CRUD.
    /// </summary>
    public class BLAuth
    {
        /// <summary>
        /// Authenticates credentials and generates a signed JWT Bearer token.
        /// </summary>
        /// <remarks>
        /// Called from: CLAuthController.Login()
        /// </remarks>
        /// <param name="dto">Login credentials DTO.</param>
        /// <returns>dtoLoginResponse containing JWT token and member claims.</returns>
        public dtoLoginResponse Authenticate(dtoLogin dto)
        {
            ValidateBeforePresave(dto);

            using (var db = DbConnectionHelper.OpenOrmLiteConnection())
            {
                string normalizedEmail = dto.Email.Trim().ToLowerInvariant();
                var member = db.Single<Member>(m => m.Email == normalizedEmail && m.IsActive);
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
        /// Resolves full non-sensitive profile details for a member.
        /// </summary>
        public dtoMemberProfile GetProfile(int memberId, bool includeInactive = false)
        {
            using (var db = DbConnectionHelper.OpenOrmLiteConnection())
            {
                var member = includeInactive
                    ? db.SingleById<Member>(memberId)
                    : db.Single<Member>(m => m.MemberId == memberId && m.IsActive);

                if (member == null)
                    throw new KeyNotFoundException($"Member ID {memberId} was not found.");

                var role = db.SingleById<Role>(member.RoleId);
                var batch = member.BatchId.HasValue ? db.SingleById<Batch>(member.BatchId.Value) : null;
                return MapProfile(member, role?.RoleName ?? "Unknown", batch?.BatchName);
            }
        }

        /// <summary>
        /// Allows an authenticated owner to update only basic personal fields (name, phone).
        /// </summary>
        public dtoMemberProfile UpdateMyProfile(int memberId, dtoUpdateMyProfile dto)
        {
            ValidationHelper.ValidateDto(dto);

            using (var db = DbConnectionHelper.OpenOrmLiteConnection())
            {
                var member = db.Single<Member>(m => m.MemberId == memberId && m.IsActive);
                if (member == null)
                    throw new KeyNotFoundException($"Active Member ID {memberId} was not found.");

                member.MemberName = dto.MemberName.Trim();
                member.PhoneNo = string.IsNullOrWhiteSpace(dto.PhoneNo) ? null : dto.PhoneNo!.Trim();
                member.UpdatedAt = DateTime.UtcNow;
                db.Update(member);
            }

            return GetProfile(memberId);
        }

        /// <summary>
        /// Allows an authenticated owner to change their password after verifying current password.
        /// </summary>
        public void ChangePassword(int memberId, dtoChangePassword dto)
        {
            ValidationHelper.ValidateDto(dto);

            using (var db = DbConnectionHelper.OpenOrmLiteConnection())
            {
                var member = db.Single<Member>(m => m.MemberId == memberId && m.IsActive);
                if (member == null)
                    throw new KeyNotFoundException($"Active Member ID {memberId} was not found.");

                if (!PasswordHelper.VerifyPassword(dto.CurrentPassword, member.Password))
                    throw new AuthenticationException("Current password is incorrect.");

                member.Password = PasswordHelper.HashPassword(dto.NewPassword);
                member.UpdatedAt = DateTime.UtcNow;
                db.Update(member);
            }
        }

        /// <summary>
        /// Lists members for Admin management with optional role, batch, and inactive filters.
        /// </summary>
        public List<dtoMemberProfile> GetMembers(bool includeInactive = false, int? roleId = null, int? batchId = null)
        {
            using (var db = DbConnectionHelper.OpenOrmLiteConnection())
            {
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
        }

        /// <summary>
        /// Admin-only member creation through the full transactional BL lifecycle.
        /// </summary>
        public dtoMemberProfile CreateMember(dtoCreateMember dto)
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

            return GetProfile(member.MemberId, includeInactive: true);
        }

        /// <summary>
        /// Admin-only full member update (name, email, role, batch, phone, active status).
        /// </summary>
        public dtoMemberProfile UpdateMember(int memberId, dtoUpdateMember dto, int callerAdminId)
        {
            ValidationHelper.ValidateDto(dto);

            if (memberId == callerAdminId && !dto.IsActive)
                throw new InvalidOperationException("You cannot deactivate your own Admin account.");

            using (var db = DbConnectionHelper.OpenOrmLiteConnection())
            using (var trans = db.OpenTransaction())
            {
                var existing = db.SingleById<Member>(memberId);
                if (existing == null)
                    throw new KeyNotFoundException($"Member ID {memberId} was not found.");

                existing.MemberName = dto.MemberName.Trim();
                existing.Email = dto.Email.Trim().ToLowerInvariant();
                existing.RoleId = dto.RoleId;
                existing.BatchId = dto.BatchId;
                existing.PhoneNo = string.IsNullOrWhiteSpace(dto.PhoneNo) ? null : dto.PhoneNo!.Trim();
                existing.IsActive = dto.IsActive;
                existing.UpdatedAt = DateTime.UtcNow;

                ValidateBeforeSave(db, existing);
                db.Update(existing);
                AfterSave(db, existing);
                trans.Commit();
            }

            return GetProfile(memberId, includeInactive: true);
        }

        /// <summary>
        /// Stage 1 (Login): Validates dtoLogin DataAnnotations.
        /// </summary>
        public void ValidateBeforePresave(dtoLogin dto) => ValidationHelper.ValidateDto(dto);

        /// <summary>
        /// Stage 1 (Create Member): Validates dtoCreateMember rules.
        /// </summary>
        public void ValidateBeforePresave(dtoCreateMember dto) => ValidationHelper.ValidateDto(dto);

        /// <summary>
        /// Stage 2: Maps dtoCreateMember into Member POCO with salted PBKDF2 hash.
        /// </summary>
        public Member Presave(dtoCreateMember dto)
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
        /// Stage 3: Validates unique email, active RoleId, and Trainee BatchId rule.
        /// </summary>
        public void ValidateBeforeSave(IDbConnection db, Member member)
        {
            if (db.Exists<Member>(m => m.Email == member.Email && m.MemberId != member.MemberId))
                throw new InvalidOperationException($"Email '{member.Email}' is already registered.");

            var role = db.Single<Role>(r => r.RoleId == member.RoleId && r.IsActive);
            if (role == null)
                throw new KeyNotFoundException($"Active RoleId {member.RoleId} does not exist.");

            if (string.Equals(role.RoleName, "Trainee", StringComparison.OrdinalIgnoreCase) && !member.BatchId.HasValue)
                throw new ArgumentException("A Trainee account must specify a BatchId.");

            if (member.BatchId.HasValue && !db.Exists<Batch>(b => b.BatchId == member.BatchId.Value && b.IsActive))
                throw new KeyNotFoundException($"Active Batch ID {member.BatchId.Value} was not found.");
        }

        /// <summary>
        /// Stage 4: Persists Member POCO and populates generated MemberId.
        /// </summary>
        public void Save(IDbConnection db, Member member)
        {
            member.MemberId = (int)db.Insert(member, selectIdentity: true);
        }

        /// <summary>
        /// Stage 5: Seeds missing 'Not Started' Progress rows when member role is Trainee.
        /// </summary>
        public void AfterSave(IDbConnection db, Member member)
        {
            var role = db.SingleById<Role>(member.RoleId);
            if (role == null || !string.Equals(role.RoleName, "Trainee", StringComparison.OrdinalIgnoreCase) || !member.BatchId.HasValue)
                return;

            var moduleIds = db.Select<BatchModule>(bm => bm.BatchId == member.BatchId.Value)
                              .Select(bm => bm.ModuleId)
                              .ToList();
            if (moduleIds.Count == 0) return;

            var topics = db.Select<Topic>(t => t.IsActive && Sql.In(t.ModuleId, moduleIds));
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
                }
            }
        }

        /// <summary>
        /// Stage 6: Soft-deletes a member account (blocking Admin self-deletion).
        /// </summary>
        public void Delete(int memberId, int callerAdminId)
        {
            if (memberId == callerAdminId)
                throw new InvalidOperationException("You cannot delete your own Admin account.");

            using (var db = DbConnectionHelper.OpenOrmLiteConnection())
            {
                var member = db.SingleById<Member>(memberId);
                if (member == null || !member.IsActive)
                    throw new KeyNotFoundException($"Active Member ID {memberId} was not found.");

                member.IsActive = false;
                member.UpdatedAt = DateTime.UtcNow;
                db.Update(member);
            }
        }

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
