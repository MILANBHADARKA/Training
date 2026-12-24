// Module Name: BLRole.cs
// Purpose: Business logic for Admin-only role CRUD management.
// Description: Protects core system roles (Admin, JrReconciler, SrReconciler, Trainee) from rename
//              or deletion, and blocks soft-deleting roles assigned to active members.
// Author: Milan Bhadarka

using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using ServiceStack.OrmLite;
using TrainingTrackerApiFramework.DB;
using TrainingTrackerApiFramework.Helpers;
using TrainingTrackerApiFramework.Models.DTO;
using TrainingTrackerApiFramework.Models.POCO;

namespace TrainingTrackerApiFramework.BL
{
    /// <summary>
    /// Manages role lookup, creation, update, and soft-deletion rules.
    /// </summary>
    public class BLRole
    {
        private static readonly HashSet<string> ProtectedSystemRoles = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "Admin",
            "JrReconciler",
            "SrReconciler",
            "Trainee"
        };

        /// <summary>
        /// Lists roles, optionally including inactive soft-deleted entries.
        /// </summary>
        /// <remarks>
        /// Called from: CLRoleController.GetAll()
        /// </remarks>
        /// <param name="includeInactive">True to include deactivated roles.</param>
        /// <returns>List of Role POCOs ordered by RoleId.</returns>
        public List<Role> GetAll(bool includeInactive = false)
        {
            using (var db = DbConnectionHelper.OpenOrmLiteConnection())
            {
                var list = includeInactive ? db.Select<Role>() : db.Select<Role>(r => r.IsActive);
                return list.OrderBy(r => r.RoleId).ToList();
            }
        }

        /// <summary>
        /// Retrieves a single role by ID.
        /// </summary>
        /// <param name="roleId">Target role ID.</param>
        /// <returns>Matching Role POCO.</returns>
        public Role GetById(int roleId)
        {
            using (var db = DbConnectionHelper.OpenOrmLiteConnection())
            {
                var role = db.SingleById<Role>(roleId);
                if (role == null)
                {
                    throw new KeyNotFoundException($"Role ID {roleId} was not found.");
                }
                return role;
            }
        }

        /// <summary>
        /// Creates a new custom role through the 6-stage BL lifecycle.
        /// </summary>
        /// <param name="dto">Role creation DTO.</param>
        /// <returns>Created Role POCO.</returns>
        public Role CreateRole(dtoRole dto)
        {
            ValidateBeforePresave(dto);
            Role role = Presave(dto);

            using (var db = DbConnectionHelper.OpenOrmLiteConnection())
            using (var trans = db.OpenTransaction())
            {
                ValidateBeforeSave(db, role);
                Save(db, role);
                AfterSave(role);
                trans.Commit();
            }

            return role;
        }

        /// <summary>
        /// Updates an existing custom role while protecting core system roles from rename.
        /// </summary>
        /// <param name="roleId">Target role ID.</param>
        /// <param name="dto">Updated role DTO.</param>
        /// <returns>Updated Role POCO.</returns>
        public Role UpdateRole(int roleId, dtoRole dto)
        {
            ValidateBeforePresave(dto);

            using (var db = DbConnectionHelper.OpenOrmLiteConnection())
            using (var trans = db.OpenTransaction())
            {
                var existing = db.SingleById<Role>(roleId);
                if (existing == null)
                {
                    throw new KeyNotFoundException($"Role ID {roleId} was not found.");
                }

                if (ProtectedSystemRoles.Contains(existing.RoleName) &&
                    !string.Equals(existing.RoleName, dto.RoleName.Trim(), StringComparison.OrdinalIgnoreCase))
                {
                    throw new InvalidOperationException($"System role '{existing.RoleName}' cannot be renamed.");
                }

                existing.RoleName = dto.RoleName.Trim();
                ValidateBeforeSave(db, existing);
                Save(db, existing);
                AfterSave(existing);
                trans.Commit();
                return existing;
            }
        }

        /// <summary>
        /// Stage 1: Validates dtoRole DataAnnotations.
        /// </summary>
        public void ValidateBeforePresave(dtoRole dto) => ValidationHelper.ValidateDto(dto);

        /// <summary>
        /// Stage 2: Maps dtoRole into a Role POCO.
        /// </summary>
        public Role Presave(dtoRole dto) => new Role { RoleName = dto.RoleName.Trim(), IsActive = true };

        /// <summary>
        /// Stage 3: Ensures role name uniqueness.
        /// </summary>
        public void ValidateBeforeSave(IDbConnection db, Role role)
        {
            if (db.Exists<Role>(r => r.RoleName == role.RoleName && r.RoleId != role.RoleId))
            {
                throw new InvalidOperationException($"Role '{role.RoleName}' already exists.");
            }
        }

        /// <summary>
        /// Stage 4: Inserts or updates a Role POCO.
        /// </summary>
        public void Save(IDbConnection db, Role role)
        {
            if (role.RoleId == 0)
                role.RoleId = (int)db.Insert(role, selectIdentity: true);
            else
                db.Update(role);
        }

        /// <summary>
        /// Stage 5: Post-save hook reserved for audit or policy refresh.
        /// </summary>
        public void AfterSave(Role role) { }

        /// <summary>
        /// Stage 6: Soft-deletes a custom role if not assigned to active members.
        /// </summary>
        public void Delete(int roleId)
        {
            using (var db = DbConnectionHelper.OpenOrmLiteConnection())
            {
                var role = db.SingleById<Role>(roleId);
                if (role == null || !role.IsActive)
                    throw new KeyNotFoundException($"Active Role ID {roleId} was not found.");

                if (ProtectedSystemRoles.Contains(role.RoleName))
                    throw new InvalidOperationException($"System role '{role.RoleName}' cannot be deleted.");

                if (db.Exists<Member>(m => m.RoleId == roleId && m.IsActive))
                    throw new InvalidOperationException($"Role '{role.RoleName}' is still assigned to active member(s).");

                role.IsActive = false;
                db.Update(role);
            }
        }
    }
}
