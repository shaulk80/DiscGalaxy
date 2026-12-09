using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game.Checks;

/// <summary>
/// UI check of the sounds, run headless by scripts/build.ps1: the training fight starts with a sound player that
/// found a file for every sound in game/data/sounds.json; holding the left button fires the autocannon, and every
/// round fired asks for the autocannon sound. Exit code 0 on success. Not exported (export_presets.cfg excludes
/// checks/).
/// </summary>
public partial class SoundCheck : Node
{
    private const string ArenaScenePath = "res://scenes/Arena.tscn";

    private const int WarmupFrames = 10;

    private const int FireFrames = 40;

    private readonly List<SoundCue> _cues = [];

    private readonly List<FiredShot> _fired = [];

    public override async void _Ready()
    {
        var screen = CheckTools.AddGameViewport(this);
        var passed = await RunSteps(screen);
        CheckTools.SetMouseHeld(MouseButton.Left, false);
        GD.Print(passed ? "Sound check passed." : "Sound check FAILED.");
        GetTree().Quit(passed ? 0 : 1);
    }

    private async Task<bool> RunSteps(SubViewport screen)
    {
        var arena = GD.Load<PackedScene>(ArenaScenePath)?.Instantiate<ArenaScreen>();
        var fight = arena?.GetNodeOrNull<FightNode>("Fight");
        var catalog = DataFiles.LoadSounds().Value;
        if (arena is null || fight is null || catalog is null)
        {
            GD.PushError($"{ArenaScenePath} did not load with a Fight node, or the sound data did not load.");
            return false;
        }

        fight.Stepped += step =>
        {
            _cues.AddRange(FightSounds.Of(step));
            _fired.AddRange(step.Fired.Where(shot => !shot.IsHostile));
        };
        screen.AddChild(arena);
        await CheckTools.WaitPhysicsFrames(this, WarmupFrames);
        var loaded = arena.Sounds?.Loaded ?? 0;
        var found = CheckTools.Report(loaded == catalog.Sounds.Count, $"The arena's sound player found {loaded} of {catalog.Sounds.Count} sound files.");
        return found & await FiringAsksForTheAutocannon();
    }

    private async Task<bool> FiringAsksForTheAutocannon()
    {
        CheckTools.SetMouseHeld(MouseButton.Left, true);
        await CheckTools.WaitPhysicsFrames(this, FireFrames);
        CheckTools.SetMouseHeld(MouseButton.Left, false);
        var rounds = _fired.Count(shot => shot.Kind == WeaponKind.Cannon);
        var sounds = _cues.Count(cue => cue.Sound == FightSounds.Autocannon);
        return CheckTools.Report(rounds > 0 && sounds == rounds, $"Fire held for {FireFrames} frames: {rounds} autocannon rounds, {sounds} autocannon sounds asked for.");
    }
}
