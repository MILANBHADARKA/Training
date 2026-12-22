// Module Name: AuditEvents.cs
// Purpose: Polymorphic DTO hierarchy demonstrating System.Text.Json polymorphism.
// Description: Uses [JsonPolymorphic] and [JsonDerivedType] discriminator attributes to serialize
//              mixed training events into strongly typed JSON payloads.
// Author: Milan Bhadarka

using System.Text.Json.Serialization;

namespace TrainingTrackerApiCore.Models.DTO
{
    /// <summary>
    /// Base abstract event demonstrating System.Text.Json polymorphic serialization.
    /// </summary>
    [JsonPolymorphic(TypeDiscriminatorPropertyName = "$eventType")]
    [JsonDerivedType(typeof(ProgressLoggedEvent), "progress_logged")]
    [JsonDerivedType(typeof(ReconcileDecisionEvent), "reconcile_decision")]
    public abstract class dtoAuditEvent
    {
        /// <summary>
        /// Gets or sets UTC timestamp of the event.
        /// </summary>
        public DateTime OccurredAtUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Gets or sets member ID performing the action.
        /// </summary>
        public int ActorMemberId { get; set; }
    }

    /// <summary>
    /// Derived event emitted when a trainee updates topic progress.
    /// </summary>
    public class ProgressLoggedEvent : dtoAuditEvent
    {
        public int ProgressId { get; set; }
        public decimal HoursSpent { get; set; }
        public string NewStatus { get; set; } = string.Empty;
    }

    /// <summary>
    /// Derived event emitted when a Reconciler approves or rejects a stage.
    /// </summary>
    public class ReconcileDecisionEvent : dtoAuditEvent
    {
        public int ProgressId { get; set; }
        public string Tier { get; set; } = string.Empty;
        public string Decision { get; set; } = string.Empty;
    }
}
