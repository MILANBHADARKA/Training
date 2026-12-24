// Module Name: TrainingDtos.cs
// Purpose: External API request/response Data Transfer Objects following 'dto*' convention.
// Description: Separates REST API contracts from internal MySQL POCOs for CRUD across all tables,
//              owner profile updates, dual-tier reconciliation remarks, V2 batch contract, and dashboards.
// Author: Milan Bhadarka

using System;
using System.ComponentModel.DataAnnotations;

namespace TrainingTrackerApiFramework.Models.DTO
{
    /// <summary>
    /// DTO for login credentials.
    /// </summary>
    public class dtoLogin
    {
        [Required(ErrorMessage = "Email is required.")]
        [EmailAddress(ErrorMessage = "Invalid email format.")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Password is required.")]
        public string Password { get; set; } = string.Empty;
    }

    /// <summary>
    /// DTO returned upon successful JWT authentication.
    /// </summary>
    public class dtoLoginResponse
    {
        public string Token { get; set; } = string.Empty;
        public DateTime ExpiresAt { get; set; }
        public int MemberId { get; set; }
        public string MemberName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string RoleName { get; set; } = string.Empty;
        public int? BatchId { get; set; }
    }

    /// <summary>
    /// Password-free member profile DTO.
    /// </summary>
    public class dtoMemberProfile
    {
        public int MemberId { get; set; }
        public string MemberName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public int RoleId { get; set; }
        public string RoleName { get; set; } = string.Empty;
        public int? BatchId { get; set; }
        public string? BatchName { get; set; }
        public string? PhoneNo { get; set; }
        public bool IsActive { get; set; }
    }

    /// <summary>
    /// DTO allowing an authenticated owner to edit only basic profile details.
    /// </summary>
    public class dtoUpdateMyProfile
    {
        [Required(ErrorMessage = "Member name is required.")]
        [StringLength(100, MinimumLength = 2, ErrorMessage = "Member name must be between 2 and 100 characters.")]
        public string MemberName { get; set; } = string.Empty;

        [StringLength(20, ErrorMessage = "Phone number cannot exceed 20 characters.")]
        public string? PhoneNo { get; set; }
    }

    /// <summary>
    /// DTO for changing an authenticated member's password.
    /// </summary>
    public class dtoChangePassword
    {
        [Required(ErrorMessage = "Current password is required.")]
        public string CurrentPassword { get; set; } = string.Empty;

        [Required(ErrorMessage = "New password is required.")]
        [MinLength(6, ErrorMessage = "New password must be at least 6 characters.")]
        public string NewPassword { get; set; } = string.Empty;
    }

    /// <summary>
    /// DTO for Admin-only member creation.
    /// </summary>
    public class dtoCreateMember
    {
        [Required(ErrorMessage = "Member name is required.")]
        [StringLength(100, MinimumLength = 2, ErrorMessage = "Member name must be between 2 and 100 characters.")]
        public string MemberName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Email is required.")]
        [EmailAddress(ErrorMessage = "Invalid email format.")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Password is required.")]
        [MinLength(4, ErrorMessage = "Password must be at least 4 characters.")]
        public string Password { get; set; } = string.Empty;

        [Range(1, int.MaxValue, ErrorMessage = "Valid RoleId is required.")]
        public int RoleId { get; set; }

        public int? BatchId { get; set; }

        [StringLength(20, ErrorMessage = "Phone number cannot exceed 20 characters.")]
        public string? PhoneNo { get; set; }
    }

    /// <summary>
    /// DTO for Admin-only member updates.
    /// </summary>
    public class dtoUpdateMember
    {
        [Required(ErrorMessage = "Member name is required.")]
        [StringLength(100, MinimumLength = 2, ErrorMessage = "Member name must be between 2 and 100 characters.")]
        public string MemberName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Email is required.")]
        [EmailAddress(ErrorMessage = "Invalid email format.")]
        public string Email { get; set; } = string.Empty;

        [Range(1, int.MaxValue, ErrorMessage = "Valid RoleId is required.")]
        public int RoleId { get; set; }

        public int? BatchId { get; set; }

        [StringLength(20, ErrorMessage = "Phone number cannot exceed 20 characters.")]
        public string? PhoneNo { get; set; }

