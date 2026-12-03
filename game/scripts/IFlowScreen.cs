using System;
using DiscGalaxy.Core;

namespace DiscGalaxy.Game;

/// <summary>A screen of the shell: it shows itself and reports the action the player chose.</summary>
public interface IFlowScreen
{
    event Action<FlowAction>? ActionRequested;
}
