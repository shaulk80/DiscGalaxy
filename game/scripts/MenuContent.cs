using System.Collections.Generic;
using DiscGalaxy.Core;

namespace DiscGalaxy.Game;

/// <summary>What a menu screen shows: a title, a line of text, one button per action, and the action Esc picks (if any).</summary>
public sealed record MenuContent(string Title, string Body, IReadOnlyList<FlowAction> Actions, FlowAction? CancelAction);