        public bool IsActive { get; set; } = true;
    }

    /// <summary>
    /// DTO for creating or updating custom roles.
    /// </summary>
    public class dtoRole
    {
        public int RoleId { get; set; }

        [Required(ErrorMessage = "Role name is required.")]
        [StringLength(50, MinimumLength = 2, ErrorMessage = "Role name must be between 2 and 50 characters.")]
        public string RoleName { get; set; } = string.Empty;
    }

    /// <summary>
    /// DTO for creating or updating a training batch.
    /// </summary>
    public class dtoBatch
    {
        public int BatchId { get; set; }

        [Required(ErrorMessage = "Batch name is required.")]
        [StringLength(100, MinimumLength = 3, ErrorMessage = "Batch name must be between 3 and 100 characters.")]
        public string BatchName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Start date is required.")]
        public DateTime StartDate { get; set; }

        public DateTime? EndDate { get; set; }
    }

    /// <summary>
    /// Enriched Batch response contract for API Version 2.0.
    /// </summary>
    public class dtoBatchV2
    {
        public int BatchId { get; set; }
        public string BatchName { get; set; } = string.Empty;
        public string BatchCode { get; set; } = string.Empty;
        public int TotalTrainees { get; set; }
        public int AssignedModulesCount { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime? EndDate { get; set; }
        public string StatusLabel { get; set; } = string.Empty;
        public string ApiVersion { get; set; } = "v2.0";
    }

    /// <summary>
    /// DTO for assigning a module to a batch in 'batch_modules'.
    /// </summary>
    public class dtoAssignBatchModule
    {
        [Range(1, int.MaxValue, ErrorMessage = "Valid BatchId is required.")]
        public int BatchId { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Valid ModuleId is required.")]
        public int ModuleId { get; set; }
    }

    /// <summary>
    /// Read DTO showing modules assigned to a batch along with topic count.
    /// </summary>
    public class dtoBatchModuleView
    {
        public int BatchModuleId { get; set; }
        public int BatchId { get; set; }
        public int ModuleId { get; set; }
        public string ModuleName { get; set; } = string.Empty;
        public string? Description { get; set; }
        public int TopicCount { get; set; }
        public DateTime? AssignedAt { get; set; }
    }

    /// <summary>
    /// DTO for creating or updating a syllabus module.
    /// </summary>
    public class dtoModule
    {
        public int ModuleId { get; set; }

        [Required(ErrorMessage = "Module name is required.")]
        [StringLength(100, MinimumLength = 3, ErrorMessage = "Module name must be between 3 and 100 characters.")]
        public string ModuleName { get; set; } = string.Empty;

        [StringLength(255, ErrorMessage = "Description cannot exceed 255 characters.")]
        public string? Description { get; set; }
    }

    /// <summary>
    /// DTO for creating or updating a learning topic inside a module.
    /// </summary>
    public class dtoTopic
    {
        public int TopicId { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Valid ModuleId is required.")]
        public int ModuleId { get; set; }

        [Required(ErrorMessage = "Topic name is required.")]
        [StringLength(100, MinimumLength = 3, ErrorMessage = "Topic name must be between 3 and 100 characters.")]
        public string TopicName { get; set; } = string.Empty;

        [Range(0.5, 200, ErrorMessage = "Target hours must be between 0.5 and 200.")]
        public decimal TargetHours { get; set; } = 2.0m;
    }

    /// <summary>
    /// DTO for manually creating a progress row for a trainee and topic.
    /// </summary>
    public class dtoCreateProgress
    {
        [Range(1, int.MaxValue, ErrorMessage = "Valid MemberId is required.")]
        public int MemberId { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Valid TopicId is required.")]
        public int TopicId { get; set; }

        [Range(0, 500, ErrorMessage = "Hours spent must be between 0 and 500.")]
        public decimal HoursSpent { get; set; } = 0.00m;

        [Required(ErrorMessage = "Status is required.")]
        [RegularExpression("^(Not Started|In Progress|Completed)$",
            ErrorMessage = "Status must be 'Not Started', 'In Progress', or 'Completed'.")]
        public string Status { get; set; } = "Not Started";
    }

