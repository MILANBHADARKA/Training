// Module Name: TrainingDtos.cs
// Purpose: External DTO contracts following the company 'dto*' naming convention.
// Description: Defines validated input DTOs, profile/password contracts, role/member CRUD DTOs,
//              dual-tier reconciliation remarks DTOs, and analytics/trainee view contracts.
// Author: Milan Bhadarka

using System.ComponentModel.DataAnnotations;

namespace TrainingTrackerApiCore.Models.DTO
{
    public class dtoLogin
    {
        [Required(ErrorMessage = "Email is required.")]
        [EmailAddress(ErrorMessage = "Invalid email format.")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Password is required.")]
        public string Password { get; set; } = string.Empty;
    }

    public class dtoLoginResponse
    {
        public string Token { get; set; } = string.Empty;
        public DateTime ExpiresAt { get; set; }
        public string RefreshToken { get; set; } = string.Empty;
        public DateTime RefreshTokenExpiresAt { get; set; }
        public int MemberId { get; set; }
        public string MemberName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string RoleName { get; set; } = string.Empty;
        public int? BatchId { get; set; }
    }

    public class dtoRefreshTokenRequest
    {
        [Required(ErrorMessage = "Refresh token is required.")]
        public string RefreshToken { get; set; } = string.Empty;
    }

    public class dtoMemberProfile
    {
        public int MemberId { get; set; }
        public string MemberName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string RoleName { get; set; } = string.Empty;
        public int RoleId { get; set; }
        public int? BatchId { get; set; }
        public string? BatchName { get; set; }
        public string? PhoneNo { get; set; }
        public bool IsActive { get; set; }
    }

    public class dtoUpdateMyProfile
    {
        [Required(ErrorMessage = "Member name is required.")]
        [StringLength(100, MinimumLength = 2, ErrorMessage = "Member name must be between 2 and 100 characters.")]
        public string MemberName { get; set; } = string.Empty;

        [StringLength(20, ErrorMessage = "Phone number cannot exceed 20 characters.")]
        public string? PhoneNo { get; set; }
    }

    public class dtoChangePassword
    {
        [Required(ErrorMessage = "Current password is required.")]
        public string CurrentPassword { get; set; } = string.Empty;

        [Required(ErrorMessage = "New password is required.")]
        [MinLength(6, ErrorMessage = "New password must be at least 6 characters.")]
        public string NewPassword { get; set; } = string.Empty;
    }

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

    public class dtoRole
    {
        public int RoleId { get; set; }

        [Required(ErrorMessage = "Role name is required.")]
        [StringLength(50, MinimumLength = 2, ErrorMessage = "Role name must be between 2 and 50 characters.")]
        public string RoleName { get; set; } = string.Empty;
    }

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

    public class dtoAssignBatchModule
    {
        [Range(1, int.MaxValue, ErrorMessage = "Valid BatchId is required.")]
        public int BatchId { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Valid ModuleId is required.")]
        public int ModuleId { get; set; }
    }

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

    public class dtoModule
    {
        public int ModuleId { get; set; }

        [Required(ErrorMessage = "Module name is required.")]
        [StringLength(100, MinimumLength = 3, ErrorMessage = "Module name must be between 3 and 100 characters.")]
        public string ModuleName { get; set; } = string.Empty;

        [StringLength(255, ErrorMessage = "Description cannot exceed 255 characters.")]
        public string? Description { get; set; }
    }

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

    public class dtoProgressUpdate
    {
        [Range(0, 500, ErrorMessage = "Hours spent must be between 0 and 500.")]
        public decimal HoursSpent { get; set; }

        [Required(ErrorMessage = "Status is required.")]
        [RegularExpression("^(Not Started|In Progress|Completed)$",
            ErrorMessage = "Status must be 'Not Started', 'In Progress', or 'Completed'.")]
        public string Status { get; set; } = "In Progress";
    }

    public class dtoReconcileDecision
    {
        [Required(ErrorMessage = "Decision is required.")]
        [RegularExpression("^(Approved|Rejected)$", ErrorMessage = "Decision must be 'Approved' or 'Rejected'.")]
        public string Decision { get; set; } = "Approved";

        [StringLength(500, ErrorMessage = "Remarks cannot exceed 500 characters.")]
        public string? Remarks { get; set; }
    }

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

    public class dtoUpdateDiscussion
    {
        [Required(ErrorMessage = "Message cannot be empty.")]
        [StringLength(2000, MinimumLength = 2, ErrorMessage = "Message must be between 2 and 2000 characters.")]
        public string Message { get; set; } = string.Empty;
    }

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

    public class dtoTraineeDashboard
    {
        public int MemberId { get; set; }
        public string MemberName { get; set; } = string.Empty;
        public string? BatchName { get; set; }
        public int TotalTopics { get; set; }
        public int NotStartedTopics { get; set; }
        public int InProgressTopics { get; set; }
        public int CompletedTopics { get; set; }
        public int JrApprovedTopics { get; set; }
        public int SrApprovedTopics { get; set; }
        public int RejectedTopics { get; set; }
        public decimal TotalHoursSpent { get; set; }
        public decimal TotalTargetHours { get; set; }
        public decimal CompletionPercent { get; set; }
    }

    public class dtoSyllabusTopicItem
    {
        public int TopicId { get; set; }
        public string TopicName { get; set; } = string.Empty;
        public decimal TargetHours { get; set; }
        public int? ProgressId { get; set; }
        public decimal HoursSpent { get; set; }
        public string Status { get; set; } = "Not Started";
        public string JrReconcile { get; set; } = "Pending";
        public string? JrRemarks { get; set; }
        public string SrReconcile { get; set; } = "Pending";
        public string? SrRemarks { get; set; }
    }

    public class dtoSyllabusModuleView
    {
        public int ModuleId { get; set; }
        public string ModuleName { get; set; } = string.Empty;
        public string? Description { get; set; }
        public List<dtoSyllabusTopicItem> Topics { get; set; } = new();
    }

    public class dtoAnalyticsOverview
    {
        public int ActiveBatches { get; set; }
        public int ActiveModules { get; set; }
        public int ActiveTopics { get; set; }
        public int ActiveTrainees { get; set; }
        public int PendingJuniorReconciliations { get; set; }
        public int PendingSeniorReconciliations { get; set; }
        public decimal OverallCompletionPercent { get; set; }
    }

    public class dtoBatchSummary
    {
        public int BatchId { get; set; }
        public string BatchName { get; set; } = string.Empty;
        public int TraineeCount { get; set; }
        public int TotalProgressItems { get; set; }
        public int CompletedItems { get; set; }
        public int SrApprovedItems { get; set; }
        public decimal TotalHoursSpent { get; set; }
        public decimal CompletionPercent { get; set; }
    }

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
