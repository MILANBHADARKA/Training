// Module Name: BLAuth.cs
// Purpose: Business logic for authentication and member registration following the BL lifecycle.
// Description: Verifies salted PBKDF2 credentials on login and implements ValidateBeforePresave,
//              Presave, ValidateBeforeSave, Save, AfterSave, and Delete inside a MySQL transaction
//              to register members and initialize their batch topic progress records.
// Author: Milan Bhadarka

using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using ServiceStack.OrmLite;
using TrainingTrackerCSharpDemo.DB;
using TrainingTrackerCSharpDemo.Helpers;
using TrainingTrackerCSharpDemo.Models.DTO;
using TrainingTrackerCSharpDemo.Models.POCO;

namespace TrainingTrackerCSharpDemo.BL
{
    /// <summary>
    /// Handles member authentication and registration lifecycle operations.
    /// </summary>
    public class BLAuth
    {
        /// <summary>
        /// Authenticates a member by email and PBKDF2 password verification.
        /// </summary>
        /// <remarks>
        /// Called from: CLAuthController.Login()
        /// Process Logic:
        /// 1. Validates dtoLogin via ValidateBeforePresave.
        /// 2. Queries active member record by email.
        /// 3. Verifies password against stored PBKDF2 hash.
        /// 4. Resolves security role name and returns dtoUserSession.
        /// </remarks>
        /// <param name="dto">Login credentials DTO.</param>
        /// <returns>Authenticated dtoUserSession.</returns>
        public dtoUserSession Login(dtoLogin dto)
        {
            ValidateBeforePresave(dto);

            using (var db = DbConnectionHelper.OpenOrmLiteConnection())
            {
                var member = db.Single<Member>(m => m.Email == dto.Email.Trim() && m.IsActive);
                if (member == null || !PasswordHelper.VerifyPassword(dto.Password, member.Password))
                {
                    throw new UnauthorizedAccessException("Invalid email or password.");
                }

                var role = db.SingleById<Role>(member.RoleId);
                return new dtoUserSession
                {
                    MemberId = member.MemberId,
                    MemberName = member.MemberName,
                    Email = member.Email,
                    RoleName = role?.RoleName ?? "Trainee",
                    BatchId = member.BatchId
                };
            }
        }

        /// <summary>
        /// Orchestrates member registration through the full 5-stage BL lifecycle inside a transaction.
        /// </summary>
        /// <remarks>
        /// Called from: CLAuthController.RegisterMember()
        /// Process Logic:
        /// 1. ValidateBeforePresave(dto)
        /// 2. Presave(dto) -> POCO with PBKDF2 password hash
        /// 3. ValidateBeforeSave(db, member) -> uniqueness &amp; FK rules
        /// 4. Save(db, member) -> inserts Member
        /// 5. AfterSave(db, member) -> seeds initial Progress rows for batch modules
        /// 6. Commits MySQL transaction atomically.
        /// </remarks>
        /// <param name="dto">Member registration DTO.</param>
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
        /// Stage 1 (Login): Validates login DTO annotations.
        /// </summary>
        /// <remarks>
        /// Called from: BLAuth.Login()
        /// Process Logic:
        /// 1. Runs DataAnnotations validation on dtoLogin.
        /// </remarks>
        /// <param name="dto">Login DTO.</param>
        public void ValidateBeforePresave(dtoLogin dto)
        {
            ValidationHelper.TraceStage(nameof(BLAuth), nameof(ValidateBeforePresave), "Validating dtoLogin");
            ValidationHelper.ValidateDto(dto);
        }

        /// <summary>
        /// Stage 1 (Register): Validates member registration DTO annotations and batch rules.
        /// </summary>
        /// <remarks>
        /// Called from: BLAuth.RegisterMember()
        /// Process Logic:
        /// 1. Executes DataAnnotations validation.
        /// 2. Ensures Trainees (RoleId == 3) specify a BatchId.
        /// </remarks>
        /// <param name="dto">Registration DTO.</param>
        public void ValidateBeforePresave(dtoRegisterMember dto)
        {
            ValidationHelper.TraceStage(nameof(BLAuth), nameof(ValidateBeforePresave), "Validating dtoRegisterMember");
            ValidationHelper.ValidateDto(dto);

            if (dto.RoleId == 3 && !dto.BatchId.HasValue)
            {
                throw new ArgumentException("A Trainee account must be assigned to a BatchId.");
            }
        }

