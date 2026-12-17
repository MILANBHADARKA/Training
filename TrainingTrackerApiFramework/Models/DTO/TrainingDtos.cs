// Module Name: TrainingDtos.cs
// Purpose: External API request/response Data Transfer Objects following 'dto*' convention.
// Description: Separates REST API contracts from internal MySQL POCOs and adds DevExtreme
//              server-side paging DTOs, V2 API contracts, and dashboard analytics projections.
// Author: Milan Bhadarka

using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace TrainingTrackerApiFramework.Models.DTO
{
    /// <summary>
    /// DTO for login credentials.
    /// </summary>
    public class dtoLogin
    {
        /// <summary>
        /// Gets or sets registered email address.
        /// </summary>
        [Required(ErrorMessage = "Email is required.")]
        [EmailAddress(ErrorMessage = "Invalid email format.")]
        public string Email { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets raw user password.
        /// </summary>
        [Required(ErrorMessage = "Password is required.")]
        public string Password { get; set; } = string.Empty;
    }

    /// <summary>
    /// DTO returned upon successful JWT authentication.
    /// </summary>
    public class dtoLoginResponse
    {
        /// <summary>
        /// Gets or sets signed JWT Bearer token.
        /// </summary>
        public string Token { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets token UTC expiration timestamp.
        /// </summary>
        public DateTime ExpiresAt { get; set; }

        /// <summary>
        /// Gets or sets member ID.
        /// </summary>
        public int MemberId { get; set; }

        /// <summary>
        /// Gets or sets member full name.
        /// </summary>
        public string MemberName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets login email.
        /// </summary>
        public string Email { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets role name.
        /// </summary>
        public string RoleName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets assigned batch ID if applicable.
        /// </summary>
        public int? BatchId { get; set; }
    }

    /// <summary>
    /// DTO for registering a new user account.
    /// </summary>
    public class dtoRegisterMember
    {
        /// <summary>
        /// Gets or sets full name.
        /// </summary>
        [Required(ErrorMessage = "Member name is required.")]
        [StringLength(100, MinimumLength = 2, ErrorMessage = "Member name must be between 2 and 100 characters.")]
        public string MemberName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets unique login email.
        /// </summary>
        [Required(ErrorMessage = "Email is required.")]
        [EmailAddress(ErrorMessage = "Invalid email format.")]
        public string Email { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets raw password (hashed with PBKDF2 in BLAuth.Presave).
        /// </summary>
        [Required(ErrorMessage = "Password is required.")]
        [MinLength(4, ErrorMessage = "Password must be at least 4 characters.")]
        public string Password { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets role ID (1 = Admin, 2 = Reconciler, 3 = Trainee).
        /// </summary>
        [Range(1, 3, ErrorMessage = "RoleId must be 1 (Admin), 2 (Reconciler), or 3 (Trainee).")]
        public int RoleId { get; set; } = 3;

        /// <summary>
        /// Gets or sets batch ID (required when RoleId == 3).
        /// </summary>
        public int? BatchId { get; set; }

        /// <summary>
        /// Gets or sets optional phone number.
        /// </summary>
        [StringLength(20, ErrorMessage = "Phone number cannot exceed 20 characters.")]
        public string? PhoneNo { get; set; }
    }

    /// <summary>
    /// DTO for creating or updating a training batch.
    /// </summary>
    public class dtoBatch
    {
        /// <summary>
        /// Gets or sets batch ID (0 on insert).
        /// </summary>
        public int BatchId { get; set; }

        /// <summary>
        /// Gets or sets unique batch name.
        /// </summary>
        [Required(ErrorMessage = "Batch name is required.")]
        [StringLength(100, MinimumLength = 3, ErrorMessage = "Batch name must be between 3 and 100 characters.")]
        public string BatchName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets start date.
        /// </summary>
        [Required(ErrorMessage = "Start date is required.")]
        public DateTime StartDate { get; set; }

        /// <summary>
        /// Gets or sets optional end date.
        /// </summary>
        public DateTime? EndDate { get; set; }
    }

    /// <summary>
    /// Enriched Batch response contract for API Version 2.0.
    /// </summary>
    public class dtoBatchV2
    {
        /// <summary>
        /// Gets or sets batch ID.
        /// </summary>
        public int BatchId { get; set; }

        /// <summary>
        /// Gets or sets batch display name.
        /// </summary>
        public string BatchName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets standardized batch code (V2 field).
        /// </summary>
        public string BatchCode { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets active trainee count (V2 field).
        /// </summary>
        public int TotalTrainees { get; set; }

        /// <summary>
        /// Gets or sets assigned module count (V2 field).
        /// </summary>
        public int AssignedModulesCount { get; set; }

        /// <summary>
        /// Gets or sets start date.
        /// </summary>
        public DateTime StartDate { get; set; }

        /// <summary>
        /// Gets or sets end date.
        /// </summary>
        public DateTime? EndDate { get; set; }

        /// <summary>
        /// Gets or sets status label (V2 field).
        /// </summary>
        public string StatusLabel { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets contract version marker.
        /// </summary>
        public string ApiVersion { get; set; } = "v2.0";
    }

    /// <summary>
    /// DTO for assigning a module to a batch in 'batch_modules'.
    /// </summary>
    public class dtoAssignBatchModule
    {
        /// <summary>
        /// Gets or sets target batch ID.
        /// </summary>
        [Range(1, int.MaxValue, ErrorMessage = "Valid BatchId is required.")]
        public int BatchId { get; set; }

        /// <summary>
        /// Gets or sets target module ID.
        /// </summary>
        [Range(1, int.MaxValue, ErrorMessage = "Valid ModuleId is required.")]
        public int ModuleId { get; set; }
    }

    /// <summary>
    /// DTO for creating or updating a syllabus module.
    /// </summary>
    public class dtoModule
    {
        /// <summary>
        /// Gets or sets module ID (0 on create).
        /// </summary>
        public int ModuleId { get; set; }

        /// <summary>
        /// Gets or sets unique module name.
        /// </summary>
        [Required(ErrorMessage = "Module name is required.")]
        [StringLength(100, MinimumLength = 3, ErrorMessage = "Module name must be between 3 and 100 characters.")]
        public string ModuleName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets optional description.
        /// </summary>
        [StringLength(255, ErrorMessage = "Description cannot exceed 255 characters.")]
        public string? Description { get; set; }
    }

    /// <summary>
    /// DTO for creating a learning topic inside a module.
    /// </summary>
    public class dtoTopic
    {
        /// <summary>
        /// Gets or sets parent module ID.
        /// </summary>
        [Range(1, int.MaxValue, ErrorMessage = "Valid ModuleId is required.")]
        public int ModuleId { get; set; }

        /// <summary>
        /// Gets or sets topic name.
        /// </summary>
        [Required(ErrorMessage = "Topic name is required.")]
        [StringLength(100, MinimumLength = 3, ErrorMessage = "Topic name must be between 3 and 100 characters.")]
        public string TopicName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets target hours (&gt; 0).
        /// </summary>
        [Range(0.5, 200, ErrorMessage = "Target hours must be between 0.5 and 200.")]
        public decimal TargetHours { get; set; } = 2.0m;
    }

    /// <summary>
    /// DTO for updating a trainee's hours spent and topic status.
    /// </summary>
    public class dtoProgressUpdate
    {
        /// <summary>
        /// Gets or sets hours spent.
        /// </summary>
        [Range(0, 500, ErrorMessage = "Hours spent must be between 0 and 500.")]
        public decimal HoursSpent { get; set; }

        /// <summary>
        /// Gets or sets status ('Not Started', 'In Progress', 'Completed').
        /// </summary>
        [Required(ErrorMessage = "Status is required.")]
        [RegularExpression("^(Not Started|In Progress|Completed)$",
            ErrorMessage = "Status must be 'Not Started', 'In Progress', or 'Completed'.")]
        public string Status { get; set; } = "In Progress";
    }

    /// <summary>
    /// DTO for Junior or Senior reconciliation actions.
    /// </summary>
    public class dtoReconcileProgress
    {
        /// <summary>
        /// Gets or sets reconciliation tier ('Junior' or 'Senior').
        /// </summary>
        [Required(ErrorMessage = "Tier is required.")]
        [RegularExpression("^(Junior|Senior)$", ErrorMessage = "Tier must be 'Junior' or 'Senior'.")]
        public string Tier { get; set; } = "Junior";

        /// <summary>
        /// Gets or sets decision ('Approved' or 'Rejected').
        /// </summary>
        [Required(ErrorMessage = "Decision is required.")]
        [RegularExpression("^(Approved|Rejected)$", ErrorMessage = "Decision must be 'Approved' or 'Rejected'.")]
        public string Decision { get; set; } = "Approved";
    }

    /// <summary>
    /// DTO for posting a new doubt question or threaded reply.
    /// </summary>
    public class dtoDiscussion
    {
        /// <summary>
        /// Gets or sets batch ID.
        /// </summary>
        [Range(1, int.MaxValue, ErrorMessage = "Valid BatchId is required.")]
        public int BatchId { get; set; }

        /// <summary>
        /// Gets or sets optional topic ID.
        /// </summary>
        public int? TopicId { get; set; }

        /// <summary>
        /// Gets or sets optional parent discussion ID for replies.
        /// </summary>
        public int? ParentId { get; set; }

        /// <summary>
        /// Gets or sets message body.
        /// </summary>
        [Required(ErrorMessage = "Message cannot be empty.")]
        [StringLength(2000, MinimumLength = 2, ErrorMessage = "Message must be between 2 and 2000 characters.")]
        public string Message { get; set; } = string.Empty;
    }

    /// <summary>
    /// Read DTO for joined progress rows returned to DevExtreme DataGrid.
    /// </summary>
    public class dtoProgressView
    {
        /// <summary>
        /// Gets or sets progress ID.
        /// </summary>
        public int ProgressId { get; set; }

        /// <summary>
        /// Gets or sets member ID.
        /// </summary>
        public int MemberId { get; set; }

        /// <summary>
        /// Gets or sets trainee full name.
        /// </summary>
        public string MemberName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets module name.
        /// </summary>
        public string ModuleName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets topic name.
        /// </summary>
        public string TopicName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets target hours.
        /// </summary>
        public decimal TargetHours { get; set; }

        /// <summary>
        /// Gets or sets hours spent.
        /// </summary>
        public decimal HoursSpent { get; set; }

        /// <summary>
        /// Gets or sets status.
        /// </summary>
        public string Status { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets Junior reconcile status.
        /// </summary>
        public string JrReconcile { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets Senior reconcile status.
        /// </summary>
        public string SrReconcile { get; set; } = string.Empty;
    }

    /// <summary>
    /// Generic server-side paged response wrapper compatible with DevExtreme DataGrid.
    /// </summary>
    /// <typeparam name="T">Item row type.</typeparam>
    public class dtoPagedResult<T>
    {
        /// <summary>
        /// Gets or sets total matching records across all pages.
        /// </summary>
        public long TotalCount { get; set; }

        /// <summary>
        /// Gets or sets current 1-based page number.
        /// </summary>
        public int Page { get; set; }

        /// <summary>
        /// Gets or sets page size limit.
        /// </summary>
        public int PageSize { get; set; }

        /// <summary>
        /// Gets or sets computed total page count.
        /// </summary>
        public int TotalPages { get; set; }

        /// <summary>
        /// Gets or sets current page slice of records.
        /// </summary>
        public List<T> Items { get; set; } = new List<T>();
    }

    /// <summary>
    /// Read DTO for 2D GROUP BY completion analytics per Member x Module.
    /// </summary>
    public class dtoDashboardSummary
    {
        /// <summary>
        /// Gets or sets member name.
        /// </summary>
        public string MemberName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets module name.
        /// </summary>
        public string ModuleName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets assigned topic count.
        /// </summary>
        public int TotalTopics { get; set; }

        /// <summary>
        /// Gets or sets completed topic count.
        /// </summary>
        public int CompletedTopics { get; set; }

        /// <summary>
        /// Gets or sets Senior-approved topic count.
        /// </summary>
        public int SrApprovedTopics { get; set; }

        /// <summary>
        /// Gets or sets total logged hours.
        /// </summary>
        public decimal TotalHoursSpent { get; set; }

        /// <summary>
        /// Gets or sets total target hours.
        /// </summary>
        public decimal TotalTargetHours { get; set; }

        /// <summary>
        /// Gets or sets completion percentage.
        /// </summary>
        public decimal CompletionPercent { get; set; }
    }

    /// <summary>
    /// Read DTO for discussion threads with author and topic metadata.
    /// </summary>
    public class dtoDiscussionView
    {
        /// <summary>
        /// Gets or sets discussion ID.
        /// </summary>
        public int DiscussionId { get; set; }

        /// <summary>
        /// Gets or sets optional parent ID for replies.
        /// </summary>
        public int? ParentId { get; set; }

        /// <summary>
        /// Gets or sets batch name.
        /// </summary>
        public string BatchName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets optional topic name.
        /// </summary>
        public string? TopicName { get; set; }

        /// <summary>
        /// Gets or sets author member name.
        /// </summary>
        public string AuthorName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets author role name.
        /// </summary>
        public string AuthorRole { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets message body.
        /// </summary>
        public string Message { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets UTC creation timestamp.
        /// </summary>
        public DateTime CreatedAt { get; set; }
    }
}
