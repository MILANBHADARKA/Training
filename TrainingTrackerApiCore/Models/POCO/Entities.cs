// Module Name: Entities.cs
// Purpose: POCO entities mapped 1-to-1 to the audited TrainingTracker MySQL schema.
// Description: Defines Role, Batch, BatchModule, Member, Module, Topic, Progress, and Discussion POCOs.
// Author: Milan Bhadarka

using ServiceStack.DataAnnotations;

namespace TrainingTrackerApiCore.Models.POCO
{
    /// <summary>
    /// POCO mapped to the 'roles' table.
    /// </summary>
    [Alias("roles")]
    public class Role
    {
        [AutoIncrement]
        [PrimaryKey]
        [Alias("role_id")]
        public int RoleId { get; set; }

        [Required]
        [Alias("role_name")]
        public string RoleName { get; set; } = string.Empty;

        [Alias("is_active")]
        public bool IsActive { get; set; } = true;
    }

    /// <summary>
    /// POCO mapped to the 'batches' table.
    /// </summary>
    [Alias("batches")]
    public class Batch
    {
        [AutoIncrement]
        [PrimaryKey]
        [Alias("batch_id")]
        public int BatchId { get; set; }

        [Required]
        [Alias("batch_name")]
        public string BatchName { get; set; } = string.Empty;

        [Required]
        [Alias("start_date")]
        public DateTime StartDate { get; set; }

        [Alias("end_date")]
        public DateTime? EndDate { get; set; }

        [Alias("is_active")]
        public bool IsActive { get; set; } = true;

        [Alias("created_at")]
        public DateTime? CreatedAt { get; set; } = DateTime.UtcNow;

        [Alias("updated_at")]
        public DateTime? UpdatedAt { get; set; } = DateTime.UtcNow;
    }

    /// <summary>
    /// POCO mapped to the 'batch_modules' junction table.
    /// </summary>
    [Alias("batch_modules")]
    public class BatchModule
    {
        [AutoIncrement]
        [PrimaryKey]
        [Alias("batch_module_id")]
        public int BatchModuleId { get; set; }

        [Required]
        [Alias("batch_id")]
        public int BatchId { get; set; }

        [Required]
        [Alias("module_id")]
        public int ModuleId { get; set; }

        [Alias("assigned_at")]
        public DateTime? AssignedAt { get; set; } = DateTime.UtcNow;
    }

    /// <summary>
    /// POCO mapped to the 'members' table.
    /// </summary>
    [Alias("members")]
    public class Member
    {
        [AutoIncrement]
        [PrimaryKey]
        [Alias("member_id")]
        public int MemberId { get; set; }

        [Required]
        [Alias("member_name")]
        public string MemberName { get; set; } = string.Empty;

        [Required]
        [Alias("email")]
        public string Email { get; set; } = string.Empty;

        [Required]
        [Alias("password")]
        public string Password { get; set; } = string.Empty;

        [Alias("batch_id")]
        public int? BatchId { get; set; }

        [Required]
        [Alias("role_id")]
        public int RoleId { get; set; }

        [Alias("phone_no")]
        public string? PhoneNo { get; set; }

        [Alias("is_active")]
        public bool IsActive { get; set; } = true;

        [Alias("created_at")]
        public DateTime? CreatedAt { get; set; } = DateTime.UtcNow;

        [Alias("updated_at")]
        public DateTime? UpdatedAt { get; set; } = DateTime.UtcNow;
    }

    /// <summary>
    /// POCO mapped to the 'modules' table.
    /// </summary>
    [Alias("modules")]
    public class Module
    {
        [AutoIncrement]
        [PrimaryKey]
        [Alias("module_id")]
        public int ModuleId { get; set; }

        [Required]
        [Alias("module_name")]
        public string ModuleName { get; set; } = string.Empty;

        [Alias("description")]
        public string? Description { get; set; }

        [Alias("is_active")]
        public bool IsActive { get; set; } = true;

        [Alias("created_at")]
        public DateTime? CreatedAt { get; set; } = DateTime.UtcNow;

        [Alias("updated_at")]
        public DateTime? UpdatedAt { get; set; } = DateTime.UtcNow;
    }

