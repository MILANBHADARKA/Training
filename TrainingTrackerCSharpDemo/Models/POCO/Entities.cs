// Module Name: Entities.cs
// Purpose: POCO (Plain Old CLR Object) entity definitions mapping 1-to-1 to MySQL tables.
// Description: Mirrors the production-audited TrainingTracker schema including Role, Batch,
//              BatchModule, Member, Module, Topic, Progress, and Discussion entities.
// Author: Milan Bhadarka

using System;
using ServiceStack.DataAnnotations;

namespace TrainingTrackerCSharpDemo.Models.POCO
{
    /// <summary>
    /// POCO mapped to the 'roles' table.
    /// </summary>
    [Alias("roles")]
    public class Role
    {
        /// <summary>
        /// Gets or sets primary key role ID.
        /// </summary>
        [AutoIncrement]
        [PrimaryKey]
        [Alias("role_id")]
        public int RoleId { get; set; }

        /// <summary>
        /// Gets or sets unique security role name (Admin, Reconciler, Trainee).
        /// </summary>
        [Required]
        [Alias("role_name")]
        public string RoleName { get; set; } = string.Empty;
    }

    /// <summary>
    /// POCO mapped to the 'batches' table.
    /// </summary>
    [Alias("batches")]
    public class Batch
    {
        /// <summary>
        /// Gets or sets primary key batch ID.
        /// </summary>
        [AutoIncrement]
        [PrimaryKey]
        [Alias("batch_id")]
        public int BatchId { get; set; }

        /// <summary>
        /// Gets or sets unique display name of the training batch.
        /// </summary>
        [Required]
        [Alias("batch_name")]
        public string BatchName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets official start date of the batch.
        /// </summary>
        [Required]
        [Alias("start_date")]
        public DateTime StartDate { get; set; }

        /// <summary>
        /// Gets or sets optional end date of the batch.
        /// </summary>
        [Alias("end_date")]
        public DateTime? EndDate { get; set; }

        /// <summary>
        /// Gets or sets soft-delete active status flag.
        /// </summary>
        [Alias("is_active")]
        public bool IsActive { get; set; } = true;

        /// <summary>
        /// Gets or sets UTC creation timestamp.
        /// </summary>
        [Alias("created_at")]
        public DateTime? CreatedAt { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Gets or sets UTC last modification timestamp.
        /// </summary>
        [Alias("updated_at")]
        public DateTime? UpdatedAt { get; set; } = DateTime.UtcNow;
    }

    /// <summary>
    /// POCO mapped to the 'batch_modules' junction table linking batches and syllabus modules.
    /// </summary>
    [Alias("batch_modules")]
    public class BatchModule
    {
        /// <summary>
        /// Gets or sets primary key mapping identifier.
        /// </summary>
        [AutoIncrement]
        [PrimaryKey]
        [Alias("batch_module_id")]
        public int BatchModuleId { get; set; }

        /// <summary>
        /// Gets or sets assigned batch ID.
        /// </summary>
        [Required]
        [Alias("batch_id")]
        public int BatchId { get; set; }

        /// <summary>
        /// Gets or sets assigned module ID.
        /// </summary>
        [Required]
        [Alias("module_id")]
        public int ModuleId { get; set; }

        /// <summary>
        /// Gets or sets assignment timestamp.
        /// </summary>
        [Alias("assigned_at")]
        public DateTime? AssignedAt { get; set; } = DateTime.UtcNow;
    }

    /// <summary>
    /// POCO mapped to the 'members' table.
    /// </summary>
    [Alias("members")]
    public class Member
    {
        /// <summary>
        /// Gets or sets primary key member ID.
        /// </summary>
        [AutoIncrement]
        [PrimaryKey]
        [Alias("member_id")]
        public int MemberId { get; set; }