    /// <summary>
    /// DTO for updating a trainee's hours spent and topic status.
    /// </summary>
    public class dtoProgressUpdate
    {
        [Range(0, 500, ErrorMessage = "Hours spent must be between 0 and 500.")]
        public decimal HoursSpent { get; set; }

        [Required(ErrorMessage = "Status is required.")]
        [RegularExpression("^(Not Started|In Progress|Completed)$",
            ErrorMessage = "Status must be 'Not Started', 'In Progress', or 'Completed'.")]
        public string Status { get; set; } = "In Progress";
    }

    /// <summary>
    /// DTO for Junior or Senior reconciliation decision with optional remarks.
    /// </summary>
    public class dtoReconcileDecision
    {
        [Required(ErrorMessage = "Decision is required.")]
        [RegularExpression("^(Approved|Rejected)$", ErrorMessage = "Decision must be 'Approved' or 'Rejected'.")]
        public string Decision { get; set; } = "Approved";

        [StringLength(500, ErrorMessage = "Remarks cannot exceed 500 characters.")]
        public string? Remarks { get; set; }
    }

    /// <summary>
    /// DTO for posting a new doubt question or threaded reply.
    /// </summary>
    public class dtoDiscussion
    {
        [Range(1, int.MaxValue, ErrorMessage = "Valid BatchId is required.")]
        public int BatchId { get; set; }

        public int? TopicId { get; set; }
        public int? ParentId { get; set; }

        [Required(ErrorMessage = "Message cannot be empty.")]
        [StringLength(2000, MinimumLength = 2, ErrorMessage = "Message must be between 2 and 2000 characters.")]
        public string Message { get; set; } = string.Empty;
    }

    /// <summary>
    /// DTO for editing an existing discussion message (author only).
    /// </summary>
    public class dtoUpdateDiscussion
    {
        [Required(ErrorMessage = "Message cannot be empty.")]
        [StringLength(2000, MinimumLength = 2, ErrorMessage = "Message must be between 2 and 2000 characters.")]
        public string Message { get; set; } = string.Empty;
    }

    /// <summary>
    /// Read DTO for joined progress rows with reconciliation metadata and remarks.
    /// </summary>
    public class dtoProgressView
    {
        public int ProgressId { get; set; }
        public int MemberId { get; set; }
        public string MemberName { get; set; } = string.Empty;
        public int ModuleId { get; set; }
        public string ModuleName { get; set; } = string.Empty;
        public int TopicId { get; set; }
        public string TopicName { get; set; } = string.Empty;
        public decimal TargetHours { get; set; }
        public decimal HoursSpent { get; set; }
        public string Status { get; set; } = string.Empty;
        public DateTime? CompletedOn { get; set; }
        public string JrReconcile { get; set; } = string.Empty;
        public int? JrReconcilerId { get; set; }
        public DateTime? JrApprovedOn { get; set; }
        public string? JrRemarks { get; set; }
        public string SrReconcile { get; set; } = string.Empty;
        public int? SrReconcilerId { get; set; }
        public DateTime? SrApprovedOn { get; set; }
        public string? SrRemarks { get; set; }
    }

    /// <summary>
    /// Read DTO for 2D GROUP BY completion analytics per Member x Module.
    /// </summary>
    public class dtoDashboardSummary
    {
        public string MemberName { get; set; } = string.Empty;
        public string ModuleName { get; set; } = string.Empty;
        public int TotalTopics { get; set; }
        public int CompletedTopics { get; set; }
        public int SrApprovedTopics { get; set; }
        public decimal TotalHoursSpent { get; set; }
        public decimal TotalTargetHours { get; set; }
        public decimal CompletionPercent { get; set; }
    }

    /// <summary>
    /// Read DTO for discussion threads with author, deleted placeholder, and edited flags.
    /// </summary>
    public class dtoDiscussionView
    {
        public int DiscussionId { get; set; }
        public int BatchId { get; set; }
        public int? TopicId { get; set; }
        public int? ParentId { get; set; }
        public int MemberId { get; set; }
        public string BatchName { get; set; } = string.Empty;
        public string? TopicName { get; set; }
        public string AuthorName { get; set; } = string.Empty;
        public string AuthorRole { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        public bool IsDeleted { get; set; }
        public bool IsEdited { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
    }
}