    /// <summary>
    /// POCO mapped to the 'topics' table.
    /// </summary>
    [Alias("topics")]
    public class Topic
    {
        [AutoIncrement]
        [PrimaryKey]
        [Alias("topic_id")]
        public int TopicId { get; set; }

        [Required]
        [Alias("module_id")]
        public int ModuleId { get; set; }

        [Required]
        [Alias("topic_name")]
        public string TopicName { get; set; } = string.Empty;

        [Alias("target_hours")]
        public decimal TargetHours { get; set; } = 1.00m;

        [Alias("is_active")]
        public bool IsActive { get; set; } = true;

        [Alias("created_at")]
        public DateTime? CreatedAt { get; set; } = DateTime.UtcNow;

        [Alias("updated_at")]
        public DateTime? UpdatedAt { get; set; } = DateTime.UtcNow;
    }

    /// <summary>
    /// POCO mapped to the 'progress' table.
    /// </summary>
    [Alias("progress")]
    public class Progress
    {
        [AutoIncrement]
        [PrimaryKey]
        [Alias("progress_id")]
        public int ProgressId { get; set; }

        [Required]
        [Alias("member_id")]
        public int MemberId { get; set; }

        [Required]
        [Alias("topic_id")]
        public int TopicId { get; set; }

        [Alias("hours_spent")]
        public decimal HoursSpent { get; set; }

        [Alias("status")]
        public string Status { get; set; } = "Not Started";

        [Alias("completed_on")]
        public DateTime? CompletedOn { get; set; }

        [Alias("jr_reconcile")]
        public string JrReconcile { get; set; } = "Pending";

        [Alias("sr_reconcile")]
        public string SrReconcile { get; set; } = "Pending";

        [Alias("jr_reconciler_id")]
        public int? JrReconcilerId { get; set; }

        [Alias("jr_approved_on")]
        public DateTime? JrApprovedOn { get; set; }

        [Alias("jr_remarks")]
        public string? JrRemarks { get; set; }

        [Alias("sr_reconciler_id")]
        public int? SrReconcilerId { get; set; }

        [Alias("sr_approved_on")]
        public DateTime? SrApprovedOn { get; set; }

        [Alias("sr_remarks")]
        public string? SrRemarks { get; set; }

        [Alias("is_active")]
        public bool IsActive { get; set; } = true;

        [Alias("created_at")]
        public DateTime? CreatedAt { get; set; } = DateTime.UtcNow;

        [Alias("updated_at")]
        public DateTime? UpdatedAt { get; set; } = DateTime.UtcNow;
    }

    /// <summary>
    /// POCO mapped to the 'discussions' table.
    /// </summary>
    [Alias("discussions")]
    public class Discussion
    {
        [AutoIncrement]
        [PrimaryKey]
        [Alias("discussion_id")]
        public int DiscussionId { get; set; }

        [Required]
        [Alias("batch_id")]
        public int BatchId { get; set; }

        [Alias("topic_id")]
        public int? TopicId { get; set; }

        [Required]
        [Alias("member_id")]
        public int MemberId { get; set; }

        [Alias("parent_id")]
        public int? ParentId { get; set; }

        [Required]
        [Alias("message")]
        public string Message { get; set; } = string.Empty;

        [Alias("is_active")]
        public bool IsActive { get; set; } = true;

        [Alias("created_at")]
        public DateTime? CreatedAt { get; set; } = DateTime.UtcNow;

        [Alias("updated_at")]
        public DateTime? UpdatedAt { get; set; } = DateTime.UtcNow;
    }

    /// <summary>
    /// POCO mapped to the 'refresh_tokens' table (stores SHA-256 hash only, never raw token).
    /// </summary>
    [Alias("refresh_tokens")]
    public class RefreshToken
    {
        [AutoIncrement]
        [PrimaryKey]
        [Alias("refresh_token_id")]
        public int RefreshTokenId { get; set; }

        [Required]
        [Alias("member_id")]
        public int MemberId { get; set; }

        [Required]
        [Alias("token_hash")]
        public string TokenHash { get; set; } = string.Empty;

        [Required]
        [Alias("expires_at")]
        public DateTime ExpiresAt { get; set; }

        [Alias("created_at")]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        [Alias("revoked_at")]
        public DateTime? RevokedAt { get; set; }

        [Alias("replaced_by_token_hash")]
        public string? ReplacedByTokenHash { get; set; }
    }
}
