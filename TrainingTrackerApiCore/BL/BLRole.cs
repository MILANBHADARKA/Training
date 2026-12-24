// Module Name: BLRole.cs
// Purpose: DI-ready business logic for Admin-only role CRUD management.
// Description: Protects core system roles (Admin, JrReconciler, SrReconciler, Trainee) from rename
//              or deletion, and blocks soft-deleting any role still assigned to active members.
// Author: Milan Bhadarka

using System.Data;
using ServiceStack.OrmLite;
using TrainingTrackerApiCore.DB;
using TrainingTrackerApiCore.Helpers;
using TrainingTrackerApiCore.Models.DTO;
using TrainingTrackerApiCore.Models.POCO;

namespace TrainingTrackerApiCore.BL
{
    /// <summary>
    /// Manages role lookup, creation, update, and soft-deletion rules (Scoped DI).
    /// </summary>
    public class BLRole
    {
        private static readonly HashSet<string> ProtectedSystemRoles = new(StringComparer.OrdinalIgnoreCase)
        {
            "Admin",
            "JrReconciler",
            "SrReconciler",
            "Trainee"
        };

        private readonly DbConnectionHelper _connHelper;
        private readonly ValidationHelper _validator;

        /// <summary>
        /// Initializes BLRole with DI-managed connection factory and validator.
        /// </summary>
        /// <param name="connHelper">Connection factory for OrmLite access.</param>
        /// <param name="validator">DataAnnotations DTO validator.</param>
        public BLRole(DbConnectionHelper connHelper, ValidationHelper validator)
        {
            _connHelper = connHelper;
            _validator = validator;
        }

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
            using var db = _connHelper.OpenOrmLiteConnection();
            var list = includeInactive ? db.Select<Role>() : db.Select<Role>(r => r.IsActive);
            return list.OrderBy(r => r.RoleId).ToList();
        }

        /// <summary>
        /// Retrieves a single role by ID.
        /// </summary>
        /// <remarks>
        /// Called from: CLRoleController.GetById()
        /// </remarks>
        /// <param name="roleId">Target role ID.</param>
        /// <returns>Matching Role POCO.</returns>
        public Role GetById(int roleId)
        {
            using var db = _connHelper.OpenOrmLiteConnection();
            return db.SingleById<Role>(roleId)
                ?? throw new KeyNotFoundException($"Role ID {roleId} was not found.");
        }

        /// <summary>
        /// Creates a new custom role through the 6-stage BL lifecycle.
        /// </summary>
        /// <remarks>
        /// Called from: CLRoleController.Create()
        /// </remarks>
        /// <param name="dto">Role creation DTO.</param>
        /// <returns>Created Role POCO.</returns>
        public Role CreateRole(dtoRole dto)
        {
            ValidateBeforePresave(dto);
            Role role = Presave(dto);

            using (var db = _connHelper.OpenOrmLiteConnection())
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
        /// <remarks>
        /// Called from: CLRoleController.Update()
        /// </remarks>
        /// <param name="roleId">Target role ID.</param>
        /// <param name="dto">Updated role DTO.</param>
        /// <returns>Updated Role POCO.</returns>
        public Role UpdateRole(int roleId, dtoRole dto)
        {
            ValidateBeforePresave(dto);

            Role updated;
            using (var db = _connHelper.OpenOrmLiteConnection())
            using (var trans = db.OpenTransaction())
            {
                var existing = db.SingleById<Role>(roleId)
                    ?? throw new KeyNotFoundException($"Role ID {roleId} was not found.");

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
                updated = existing;
            }
            return updated;
        }

        /// <summary>
        /// Stage 1: Validates dtoRole DataAnnotations.
        /// </summary>
        /// <param name="dto">Role DTO to validate.</param>
        public void ValidateBeforePresave(dtoRole dto) => _validator.ValidateOrThrow(dto);

        /// <summary>
        /// Stage 2: Maps dtoRole into a Role POCO.
        /// </summary>
        /// <param name="dto">Validated role DTO.</param>
        /// <returns>New Role POCO.</returns>
        public Role Presave(dtoRole dto)
        {
            return new Role
            {
                RoleName = dto.RoleName.Trim(),
                IsActive = true
            };
        }

        /// <summary>
        /// Stage 3: Ensures role name uniqueness across all roles.
        /// </summary>
        /// <param name="db">Active OrmLite connection.</param>
        /// <param name="role">Prepared Role POCO.</param>
        public void ValidateBeforeSave(IDbConnection db, Role role)
        {
            if (db.Exists<Role>(r => r.RoleName == role.RoleName && r.RoleId != role.RoleId))
            {
                throw new InvalidOperationException($"Role '{role.RoleName}' already exists.");
            }
        }

        /// <summary>
        /// Stage 4: Inserts a new Role or updates an existing Role.
        /// </summary>
        /// <param name="db">Active OrmLite connection.</param>
        /// <param name="role">Role POCO to persist.</param>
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
        /// <param name="role">Saved Role POCO.</param>
        public void AfterSave(Role role) { }

        /// <summary>
        /// Stage 6 (Soft Delete): Deactivates a custom role if no active members reference it.
        /// </summary>
        /// <remarks>
        /// Called from: CLRoleController.Delete()
        /// </remarks>
        /// <param name="roleId">Target role ID.</param>
        public void Delete(int roleId)
        {
            using var db = _connHelper.OpenOrmLiteConnection();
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
