namespace RestaurantBotPOC.Contracts.Platform;

/// <summary>
/// The shape of a WorkflowDefinition.DefinitionJson: a named list of conditions (all must pass)
/// and a named list of actions (run in sequence if conditions pass). Deliberately not a
/// branching/DAG structure - the smallest shape that's still genuinely useful.
/// </summary>
public record WorkflowDefinitionSpec(List<string> Conditions, List<string> Actions);
