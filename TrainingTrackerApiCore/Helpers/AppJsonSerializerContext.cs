// Module Name: AppJsonSerializerContext.cs
// Purpose: Compile-time System.Text.Json Source Generator context.
// Description: Eliminates runtime reflection for registered API models, boosting startup speed
//              and showcasing modern .NET 8 JSON Source Generation and polymorphism support.
// Author: Milan Bhadarka

using System.Text.Json.Serialization;
using TrainingTrackerApiCore.Models;
using TrainingTrackerApiCore.Models.DTO;
using TrainingTrackerApiCore.Models.POCO;

namespace TrainingTrackerApiCore.Helpers
{
    /// <summary>
    /// Source-generated System.Text.Json metadata context for core API contracts.
    /// </summary>
    [JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase, WriteIndented = true)]
    [JsonSerializable(typeof(Response))]
    [JsonSerializable(typeof(dtoLogin))]
    [JsonSerializable(typeof(dtoLoginResponse))]
    [JsonSerializable(typeof(dtoModule))]
    [JsonSerializable(typeof(Module))]
    [JsonSerializable(typeof(List<Module>))]
    [JsonSerializable(typeof(Batch))]
    [JsonSerializable(typeof(List<Batch>))]
    [JsonSerializable(typeof(dtoBatchV2))]
    [JsonSerializable(typeof(List<dtoBatchV2>))]
    [JsonSerializable(typeof(dtoDashboardSummary))]
    [JsonSerializable(typeof(List<dtoDashboardSummary>))]
    [JsonSerializable(typeof(dtoAuditEvent))]
    [JsonSerializable(typeof(List<dtoAuditEvent>))]
    [JsonSerializable(typeof(ProgressLoggedEvent))]
    [JsonSerializable(typeof(ReconcileDecisionEvent))]
    public partial class AppJsonSerializerContext : JsonSerializerContext
    {
    }
}
