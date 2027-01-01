using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace CultistCircle.Client;

public class PlanResponse
{
    [JsonPropertyName("purchases")] public List<Purchase> Purchases = new();
    [JsonPropertyName("cost")] public Dictionary<string, long> Cost = new();
    [JsonPropertyName("money")] public Dictionary<string, long> Money = new();
    [JsonPropertyName("totalRub")] public long TotalRub;
    [JsonPropertyName("operations")] public List<JsonElement> Operations = new();
}

public class Purchase
{
    [JsonPropertyName("tpl")] public string Tpl = "";
    [JsonPropertyName("count")] public int Count;
}