        /// <summary>
        /// Stage 2: Converts dtoRegisterMember into Member POCO with a salted PBKDF2 password hash.
        /// </summary>
        /// <remarks>
        /// Called from: BLAuth.RegisterMember()
        /// Process Logic:
        /// 1. Normalizes email and member name.
        /// 2. Hashes raw password using PasswordHelper.HashPassword().
        /// 3. Initializes Member POCO with IsActive = true.
        /// </remarks>
        /// <param name="dto">Validated registration DTO.</param>
        /// <returns>Prepared Member POCO.</returns>
        public Member Presave(dtoRegisterMember dto)
        {
            ValidationHelper.TraceStage(nameof(BLAuth), nameof(Presave), "Mapping dtoRegisterMember -> Member POCO (with PBKDF2 hash)");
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
        /// Stage 3: Validates Member POCO uniqueness and foreign-key integrity prior to Save.
        /// </summary>
        /// <remarks>
        /// Called from: BLAuth.RegisterMember()
        /// Process Logic:
        /// 1. Checks email uniqueness across members.
        /// 2. Confirms RoleId exists in roles table.
        /// 3. If BatchId is supplied, verifies batch exists and is active.
        /// </remarks>
        /// <param name="db">Active OrmLite connection.</param>
        /// <param name="member">Mapped Member POCO.</param>
        public void ValidateBeforeSave(IDbConnection db, Member member)
        {
            ValidationHelper.TraceStage(nameof(BLAuth), nameof(ValidateBeforeSave), "Checking email uniqueness, RoleId, and BatchId");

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
                throw new KeyNotFoundException($"Active Batch with ID {member.BatchId.Value} was not found.");
            }
        }

        /// <summary>
        /// Stage 4: Inserts Member POCO into the database and populates generated MemberId.
        /// </summary>
        /// <remarks>
        /// Called from: BLAuth.RegisterMember()
        /// Process Logic:
        /// 1. Inserts Member via OrmLite with selectIdentity = true.
        /// 2. Stores generated primary key on POCO.
        /// </remarks>
        /// <param name="db">Active transactional database connection.</param>
        /// <param name="member">Validated Member POCO.</param>
        public void Save(IDbConnection db, Member member)
        {
            ValidationHelper.TraceStage(nameof(BLAuth), nameof(Save), "Inserting Member into 'members' table");
            long newId = db.Insert(member, selectIdentity: true);
            member.MemberId = (int)newId;
        }

        /// <summary>
        /// Stage 5: Automatically seeds initial 'Not Started' progress rows for a newly registered Trainee.
        /// </summary>
        /// <remarks>
        /// Called from: BLAuth.RegisterMember()
        /// Process Logic:
        /// 1. Checks if newly saved member is a Trainee with a BatchId.
        /// 2. Looks up modules assigned to that Batch via 'batch_modules'.
        /// 3. Inserts initial Progress rows for every active topic inside those modules.
        /// </remarks>
        /// <param name="db">Active transactional database connection.</param>
        /// <param name="member">Saved Member POCO.</param>
        public void AfterSave(IDbConnection db, Member member)
        {
            if (member.RoleId != 3 || !member.BatchId.HasValue)
            {
                ValidationHelper.TraceStage(nameof(BLAuth), nameof(AfterSave), "Non-trainee account; no progress rows to seed");
                return;
            }

            var assignedModuleIds = db.Select<BatchModule>(bm => bm.BatchId == member.BatchId.Value)
                                      .Select(bm => bm.ModuleId)
                                      .ToList();

            if (assignedModuleIds.Count == 0)
            {
                ValidationHelper.TraceStage(nameof(BLAuth), nameof(AfterSave), "No modules assigned to batch yet");
                return;
            }

            var topics = db.Select<Topic>(t => t.IsActive && Sql.In(t.ModuleId, assignedModuleIds));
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

            ValidationHelper.TraceStage(nameof(BLAuth), nameof(AfterSave), $"Seeded {topics.Count} initial Progress rows for Trainee #{member.MemberId}");
        }

        /// <summary>
        /// Stage 6: Soft-deletes a member account by marking IsActive = false.
        /// </summary>
        /// <remarks>
        /// Called from: Admin user deactivation flow
        /// Process Logic:
        /// 1. Loads Member by ID.
        /// 2. Updates IsActive = false to preserve historical FK records.
        /// </remarks>
        /// <param name="memberId">Target member ID.</param>
        public void Delete(int memberId)
        {
            ValidationHelper.TraceStage(nameof(BLAuth), nameof(Delete), $"Soft-deleting Member #{memberId}");
            using (var db = DbConnectionHelper.OpenOrmLiteConnection())
            {
                var member = db.SingleById<Member>(memberId);
                if (member == null)
                {
                    throw new KeyNotFoundException($"Member ID {memberId} was not found.");
                }

                member.IsActive = false;
                member.UpdatedAt = DateTime.UtcNow;
                db.Update(member);
            }
        }
    }
}
