using System.Text.Json.Serialization;

namespace TodoApi.Data.Models;

public class TodoItem
{
    public long Id { get; set; }
    public string? Name { get; set; }
    public bool IsComplete { get; set; }
    
    /// <summary>
    /// Secret field that should never be exposed via API.
    /// JsonIgnore provides defense-in-depth protection.
    /// </summary>
    [JsonIgnore]
    public string? Secret { get; set; }
}