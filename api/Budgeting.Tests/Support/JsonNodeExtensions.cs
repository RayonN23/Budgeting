using System.Text.Json.Nodes;

namespace Budgeting.Tests.Support;

/// <summary>Reads one value by its path, such as "untilPay.left", using the names the web app relies on.</summary>
internal static class JsonNodeExtensions
{
    public static JsonNode? At(this JsonNode node, string path) =>
        path.Split('.').Aggregate<string, JsonNode?>(node, (current, name) => current?[name]);

    public static string Text(this JsonNode node, string path) => node.At(path)!.GetValue<string>();

    public static decimal Number(this JsonNode node, string path) => node.At(path)!.GetValue<decimal>();

    public static bool Flag(this JsonNode node, string path) => node.At(path)!.GetValue<bool>();
}
