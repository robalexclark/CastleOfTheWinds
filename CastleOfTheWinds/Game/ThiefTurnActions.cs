namespace CastleOfTheWinds.Game;

public sealed record ThiefTurnActions(Func<ushort> Steal, Action<ushort> KeepItem, Action Escape,
    Action ExpireContents, Action<ushort> Message);
