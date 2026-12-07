using System;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using DiscGalaxy.Core;
using Godot;
using HttpClient = System.Net.Http.HttpClient;

namespace DiscGalaxy.Game.Tools;

/// <summary>
/// Spike of M5: runs a workflow on the owner's local ComfyUI through its HTTP API (uploads an input image, queues the
/// workflow, waits for it, downloads the first image it saved). Every failure comes back as an error message.
/// </summary>
public sealed class ComfyClient(string address) : IDisposable
{
    /// <summary>ComfyUI's address when it runs with its default settings.</summary>
    public const string DefaultAddress = "http://127.0.0.1:8188";

    private const string UploadFolder = "discgalaxy";

    private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(2);

    /// <summary>The first render loads the models from disk, which takes minutes on the owner's machine.</summary>
    private static readonly TimeSpan RenderTimeout = TimeSpan.FromMinutes(15);

    private readonly HttpClient _http = new() { BaseAddress = new Uri(address), Timeout = TimeSpan.FromMinutes(2) };

    /// <summary>Uploads an image to ComfyUI's input folder; the result is its name for a LoadImage node.</summary>
    public async Task<Result<string>> Upload(string path)
    {
        var name = Path.GetFileName(path);
        var reply = await Send(async () =>
        {
            using var form = new MultipartFormDataContent();
            form.Add(new ByteArrayContent(await File.ReadAllBytesAsync(path)), "image", name);
            form.Add(new StringContent("true"), "overwrite");
            form.Add(new StringContent(UploadFolder), "subfolder");
            return await _http.PostAsync("/upload/image", form);
        });
        return reply.Value is null ? Result<string>.Fail(reply.Error!) : Result<string>.Ok($"{UploadFolder}/{name}");
    }

    /// <summary>Queues the workflow, waits until it ran and returns the first image it saved, as PNG bytes.</summary>
    public async Task<Result<byte[]>> Run(JsonObject workflow)
    {
        var body = new JsonObject { ["prompt"] = workflow, ["client_id"] = Guid.NewGuid().ToString() };
        var queued = await Send(() => _http.PostAsync("/prompt", new StringContent(body.ToJsonString(), Encoding.UTF8, "application/json")));
        if (queued.Value?["prompt_id"]?.GetValue<string>() is not { } promptId)
        {
            return Result<byte[]>.Fail(queued.Error ?? "ComfyUI did not queue the workflow.");
        }

        var started = DateTime.UtcNow;
        while (DateTime.UtcNow - started < RenderTimeout)
        {
            await Task.Delay(PollInterval);
            var history = await Send(() => _http.GetAsync($"/history/{promptId}"));
            if (history.Value is null)
            {
                return Result<byte[]>.Fail(history.Error!);
            }

            if (history.Value[promptId] is JsonObject entry)
            {
                return await Download(entry);
            }
        }

        return Result<byte[]>.Fail($"ComfyUI did not finish within {RenderTimeout.TotalMinutes} minutes.");
    }

    public void Dispose()
    {
        _http.Dispose();
    }

    private async Task<Result<byte[]>> Download(JsonObject entry)
    {
        var status = entry["status"]?["status_str"]?.GetValue<string>();
        var image = entry["outputs"]?.AsObject().Select(output => output.Value?["images"]?.AsArray().FirstOrDefault()).FirstOrDefault(found => found is not null);
        if (status != "success" || image is null)
        {
            return Result<byte[]>.Fail($"The workflow ended with status '{status}' and {(image is null ? "no" : "an")} image: {entry["status"]?.ToJsonString()}");
        }

        var query = $"filename={Uri.EscapeDataString(image["filename"]!.GetValue<string>())}&subfolder={Uri.EscapeDataString(image["subfolder"]?.GetValue<string>() ?? "")}&type=output";
        try
        {
            return Result<byte[]>.Ok(await _http.GetByteArrayAsync($"/view?{query}"));
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException)
        {
            GD.PushError($"Downloading the render failed: {exception}");
            return Result<byte[]>.Fail($"Cannot download the render from ComfyUI: {exception.Message}");
        }
    }

    /// <summary>Sends a request and reads the JSON reply; a refused connection, an error status or bad JSON is an error.</summary>
    private static async Task<Result<JsonNode>> Send(Func<Task<HttpResponseMessage>> request)
    {
        try
        {
            using var response = await request();
            var text = await response.Content.ReadAsStringAsync();
            if (!response.IsSuccessStatusCode)
            {
                return Result<JsonNode>.Fail($"ComfyUI answered {(int)response.StatusCode}: {text}");
            }

            return JsonNode.Parse(text) is { } reply ? Result<JsonNode>.Ok(reply) : Result<JsonNode>.Fail("ComfyUI sent an empty reply.");
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or JsonException or IOException)
        {
            GD.PushError($"ComfyUI request failed: {exception}");
            return Result<JsonNode>.Fail($"Cannot reach ComfyUI at the address given (is it running?): {exception.Message}");
        }
    }
}
