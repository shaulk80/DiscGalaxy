using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using DiscGalaxy.Core;

namespace DiscGalaxy.Game.Tools;

/// <summary>
/// A ComfyUI workflow in its API format (node id to node), read from the source folder. The bake fills
/// in the nodes it knows by title: "Prompt", "Sampler" (the seed, and how far to leave an input image) and "Blockout" (the input image).
/// </summary>
public sealed class WorkflowTemplate
{
    private readonly JsonObject _nodes;

    private WorkflowTemplate(JsonObject nodes)
    {
        _nodes = nodes;
    }

    public static Result<WorkflowTemplate> Load(string path)
    {
        try
        {
            return JsonNode.Parse(File.ReadAllText(path)) is JsonObject nodes
                ? Result<WorkflowTemplate>.Ok(new WorkflowTemplate(nodes))
                : Result<WorkflowTemplate>.Fail($"{path} is not a workflow (a JSON object of nodes).");
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException)
        {
            return Result<WorkflowTemplate>.Fail($"Cannot read {path}: {exception.Message}");
        }
    }

    /// <summary>A copy of the workflow with the prompt, the seed and, when given, the input image filled in.</summary>
    /// <param name="image">The input image's name as ComfyUI's upload returned it; null for a workflow without one.</param>
    /// <param name="denoise">How far the render may leave the input image, 0 to 1; null keeps the workflow's own.</param>
    public Result<JsonObject> Fill(string prompt, long seed, string? image, double? denoise = null)
    {
        var nodes = (JsonObject)_nodes.DeepClone();
        var promptInputs = Inputs(nodes, "Prompt");
        var samplerInputs = Inputs(nodes, "Sampler");
        if (promptInputs is null || samplerInputs is null)
        {
            return Result<JsonObject>.Fail("The workflow needs nodes titled 'Prompt' and 'Sampler'.");
        }

        promptInputs[promptInputs.ContainsKey("prompt") ? "prompt" : "text"] = prompt;
        samplerInputs["seed"] = seed;
        if (denoise is { } share)
        {
            samplerInputs["denoise"] = share;
        }

        if (image is null)
        {
            return Result<JsonObject>.Ok(nodes);
        }

        var imageInputs = Inputs(nodes, "Blockout");
        if (imageInputs is null)
        {
            return Result<JsonObject>.Fail("The workflow needs a node titled 'Blockout' for the input image.");
        }

        imageInputs["image"] = image;
        return Result<JsonObject>.Ok(nodes);
    }

    private static JsonObject? Inputs(JsonObject nodes, string title)
    {
        var node = nodes.Select(entry => entry.Value).OfType<JsonObject>()
            .FirstOrDefault(candidate => candidate["_meta"]?["title"]?.GetValue<string>() == title);
        return node?["inputs"] as JsonObject;
    }
}
