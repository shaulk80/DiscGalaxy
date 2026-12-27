namespace DiscGalaxy.Game;

/// <summary>
/// Fixed texts of the About screen. Keep the product, privacy and license wording in step with README.md and
/// the file properties in export_presets.cfg.
/// </summary>
public static class LegalTexts
{
    public const string ProductName = "DiscGalaxy";

    public const string Description = "A single-player 2D space shooter and trader in a flat, disc-shaped galaxy. Stage 1: combat sandbox.";

    public const string Copyright = "Copyright 2026 Shaul Kipod";

    public const string Privacy = "Privacy: the game collects nothing and uses no network. It saves only its settings (the volumes and the gameplay options), on this computer.";

    public const string GameLicense =
        "Licensed under the Apache License, Version 2.0 (the \"License\"); you may not use this game except in " +
        "compliance with the License. You may obtain a copy of the License at http://www.apache.org/licenses/LICENSE-2.0\n\n" +
        "Unless required by applicable law or agreed to in writing, software distributed under the License is distributed " +
        "on an \"AS IS\" BASIS, WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied. See the License " +
        "for the specific language governing permissions and limitations under the License.";

    /// <summary>Where the sounds come from (decision 0019); CC0 asks for no credit, it is given anyway.</summary>
    public const string Credits =
        "Sound effects: AI generated with Stable Audio 3 Small-SFX (Stability AI) and LTX-2.5 (Lightricks), " +
        "then picked, trimmed and leveled by the developer. " +
        "Music: AI generated with ACE-Step 1.5, then picked and looped by the developer.";

    /// <summary>File next to the exe; scripts/build.ps1 writes it into the package under the same name.</summary>
    public const string ThirdPartyFileName = "THIRD-PARTY-NOTICES.txt";

    public const string ThirdPartyPointer =
        "The game ships with Godot Engine (above) and the .NET runtime (MIT License, Copyright (c) .NET Foundation and " +
        "Contributors). The parts of both that come from third parties, and all their license texts, are listed in " +
        ThirdPartyFileName + " next to DiscGalaxy.exe. The full text of this game's license is in LICENSE.txt there.";
}
