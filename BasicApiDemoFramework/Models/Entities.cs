// Module Name: Entities.cs
// Purpose: Entity model definitions for Training & Reconcile Tracker database tables.
// Description: Defines POCO entity classes mapped to MySQL tables via ServiceStack.OrmLite attributes
//              including roles, batches, members, modules, topics, and progress records.
// Author: Milan Bhadarka

using System;
using ServiceStack.DataAnnotations;

namespace BasicApiDemoFramework.Models
{
    /// <summary>
    /// Represents a security role assigned to system members.
    /// </summary>
    [Alias("roles")]
    public class Role
    {
        /// <summary>
        /// Gets or sets the primary key role identifier.
        /// </summary>
        [AutoIncrement]
        [PrimaryKey]
        [Alias("role_id")]
        public int RoleId { get; set; }

        /// <summary>
        /// Gets or sets the name of the role (e.g. Admin, Reconciler, Trainee).
        /// </summary>
        [Required]
        [Alias("role_name")]
        public string RoleName { get; set; } = string.Empty;
    }

    /// <summary>
    /// Represents a training batch entity containing multiple trainees and modules.
    /// </summary>
    [Alias("batches")]
    public class Batch
    {
        /// <summary>
        /// Gets or sets the primary key batch identifier.
        /// </summary>
        [AutoIncrement]
        [PrimaryKey]
        [Alias("batch_id")]
        public int BatchId { get; set; }

        /// <summary>
        /// Gets or sets the display name or code of the batch.
        /// </summary>
        [Required]
        [Alias("batch_name")]
        public string BatchName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the official start date of the batch.
        /// </summary>
        [Required]
        [Alias("start_date")]
        public DateTime StartDate { get; set; }