        /// <summary>
        /// Gets or sets member full name.
        /// </summary>
        [Required]
        [Alias("member_name")]
        public string MemberName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets unique login email address.
        /// </summary>
        [Required]
        [Alias("email")]
        public string Email { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets salted PBKDF2 password hash string.
        /// </summary>
        [Required]
        [Alias("password")]
        public string Password { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets assigned batch ID (nullable for Admins/Reconcilers).
        /// </summary>
        [Alias("batch_id")]
        public int? BatchId { get; set; }

        /// <summary>
        /// Gets or sets foreign key role ID.
        /// </summary>
        [Required]
        [Alias("role_id")]
        public int RoleId { get; set; }

        /// <summary>
        /// Gets or sets contact phone number (up to 20 chars).
        /// </summary>
        [Alias("phone_no")]
        public string? PhoneNo { get; set; }

        /// <summary>
        /// Gets or sets soft-delete active flag.
        /// </summary>
        [Alias("is_active")]
        public bool IsActive { get; set; } = true;

        /// <summary>
        /// Gets or sets creation timestamp.
        /// </summary>
        [Alias("created_at")]
        public DateTime? CreatedAt { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Gets or sets modification timestamp.
        /// </summary>
        [Alias("updated_at")]
        public DateTime? UpdatedAt { get; set; } = DateTime.UtcNow;
    }

    /// <summary>
    /// POCO mapped to the 'modules' table.
    /// </summary>
    [Alias("modules")]
    public class Module
    {
        /// <summary>
        /// Gets or sets primary key module ID.
        /// </summary>
        [AutoIncrement]
        [PrimaryKey]
        [Alias("module_id")]
        public int ModuleId { get; set; }

        /// <summary>
        /// Gets or sets unique module title.
        /// </summary>
        [Required]
        [Alias("module_name")]
        public string ModuleName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets optional module summary.
        /// </summary>
        [Alias("description")]
        public string? Description { get; set; }

        /// <summary>
        /// Gets or sets soft-delete active flag.
        /// </summary>
        [Alias("is_active")]
        public bool IsActive { get; set; } = true;

        /// <summary>
        /// Gets or sets creation timestamp.
        /// </summary>
        [Alias("created_at")]
        public DateTime? CreatedAt { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Gets or sets modification timestamp.
        /// </summary>
        [Alias("updated_at")]
        public DateTime? UpdatedAt { get; set; } = DateTime.UtcNow;
    }

    /// <summary>
    /// POCO mapped to the 'topics' table.
    /// </summary>
    [Alias("topics")]
    public class Topic
    {
        /// <summary>
        /// Gets or sets primary key topic ID.
        /// </summary>
        [AutoIncrement]
        [PrimaryKey]
        [Alias("topic_id")]
        public int TopicId { get; set; }

        /// <summary>
        /// Gets or sets foreign key parent module ID.
        /// </summary>
        [Required]
        [Alias("module_id")]
        public int ModuleId { get; set; }

        /// <summary>
        /// Gets or sets topic name (unique per module).
        /// </summary>
        [Required]
        [Alias("topic_name")]
        public string TopicName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets target training hours required (&gt; 0).
        /// </summary>
        [Alias("target_hours")]
        public decimal TargetHours { get; set; } = 1.00m;

        /// <summary>
        /// Gets or sets soft-delete active flag.
        /// </summary>
        [Alias("is_active")]
        public bool IsActive { get; set; } = true;

        /// <summary>
        /// Gets or sets creation timestamp.
        /// </summary>
        [Alias("created_at")]
        public DateTime? CreatedAt { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Gets or sets modification timestamp.
        /// </summary>
        [Alias("updated_at")]
        public DateTime? UpdatedAt { get; set; } = DateTime.UtcNow;
    }

    /// <summary>
    /// POCO mapped to the 'progress' table tracking trainee hours and Jr/Sr reconciliation states.
    /// </summary>
    [Alias("progress")]
    public class Progress
    {
        /// <summary>
        /// Gets or sets primary key progress ID.
        /// </summary>
        [AutoIncrement]
        [PrimaryKey]
        [Alias("progress_id")]
        public int ProgressId { get; set; }

        /// <summary>
        /// Gets or sets trainee member ID.
        /// </summary>
        [Required]
        [Alias("member_id")]
        public int MemberId { get; set; }

        /// <summary>
        /// Gets or sets topic ID.
        /// </summary>
        [Required]
        [Alias("topic_id")]
        public int TopicId { get; set; }

        /// <summary>
        /// Gets or sets hours logged by trainee.
        /// </summary>
        [Alias("hours_spent")]
        public decimal HoursSpent { get; set; }

        /// <summary>
        /// Gets or sets completion status ('Not Started', 'In Progress', 'Completed').
        /// </summary>
        [Alias("status")]
        public string Status { get; set; } = "Not Started";

        /// <summary>
        /// Gets or sets completion date stamped when status reaches 'Completed'.
        /// </summary>
        [Alias("completed_on")]
        public DateTime? CompletedOn { get; set; }

        /// <summary>
        /// Gets or sets Junior reconciler review decision ('Pending', 'Approved', 'Rejected').
        /// </summary>
        [Alias("jr_reconcile")]
        public string JrReconcile { get; set; } = "Pending";

        /// <summary>
        /// Gets or sets Senior reconciler review decision ('Pending', 'Approved', 'Rejected').
        /// </summary>
        [Alias("sr_reconcile")]
        public string SrReconcile { get; set; } = "Pending";

        /// <summary>
        /// Gets or sets Junior reconciler member ID.
        /// </summary>
        [Alias("jr_reconciler_id")]
        public int? JrReconcilerId { get; set; }

        /// <summary>
        /// Gets or sets Junior reconciliation timestamp.
        /// </summary>
        [Alias("jr_approved_on")]
        public DateTime? JrApprovedOn { get; set; }

        /// <summary>
        /// Gets or sets Senior reconciler member ID.
        /// </summary>
        [Alias("sr_reconciler_id")]
        public int? SrReconcilerId { get; set; }

        /// <summary>
        /// Gets or sets Senior reconciliation timestamp.
        /// </summary>
        [Alias("sr_approved_on")]
        public DateTime? SrApprovedOn { get; set; }

        /// <summary>
        /// Gets or sets creation timestamp.
        /// </summary>
        [Alias("created_at")]
        public DateTime? CreatedAt { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Gets or sets modification timestamp.
        /// </summary>
        [Alias("updated_at")]
        public DateTime? UpdatedAt { get; set; } = DateTime.UtcNow;
    }

    /// <summary>
    /// POCO mapped to the 'discussions' table for batch/topic doubt threads and replies.
    /// </summary>
    [Alias("discussions")]
    public class Discussion
    {
        /// <summary>
        /// Gets or sets primary key discussion ID.
        /// </summary>
        [AutoIncrement]
        [PrimaryKey]
        [Alias("discussion_id")]
        public int DiscussionId { get; set; }

        /// <summary>
        /// Gets or sets batch ID where the question/discussion belongs.
        /// </summary>
        [Required]
        [Alias("batch_id")]
        public int BatchId { get; set; }

        /// <summary>
        /// Gets or sets optional topic ID associated with the doubt.
        /// </summary>
        [Alias("topic_id")]
        public int? TopicId { get; set; }

        /// <summary>
        /// Gets or sets author member ID.
        /// </summary>
        [Required]
        [Alias("member_id")]
        public int MemberId { get; set; }

        /// <summary>
        /// Gets or sets optional parent discussion ID for threaded replies.
        /// </summary>
        [Alias("parent_id")]
        public int? ParentId { get; set; }

        /// <summary>
        /// Gets or sets discussion question or reply text.
        /// </summary>
        [Required]
        [Alias("message")]
        public string Message { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets soft-delete active flag.
        /// </summary>
        [Alias("is_active")]
        public bool IsActive { get; set; } = true;

        /// <summary>
        /// Gets or sets creation timestamp.
        /// </summary>
        [Alias("created_at")]
        public DateTime? CreatedAt { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Gets or sets last modification timestamp.
        /// </summary>
        [Alias("updated_at")]
        public DateTime? UpdatedAt { get; set; } = DateTime.UtcNow;
    }
}
