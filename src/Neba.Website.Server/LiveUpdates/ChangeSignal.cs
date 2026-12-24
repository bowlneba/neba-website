namespace Neba.Website.Server.LiveUpdates;

/// <summary>One thing heard on, or about, a tournament's stream.</summary>
internal readonly record struct ChangeSignal(ChangeSignalType Type, string? Kind = null);
