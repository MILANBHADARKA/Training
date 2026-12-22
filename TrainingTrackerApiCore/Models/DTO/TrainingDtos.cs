// Module Name: TrainingDtos.cs
// Purpose: External DTO contracts following the company 'dto*' naming convention.
// Description: Defines validated input DTOs, read projections, V2 batch contract, and generic
//              server-side paging DTOs for DevExtreme DataGrid integration.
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
        public int MemberId { get; set; }
        public string MemberName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string RoleName { get; set; } = string.Empty;
        public int? BatchId { get; set; }
    }

    public class dtoRegisterMember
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

        [Range(1, 3, ErrorMessage = "RoleId must be 1 (Admin), 2 (Reconciler), or 3 (Trainee).")]
        public int RoleId { get; set; } = 3;

        public int? BatchId { get; set; }

        [StringLength(20, ErrorMessage = "Phone number cannot exceed 20 characters.")]
        public string? PhoneNo { get; set; }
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

    public class dtoAssignBatchModule
    {
        [Range(1, int.MaxValue, ErrorMessage = "Valid BatchId is required.")]
        public int BatchId { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Valid ModuleId is required.")]
        public int ModuleId { get; set; }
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
        [Range(1, int.MaxValue, ErrorMessage = "Valid ModuleId is required.")]
        public int ModuleId { get; set; }

        [Required(ErrorMessage = "Topic name is required.")]
        [StringLength(100, MinimumLength = 3, ErrorMessage = "Topic name must be between 3 and 100 characters.")]
        public string TopicName { get; set; } = string.Empty;

        [Range(0.5, 200, ErrorMessage = "Target hours must be between 0.5 and 200.")]
        public decimal TargetHours { get; set; } = 2.0m;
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

    public class dtoReconcileProgress
    {
        [Required(ErrorMessage = "Tier is required.")]
        [RegularExpression("^(Junior|Senior)$", ErrorMessage = "Tier must be 'Junior' or 'Senior'.")]
        public string Tier { get; set; } = "Junior";

        [Required(ErrorMessage = "Decision is required.")]
        [RegularExpression("^(Approved|Rejected)$", ErrorMessage = "Decision must be 'Approved' or 'Rejected'.")]
        public string Decision { get; set; } = "Approved";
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

    public class dtoProgressView
    {
        public int ProgressId { get; set; }
        public int MemberId { get; set; }
        public string MemberName { get; set; } = string.Empty;
        public string ModuleName { get; set; } = string.Empty;
        public string TopicName { get; set; } = string.Empty;
        public decimal TargetHours { get; set; }
        public decimal HoursSpent { get; set; }
        public string Status { get; set; } = string.Empty;
        public string JrReconcile { get; set; } = string.Empty;
        public string SrReconcile { get; set; } = string.Empty;
    }

    public class dtoPagedResult<T>
    {
        public long TotalCount { get; set; }
        public int Page { get; set; }
        public int PageSize { get; set; }
        public int TotalPages { get; set; }
        public List<T> Items { get; set; } = new();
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

    public class dtoDiscussionView
    {
        public int DiscussionId { get; set; }
        public int? ParentId { get; set; }
        public string BatchName { get; set; } = string.Empty;
        public string? TopicName { get; set; }
        public string AuthorName { get; set; } = string.Empty;
        public string AuthorRole { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
    }
}