        /// <summary>
        /// Gets or sets the expected or actual end date of the batch.
        /// </summary>
        [Alias("end_date")]
        public DateTime? EndDate { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the batch is actively running.
        /// </summary>
        [Alias("is_active")]
        public bool IsActive { get; set; } = true;

        /// <summary>
        /// Gets or sets the record creation timestamp.
        /// </summary>
        [Alias("created_at")]
        public DateTime? CreatedAt { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Gets or sets the record modification timestamp.
        /// </summary>
        [Alias("updated_at")]
        public DateTime? UpdatedAt { get; set; } = DateTime.UtcNow;
    }

    /// <summary>
    /// Represents a user or trainee member within the training tracking system.
    /// </summary>
    [Alias("members")]
    public class Member
    {
        /// <summary>
        /// Gets or sets the primary key member identifier.
        /// </summary>
        [AutoIncrement]
        [PrimaryKey]
        [Alias("member_id")]
        public int MemberId { get; set; }

        /// <summary>
        /// Gets or sets the full name of the member.
        /// </summary>
        [Required]
        [Alias("member_name")]
        public string MemberName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the unique email address used for login.
        /// </summary>
        [Required]
        [Unique]
        [Alias("email")]
        public string Email { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the password hash or credential token.
        /// </summary>
        [Required]
        [Alias("password")]
        public string Password { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the foreign key referencing the assigned batch.
        /// </summary>
        [Alias("batch_id")]
        public int? BatchId { get; set; }

        /// <summary>
        /// Gets or sets the foreign key referencing the security role.
        /// </summary>
        [Required]
        [Alias("role_id")]
        public int RoleId { get; set; }

        /// <summary>
        /// Gets or sets the contact phone number.
        /// </summary>
        [Alias("phone_no")]
        public string? PhoneNo { get; set; }

        /// <summary>
        /// Gets or sets the record creation timestamp.
        /// </summary>
        [Alias("created_at")]
        public DateTime? CreatedAt { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Gets or sets the record modification timestamp.
        /// </summary>
        [Alias("updated_at")]
        public DateTime? UpdatedAt { get; set; } = DateTime.UtcNow;
    }

    /// <summary>
    /// Represents a high-level syllabus module containing multiple topics.
    /// </summary>
    [Alias("modules")]
    public class Module
    {
        /// <summary>
        /// Gets or sets the primary key module identifier.
        /// </summary>
        [AutoIncrement]
        [PrimaryKey]
        [Alias("module_id")]
        public int ModuleId { get; set; }

        /// <summary>
        /// Gets or sets the module title.
        /// </summary>
        [Required]
        [Alias("module_name")]
        public string ModuleName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the detailed description of module objectives.
        /// </summary>
        [Alias("description")]
        public string? Description { get; set; }

        /// <summary>
        /// Gets or sets the record creation timestamp.
        /// </summary>
        [Alias("created_at")]
        public DateTime? CreatedAt { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Gets or sets the record modification timestamp.
        /// </summary>
        [Alias("updated_at")]
        public DateTime? UpdatedAt { get; set; } = DateTime.UtcNow;
    }

    /// <summary>
    /// Represents a specific learning topic within a module.
    /// </summary>
    [Alias("topics")]
    public class Topic
    {
        /// <summary>
        /// Gets or sets the primary key topic identifier.
        /// </summary>
        [AutoIncrement]
        [PrimaryKey]
        [Alias("topic_id")]
        public int TopicId { get; set; }

        /// <summary>
        /// Gets or sets the foreign key referencing parent module.
        /// </summary>
        [Required]
        [Alias("module_id")]
        public int ModuleId { get; set; }

        /// <summary>
        /// Gets or sets the title of the learning topic.
        /// </summary>
        [Required]
        [Alias("topic_name")]
        public string TopicName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the target estimated hours needed to master this topic.
        /// </summary>
        [Alias("target_hours")]
        public decimal? TargetHours { get; set; }

        /// <summary>
        /// Gets or sets the record creation timestamp.
        /// </summary>
        [Alias("created_at")]
        public DateTime? CreatedAt { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Gets or sets the record modification timestamp.
        /// </summary>
        [Alias("updated_at")]
        public DateTime? UpdatedAt { get; set; } = DateTime.UtcNow;
    }

    /// <summary>
    /// Represents a trainee's progress and reconciliation status on a specific topic.
    /// </summary>
    [Alias("progress")]
    public class Progress
    {
        /// <summary>
        /// Gets or sets the primary key progress identifier.
        /// </summary>
        [AutoIncrement]
        [PrimaryKey]
        [Alias("progress_id")]
        public int ProgressId { get; set; }

        /// <summary>
        /// Gets or sets the foreign key referencing the trainee member.
        /// </summary>
        [Required]
        [Alias("member_id")]
        public int MemberId { get; set; }

        /// <summary>
        /// Gets or sets the foreign key referencing the topic.
        /// </summary>
        [Required]
        [Alias("topic_id")]
        public int TopicId { get; set; }

        /// <summary>
        /// Gets or sets actual hours logged by the trainee.
        /// </summary>
        [Alias("hours_spent")]
        public decimal? HoursSpent { get; set; }

        /// <summary>
        /// Gets or sets current completion status ('Not Started', 'In Progress', 'Completed').
        /// </summary>
        [Alias("status")]
        public string? Status { get; set; } = "Not Started";

        /// <summary>
        /// Gets or sets the date when the trainee finished the topic.
        /// </summary>
        [Alias("completed_on")]
        public DateTime? CompletedOn { get; set; }

        /// <summary>
        /// Gets or sets Junior Reconciler review decision ('Pending', 'Approved', 'Rejected').
        /// </summary>
        [Alias("jr_reconcile")]
        public string? JrReconcile { get; set; } = "Pending";

        /// <summary>
        /// Gets or sets Senior Reconciler review decision ('Pending', 'Approved', 'Rejected').
        /// </summary>
        [Alias("sr_reconcile")]
        public string? SrReconcile { get; set; } = "Pending";

        /// <summary>
        /// Gets or sets the record creation timestamp.
        /// </summary>
        [Alias("created_at")]
        public DateTime? CreatedAt { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Gets or sets the record modification timestamp.
        /// </summary>
        [Alias("updated_at")]
        public DateTime? UpdatedAt { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Gets or sets the member ID of the Junior Reconciler who reviewed this item.
        /// </summary>
        [Alias("jr_reconciler_id")]
        public int? JrReconcilerId { get; set; }

        /// <summary>
        /// Gets or sets the timestamp of Junior Reconciler review.
        /// </summary>
        [Alias("jr_approved_on")]
        public DateTime? JrApprovedOn { get; set; }

        /// <summary>
        /// Gets or sets the member ID of the Senior Reconciler who reviewed this item.
        /// </summary>
        [Alias("sr_reconciler_id")]
        public int? SrReconcilerId { get; set; }

        /// <summary>
        /// Gets or sets the timestamp of Senior Reconciler review.
        /// </summary>
        [Alias("sr_approved_on")]
        public DateTime? SrApprovedOn { get; set; }
    }
}
