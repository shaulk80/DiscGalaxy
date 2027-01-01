using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game.Tools;

/// <summary>
/// The sprite bake (docs/art-pipeline.md), run by hand through scripts/bake.ps1, not by the build:
/// <c>godot --headless --path game res://tools/SpriteBake.tscn -- &lt;step&gt; [--only=&lt;id&gt;] [--comfyui=&lt;address&gt;]</c>.
/// Steps: "blockouts" writes each hull's blockout from the data; "render" sends blockouts, texture prompts and layouts to the
/// local ComfyUI and keeps the raw renders; "cut" makes the game's sprites and textures from the renders and fails
/// when a hull sprite does not fit its hull (<see cref="SpriteFit"/>); "all" runs the three. Subjects and workflows are
/// in game/art/source; a candidate outline's sprite stays there, in "candidates". Exit code 0 on success. Not exported
/// (export_presets.cfg excludes tools/).
/// </summary>
public partial class SpriteBake : Node
{
    private const string OnlyArgument = "--only=";

    private const string AddressArgument = "--comfyui=";

    private string? _only;

    public override async void _Ready()
    {
        var arguments = OS.GetCmdlineUserArgs();
        _only = Option(arguments, OnlyArgument);
        var step = arguments.FirstOrDefault(argument => !argument.StartsWith("--"));
        var subjects = BakeSubjects.Load(ArtPaths.Subjects);
        var result = subjects.Value is null ? Result<string>.Fail(subjects.Error!) : await Run(step, subjects.Value, Option(arguments, AddressArgument) ?? ComfyClient.DefaultAddress);
        if (result.Error is not null)
        {
            GD.PushError(result.Error);
        }

        GD.Print(result.Value ?? "Sprite bake FAILED.");
        GetTree().Quit(result.IsSuccess ? 0 : 1);
    }

    private async Task<Result<string>> Run(string? step, BakeSubjects subjects, string address)
    {
        switch (step)
        {
            case "blockouts":
                return WriteBlockouts(subjects);
            case "render":
                return await Render(subjects, address);
            case "cut":
                return Cut(subjects);
            case "all":
                var blockouts = WriteBlockouts(subjects);
                var renders = blockouts.IsSuccess ? await Render(subjects, address) : blockouts;
                return renders.IsSuccess ? Cut(subjects) : renders;
            default:
                return Result<string>.Fail("Usage: godot --headless --path game res://tools/SpriteBake.tscn -- blockouts|render|cut|all [--only=<id>] [--comfyui=<address>]");
        }
    }

    private Result<string> WriteBlockouts(BakeSubjects subjects)
    {
        foreach (var subject in subjects.Hulls.Where(Picked))
        {
            var hull = BakeHulls.Find(subject);
            var written = hull.Value is null ? Result<string>.Fail(hull.Error!) : BlockoutWriter.Write(subject.Id, hull.Value);
            if (written.Error is not null)
            {
                return written;
            }

            GD.Print($"Blockout {written.Value} written.");
        }

        return Result<string>.Ok("Blockouts written.");
    }

    private async Task<Result<string>> Render(BakeSubjects subjects, string address)
    {
        var hullWorkflow = WorkflowTemplate.Load(ArtPaths.HullWorkflow);
        var textureWorkflow = WorkflowTemplate.Load(ArtPaths.TextureWorkflow);
        var layoutWorkflow = WorkflowTemplate.Load(ArtPaths.LayoutWorkflow);
        if (hullWorkflow.Value is null || textureWorkflow.Value is null || layoutWorkflow.Value is null)
        {
            return Result<string>.Fail(hullWorkflow.Error ?? textureWorkflow.Error ?? layoutWorkflow.Error!);
        }

        using var comfy = new ComfyClient(address);
        foreach (var subject in subjects.Hulls.Where(Picked))
        {
            var upload = await comfy.Upload(ArtPaths.Blockout(subject.Id));
            var rendered = upload.Value is null ? Result<string>.Fail(upload.Error!) : await RenderOne(comfy, hullWorkflow.Value, subject.Id, subject.Prompt, subject.Seed, upload.Value);
            if (rendered.Error is not null)
            {
                return rendered;
            }
        }

        foreach (var subject in subjects.Textures.Where(texture => Picked(texture.Id)))
        {
            var rendered = subject.Denoise is null
                ? await RenderOne(comfy, textureWorkflow.Value, subject.Id, subject.Prompt, subject.Seed, null)
                : await RenderOverLayout(comfy, layoutWorkflow.Value, subject);
            if (rendered.Error is not null)
            {
                return rendered;
            }
        }

        return Result<string>.Ok("Renders written.");
    }

    /// <summary>A texture painted over its layout, which gives it its coarse shapes.</summary>
    private static async Task<Result<string>> RenderOverLayout(ComfyClient comfy, WorkflowTemplate template, TextureSubject subject)
    {
        var upload = await comfy.Upload(ArtPaths.Layout(subject.Id));
        return upload.Value is null ? Result<string>.Fail(upload.Error!) : await RenderOne(comfy, template, subject.Id, subject.Prompt, subject.Seed, upload.Value, subject.Denoise);
    }

    private static async Task<Result<string>> RenderOne(ComfyClient comfy, WorkflowTemplate template, string id, string prompt, long seed, string? image, double? denoise = null)
    {
        GD.Print($"Rendering {id}...");
        var workflow = template.Fill(prompt, seed, image, denoise);
        var png = workflow.Value is null ? Result<byte[]>.Fail(workflow.Error!) : await comfy.Run(workflow.Value);
        if (png.Value is null)
        {
            return Result<string>.Fail($"{id}: {png.Error}");
        }

        var path = ArtPaths.Render(id);
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            await File.WriteAllBytesAsync(path, png.Value);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            GD.PushError($"Writing {path} failed: {exception}");
            return Result<string>.Fail($"Cannot write {path}: {exception.Message}");
        }

        GD.Print($"Render {path} written.");
        return Result<string>.Ok(path);
    }

    private Result<string> Cut(BakeSubjects subjects)
    {
        foreach (var subject in subjects.Hulls.Where(Picked))
        {
            var hull = BakeHulls.Find(subject);
            var target = subject.IsCandidate ? ArtPaths.Candidate(subject.Id) : ArtPaths.Game(ArtSprites.Path(subject.Id));
            var cut = hull.Value is null ? Result<string>.Fail(hull.Error!) : SpriteCutter.CutHull(subject.Id, hull.Value.Shape, target);
            if (cut.Error is not null)
            {
                return cut;
            }

            GD.Print($"Sprite {cut.Value}.");
        }

        foreach (var subject in subjects.Textures.Where(texture => Picked(texture.Id)))
        {
            var cut = SpriteCutter.CutTexture(subject);
            if (cut.Error is not null)
            {
                return cut;
            }

            GD.Print($"Texture {cut.Value} written.");
        }

        return Result<string>.Ok("Sprites and textures cut.");
    }

    private bool Picked(HullSubject subject)
    {
        return Picked(subject.Id);
    }

    private bool Picked(string id)
    {
        return _only is null || _only == id;
    }

    private static string? Option(string[] arguments, string prefix)
    {
        return arguments.FirstOrDefault(argument => argument.StartsWith(prefix))?[prefix.Length..];
    }
}
