// Module Name: TrainingDtos.cs
// Purpose: Data Transfer Objects (DTOs) following the company 'dto*' naming convention.
// Description: Encapsulates all validated input and read-model contracts exchanged between
//              the terminal presentation layer (Program), CL Controllers, and BL classes.
// Author: Milan Bhadarka

using System;
using System.ComponentModel.DataAnnotations;

namespace TrainingTrackerCSharpDemo.Models.DTO
{
    /// <summary>
    /// DTO representing active authenticated caller session in the application.
    /// </summary>
    public class dtoUserSession
    {
        /// <summary>
        /// Gets or sets authenticated member ID.
        /// </summary>
        public int MemberId { get; set; }

        /// <summary>
        /// Gets or sets member full name.
        /// </summary>
        public string MemberName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets member login email.
        /// </summary>
        public string Email { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets assigned security role name (Admin, Reconciler, Trainee).
        /// </summary>
        public string RoleName { get; set; } = string.Empty;      

        /// <summary>
        /// Gets or sets assigned batch ID if applicable(for Trainee).
        /// </summary>
        public int? BatchId { get; set; }
    }

    /// <summary>
    /// DTO for authenticating an existing member.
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
        /// Gets or sets plain password submitted by user.
        /// </summary>
        [Required(ErrorMessage = "Password is required.")]
        public string Password { get; set; } = string.Empty;
    }

    /// <summary>
    /// DTO for registering a new member account.
    /// </summary>
    public class dtoRegisterMember
    {
        /// <summary>
        /// Gets or sets full name of member.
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
        /// Gets or sets raw password (hashed via PBKDF2 in Presave before storage).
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
        /// Gets or sets optional batch ID assignment.
        /// </summary>
        public int? BatchId { get; set; }

        /// <summary>
        /// Gets or sets optional contact phone number.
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
        /// Gets or sets batch ID (0 for insert, &gt; 0 for update).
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
        public DateTime StartDate { get; set; }

        /// <summary>
        /// Gets or sets optional end date.
        /// </summary>
        public DateTime? EndDate { get; set; }
    }

    /// <summary>
    /// DTO for assigning a syllabus module to a batch in 'batch_modules'.
    /// </summary>
    public class dtoAssignBatchModule
    {
        /// <summary>
        /// Gets or sets target batch ID.
        /// </summary>
        [Range(1, int.MaxValue, ErrorMessage = "Valid BatchId is required.")]
        public int BatchId { get; set; }

        /// <summary>
        /// Gets or sets module ID to assign.
        /// </summary>
        [Range(1, int.MaxValue, ErrorMessage = "Valid ModuleId is required.")]
        public int ModuleId { get; set; }
    }

    /// <summary>
    /// DTO for creating a syllabus module.
    /// </summary>
    public class dtoModule
    {
        /// <summary>
        /// Gets or sets module ID (0 for create).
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
        /// Gets or sets estimated target hours (&gt; 0).
        /// </summary>
        [Range(0.5, 200, ErrorMessage = "Target hours must be between 0.5 and 200.")]
        public decimal TargetHours { get; set; } = 2.0m;
    }

    /// <summary>
    /// DTO for trainee updating hours spent and completion status on a topic.
    /// </summary>
    public class dtoProgressUpdate
    {
        /// <summary>
        /// Gets or sets progress record ID.
        /// </summary>
        [Range(1, int.MaxValue, ErrorMessage = "Valid ProgressId is required.")]
        public int ProgressId { get; set; }

        /// <summary>
        /// Gets or sets hours spent by trainee.
        /// </summary>
        [Range(0, 500, ErrorMessage = "Hours spent cannot be negative.")]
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
    /// DTO for Junior or Senior Reconciler reviewing a completed progress record.
    /// </summary>
    public class dtoReconcileProgress
    {
        /// <summary>
        /// Gets or sets progress record ID.
        /// </summary>
        [Range(1, int.MaxValue, ErrorMessage = "Valid ProgressId is required.")]
        public int ProgressId { get; set; }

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
    /// DTO for posting a doubt question or reply inside batch discussions.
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
        /// Gets or sets optional parent discussion ID when replying to an existing thread.
        /// </summary>
        public int? ParentId { get; set; }

        /// <summary>
        /// Gets or sets question or reply text.
        /// </summary>
        [Required(ErrorMessage = "Message cannot be empty.")]
        [StringLength(2000, MinimumLength = 2, ErrorMessage = "Message must be between 2 and 2000 characters.")]
        public string Message { get; set; } = string.Empty;
    }

    /// <summary>
    /// Read DTO representing a trainee's joined progress row for terminal display.
    /// </summary>
    public class dtoProgressView
    {
        /// <summary>
        /// Gets or sets progress ID.
        /// </summary>
        public int ProgressId { get; set; }

        /// <summary>
        /// Gets or sets trainee member name.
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
        /// Gets or sets logged hours spent.
        /// </summary>
        public decimal HoursSpent { get; set; }

        /// <summary>
        /// Gets or sets completion status.
        /// </summary>
        public string Status { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets Junior reconcile state.
        /// </summary>
        public string JrReconcile { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets Senior reconcile state.
        /// </summary>
        public string SrReconcile { get; set; } = string.Empty;
    }

    /// <summary>
    /// Read DTO representing 2-dimensional GROUP BY completion statistics per Member or Module.
    /// </summary>
    public class dtoDashboardSummary
    {
        /// <summary>
        /// Gets or sets grouping key label (Member Name or Module Name).
        /// </summary>
        public string GroupLabel { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets secondary dimension (Batch or Member Name).
        /// </summary>
        public string SecondaryLabel { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets total topics assigned.
        /// </summary>
        public int TotalTopics { get; set; }

        /// <summary>
        /// Gets or sets topics marked 'Completed'.
        /// </summary>
        public int CompletedTopics { get; set; }

        /// <summary>
        /// Gets or sets topics fully approved by Senior Reconciler.
        /// </summary>
        public int SrApprovedTopics { get; set; }

        /// <summary>
        /// Gets or sets total hours logged.
        /// </summary>
        public decimal TotalHoursSpent { get; set; }

        /// <summary>
        /// Gets or sets total target hours.
        /// </summary>
        public decimal TotalTargetHours { get; set; }

        /// <summary>
        /// Gets or sets completion percentage (0 to 100).
        /// </summary>
        public decimal CompletionPercent { get; set; }
    }

    /// <summary>
    /// Read DTO representing a joined discussion message for terminal rendering.
    /// </summary>
    public class dtoDiscussionView
    {
        /// <summary>
        /// Gets or sets discussion ID.
        /// </summary>
        public int DiscussionId { get; set; }

        /// <summary>
        /// Gets or sets optional parent discussion ID.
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
        /// Gets or sets author security role name.
        /// </summary>
        public string AuthorRole { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets discussion message body.
        /// </summary>
        public string Message { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets creation timestamp.
        /// </summary>
        public DateTime CreatedAt { get; set; }
    }
}
