using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game.Checks;

/// <summary>
/// UI check of the sounds, run headless by scripts/build.ps1: the Effects and Music buses feed Master; the training
/// fight, with the autocannon and the beam, starts with a sound player that found a file for every sound in
/// game/data/sounds.json; every autocannon round fired asks for the autocannon sound; the beam's loop plays while
/// the left button holds it and stops when it is released, and so does the afterburner's with Shift. Exit code 0 on
/// success. Not exported (export_presets.cfg excludes checks/).
/// </summary>
public partial class SoundCheck : Node
{
    private const string ArenaScenePath = "res://scenes/Arena.tscn";

    private const string TrainingFight = "training";

    private const int WarmupFrames = 10;

    private const int FireFrames = 40;

    private const int HoldFrames = 20;

    private const int ReleaseFrames = 3;

    private readonly List<SoundCue> _cues = [];

    private readonly List<FiredShot> _fired = [];

    public override async void _Ready()
    {
        var screen = CheckTools.AddGameViewport(this);
        var passed = BusesFeedMaster() & await RunSteps(screen);
        CheckTools.SetMouseHeld(MouseButton.Left, false);
        CheckTools.SetHeld(Key.Shift, false);
        GD.Print(passed ? "Sound check passed." : "Sound check FAILED.");
        GetTree().Quit(passed ? 0 : 1);
    }

    private static bool BusesFeedMaster()
    {
        string[] buses = [AudioBuses.Effects, AudioBuses.Music];
        var feeding = buses.Count(bus => AudioServer.GetBusIndex(bus) > 0 && AudioServer.GetBusSend(AudioServer.GetBusIndex(bus)) == AudioBuses.Master);
        return CheckTools.Report(feeding == buses.Length, $"{feeding} of the {buses.Length} buses Effects and Music exist and feed Master.");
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

        // Hull and weapon ids of game/data; key 2 picks the beam below.
        arena.Setup(new Loadout(CheckTools.BalancedHull, ["autocannon", "beam"]), TrainingFight);
        fight.Stepped += step =>
        {
            _cues.AddRange(FightSounds.Of(step, catalog.HeavyRoundDamage));
            _fired.AddRange(step.Fired.Where(shot => !shot.IsHostile));
        };
        screen.AddChild(arena);
        await CheckTools.WaitPhysicsFrames(this, WarmupFrames);
        var sounds = arena.Sounds;
        var loaded = sounds?.Loaded ?? 0;
        var found = CheckTools.Report(loaded == catalog.Sounds.Count, $"The arena's sound player found {loaded} of {catalog.Sounds.Count} sound files.");
        if (sounds is null)
        {
            return false;
        }

        var autocannon = await FiringAsksForTheAutocannon();
        CheckTools.PressAndRelease(screen, Key.Key2);
        var beam = await LoopFollowsHold(sounds, FightSounds.Beam, held => CheckTools.SetMouseHeld(MouseButton.Left, held));
        var afterburner = await LoopFollowsHold(sounds, FightSounds.Afterburner, held => CheckTools.SetHeld(Key.Shift, held));
        return found & autocannon & beam & afterburner;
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

    /// <summary>The loop plays while its control is held and stops a few frames after it is released.</summary>
    private async Task<bool> LoopFollowsHold(SoundPlayer sounds, string id, System.Action<bool> hold)
    {
        hold(true);
        await CheckTools.WaitPhysicsFrames(this, HoldFrames);
        var whileHeld = sounds.IsPlaying(id);
        hold(false);
        await CheckTools.WaitPhysicsFrames(this, ReleaseFrames);
        var afterRelease = sounds.IsPlaying(id);
        return CheckTools.Report(whileHeld && !afterRelease, $"'{id}' held for {HoldFrames} frames: playing {whileHeld}; released: playing {afterRelease}.");
    }
}
