// Module Name: DTOs.cs
// Purpose: Data Transfer Objects (DTOs) for Web API endpoints.
// Description: Decouples external API contracts from internal database entities, providing
//              clean request and response payloads for authentication, batch management,
//              progress tracking, and versioning.
// Author: Milan Bhadarka

using System;
using System.ComponentModel.DataAnnotations;

namespace BasicApiDemoFramework.Models
{
    /// <summary>
    /// Payload required for user authentication.
    /// </summary>
    public class LoginRequestDto
    {
        /// <summary>
        /// Gets or sets the member's registered email address.
        /// </summary>
        [Required(ErrorMessage = "Email is required.")]
        [EmailAddress(ErrorMessage = "Invalid email format.")]
        public string Email { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the user password.
        /// </summary>
        [Required(ErrorMessage = "Password is required.")]
        public string Password { get; set; } = string.Empty;
    }

    /// <summary>
    /// Authentication result returned upon successful login.
    /// </summary>
    public class LoginResponseDto
    {
        /// <summary>
        /// Gets or sets the signed JWT Bearer token.
        /// </summary>
        public string Token { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets token expiration time in UTC.
        /// </summary>
        public DateTime ExpiresAt { get; set; }

        /// <summary>
        /// Gets or sets authenticated member's ID.
        /// </summary>
        public int MemberId { get; set; }

        /// <summary>
        /// Gets or sets authenticated member's full name.
        /// </summary>
        public string FullName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets authenticated member's email address.
        /// </summary>
        public string Email { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets assigned security role name (Admin, Reconciler, Trainee).
        /// </summary>
        public string Role { get; set; } = string.Empty;
    }

    /// <summary>
    /// Payload required to register a new member.
    /// </summary>
    public class RegisterUserDto
    {
        /// <summary>
        /// Gets or sets full name of new member.
        /// </summary>
        [Required(ErrorMessage = "Member name is required.")]
        public string MemberName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets unique email address.
        /// </summary>
        [Required(ErrorMessage = "Email is required.")]
        [EmailAddress(ErrorMessage = "Invalid email address format.")]
        public string Email { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets account password.
        /// </summary>
        [Required(ErrorMessage = "Password is required.")]
        [MinLength(4, ErrorMessage = "Password must be at least 4 characters.")]
        public string Password { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets assigned batch ID (optional).
        /// </summary>
        public int? BatchId { get; set; }

        /// <summary>
        /// Gets or sets role ID (1 = Admin, 2 = Reconciler, 3 = Trainee).
        /// </summary>
        [Required(ErrorMessage = "RoleId is required.")]
        public int RoleId { get; set; } = 3;

        /// <summary>
        /// Gets or sets contact phone number.
        /// </summary>
        public string? PhoneNo { get; set; }
    }

    /// <summary>
    /// Payload for creating a new training batch.
    /// </summary>
    public class CreateBatchDto
    {
        /// <summary>
        /// Gets or sets batch display name.
        /// </summary>
        [Required(ErrorMessage = "Batch name is required.")]
        public string BatchName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets start date of the batch.
        /// </summary>
        [Required(ErrorMessage = "Start date is required.")]
        public DateTime StartDate { get; set; }

        /// <summary>
        /// Gets or sets anticipated end date.
        /// </summary>
        public DateTime? EndDate { get; set; }

        /// <summary>
        /// Gets or sets whether batch is actively running.
        /// </summary>
        public bool IsActive { get; set; } = true;
    }

    /// <summary>
    /// Payload for updating an existing training batch.
    /// </summary>
    public class UpdateBatchDto
    {
        /// <summary>
        /// Gets or sets updated batch name.
        /// </summary>
        [Required(ErrorMessage = "Batch name is required.")]
        public string BatchName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets updated start date.
        /// </summary>
        public DateTime StartDate { get; set; }

        /// <summary>
        /// Gets or sets updated end date.
        /// </summary>
        public DateTime? EndDate { get; set; }

        /// <summary>
        /// Gets or sets active status flag.
        /// </summary>
        public bool IsActive { get; set; }
    }

    /// <summary>
    /// Payload for updating a trainee's topic progress.
    /// </summary>
    public class UpdateProgressDto
    {
        /// <summary>
        /// Gets or sets total hours spent by trainee.
        /// </summary>
        [Range(0, 500, ErrorMessage = "Hours spent must be between 0 and 500.")]
        public decimal HoursSpent { get; set; }

        /// <summary>
        /// Gets or sets status ('Not Started', 'In Progress', 'Completed').
        /// </summary>
        [Required(ErrorMessage = "Status is required.")]
        public string Status { get; set; } = "In Progress";
    }

    /// <summary>
    /// Payload for reconciler approval or rejection of progress.
    /// </summary>
    public class ReconcileProgressDto
    {
        /// <summary>
        /// Gets or sets review tier ('Junior' or 'Senior').
        /// </summary>
        [Required(ErrorMessage = "Reconciliation tier is required (Junior or Senior).")]
        public string Tier { get; set; } = "Junior";

        /// <summary>
        /// Gets or sets decision ('Approved' or 'Rejected').
        /// </summary>
        [Required(ErrorMessage = "Decision is required ('Approved' or 'Rejected').")]
        public string Decision { get; set; } = "Approved";
    }

    /// <summary>
    /// Expanded Batch DTO demonstrating Version 2.0 API contract changes.
    /// </summary>
    public class BatchV2Dto
    {
        /// <summary>
        /// Gets or sets batch identifier.
        /// </summary>
        public int BatchId { get; set; }

        /// <summary>
        /// Gets or sets batch title.
        /// </summary>
        public string BatchName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets standardized batch code (V2 addition).
        /// </summary>
        public string BatchCode { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets total registered trainees (V2 aggregated field).
        /// </summary>
        public int TotalTrainees { get; set; }

        /// <summary>
        /// Gets or sets batch start date.
        /// </summary>
        public DateTime StartDate { get; set; }

        /// <summary>
        /// Gets or sets batch end date.
        /// </summary>
        public DateTime? EndDate { get; set; }

        /// <summary>
        /// Gets or sets human-readable status string (V2 transformation).
        /// </summary>
        public string StatusDescription { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets API version tag metadata.
        /// </summary>
        public string ApiContractVersion { get; set; } = "v2.0";
    }

    /// <summary>
    /// Payload for creating a new Module
    /// </summary>
    public class CreateModuleDto
    {
        [Required(ErrorMessage = "Module name is required.")]
        [StringLength(int.MaxValue, MinimumLength = 3, ErrorMessage = "Module name must be at least 3 characters long.")]
        public string ModuleName { get; set; } = string.Empty;

        public string ModuleDescription { get; set; } = string.Empty;
    }
}
