namespace RestaurantBotPOC.Contracts.Common;

/// <summary>
/// Controlled registry of usage-event metric types (see Phase_by_Phase_Implementation_Specification_v2.0.md
/// Sec 5.1). A string registry, not an enum, so a new metric type doesn't require redeploying
/// every project that references this type.
/// </summary>
public static class MetricTypes
{
    public const string AiCall = "AI_CALL";
    public const string AiMinute = "AI_MINUTE";
    public const string ApiRequest = "API_REQUEST";
    public const string Message = "MESSAGE";
    public const string WorkflowExecution = "WORKFLOW_EXECUTION";
    public const string StorageGb = "STORAGE_GB";
    public const string OrderPlaced = "ORDER_PLACED";
}
