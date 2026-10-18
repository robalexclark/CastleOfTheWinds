using System.Text;
using System.Collections.Concurrent;
using CastleOfTheWinds.Runtime;
using CastleOfTheWinds.Game;
using System.Text.Json;
using CastleOfTheWinds.Recovery;

var json = new JsonSerializerOptions { WriteIndented = true };
string root = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../.."));
string source = Path.Combine(root, "castwind");
string[] paths = [Path.Combine(source, "castle1/CASTLE1.EXE"), Path.Combine(source, "castle2/CASTLE2.EXE")];
if (args.Length == 2 && args[0] == "--source")
{
    source = Path.GetFullPath(args[1]);
    paths = [Path.Combine(source, "castle1/CASTLE1.EXE"), Path.Combine(source, "castle2/CASTLE2.EXE")];
}
NeImage[] games;
try { games = paths.Select(p => new NeImage(p)).ToArray(); }
catch (Exception ex) when (ex is IOException or OverflowException or UnauthorizedAccessException)
{
    Console.Error.WriteLine($"Cannot recover game: {ex.Message}\nUse --source <directory containing castle1 and castle2>.");
    return 1;
}
if (args is ["--self-test"])
{
    SelfTest.Run(games, paths);
    return 0;
}
if (args is ["--export", var directory])
{
    string output = Path.GetFullPath(directory);
    if (Directory.Exists(output)) throw new IOException("Export destination must be new to preserve existing work.");
    Directory.CreateDirectory(output);
    for (int episode = 0; episode < games.Length; episode++)
    {
        var game = games[episode];
        string folder = Path.Combine(output, $"episode-{episode + 1}");
        Directory.CreateDirectory(folder);
        File.WriteAllText(Path.Combine(folder, "manifest.json"), JsonSerializer.Serialize(game.Manifest(), json));
        if (episode == 0)
        {
            File.WriteAllText(Path.Combine(folder, "opening-map.json"), JsonSerializer.Serialize(OpeningMapRecovery.Read(game), json));
            File.WriteAllText(Path.Combine(folder, "opening-scene.json"), JsonSerializer.Serialize(SceneGraphicsRecovery.Read(game), json));
        }
        File.WriteAllText(Path.Combine(folder, "ascii-candidates.json"), JsonSerializer.Serialize(game.Literals(), json));
        foreach (var segment in game.Segments)
        {
            File.WriteAllBytes(Path.Combine(folder, $"segment-{segment.Number}.bin"), game.Data(segment));
            File.WriteAllBytes(Path.Combine(folder, $"segment-{segment.Number}.relocations.bin"), game.Relocations(segment));
        }
        for (int i = 0; i < game.Resources.Count; i++)
        {
            var resource = game.Resources[i];
            string prefix = Path.Combine(folder, $"resource-{i}");
            var data = game.Data(resource);
            File.WriteAllBytes(prefix + ".bin", data);
            if (resource.Type == "bitmap") File.WriteAllBytes(prefix + ".bmp", Images.Bitmap(data));
            if (resource.Type == "icon") File.WriteAllBytes(prefix + ".ico", Images.Icon(data));
        }
        Console.WriteLine($"Episode {episode + 1}: {game.Resources.Count} resources, {game.Segments.Count} segments exported.");
    }
    return 0;
}
if (args.Length != 0 && args[0] != "--source")
{
    Console.Error.WriteLine("Usage: dotnet run [-- --self-test | --export NEW_DIRECTORY | --source CASTWIND_DIRECTORY]");
    return 1;
}
var builder = WebApplication.CreateBuilder([]);
builder.WebHost.UseUrls("http://127.0.0.1:5080");
var app = builder.Build();
app.UseDefaultFiles();
app.UseStaticFiles();
var sessions = new ConcurrentDictionary<Guid, OpeningGameSession>();
object SessionResponse(Guid id, OpeningGameSession session)
{
    var state = session.Snapshot();
    return new { Id = id, State = state, AvatarResourceIndex = Images.GroupIconIndex(games[0], state.Female ? (ushort)324 : (ushort)323) };
}
app.MapPost("/api/games", (GameCreation request) =>
{
    try
    {
        if (request.Attributes is not { Length: 4 } || request.Attributes.Any(value => value is < 20 or > 72))
            return Results.BadRequest(new { Message = "Choose four attribute values between 20 and 72." });
        uint seed = StartupClockRules.Sample(() => DateTime.Now);
        var session = new OpeningGameSession(games[0], request.Attributes.Select(value => (byte)value).ToArray(), request.Female, request.StartingSpell, seed);
        Guid id = Guid.NewGuid(); sessions[id] = session;
        return Results.Ok(SessionResponse(id, session));
    }
    catch (ArgumentException ex) { return Results.BadRequest(new { Message = ex.Message }); }
});
app.MapGet("/api/games/{id:guid}", (Guid id) => sessions.TryGetValue(id, out var session) ? Results.Ok(SessionResponse(id, session)) : Results.NotFound());
app.MapGet("/api/games/{id:guid}/scene", (Guid id) =>
{
    if (!sessions.TryGetValue(id, out var session)) return Results.NotFound();
    try { return Results.Ok(session.Scene()); }
    catch (NotSupportedException ex) { return Results.Conflict(new { Message = ex.Message }); }
});
app.MapPost("/api/games/{id:guid}/items/get", (Guid id) =>
{
    if (!sessions.TryGetValue(id, out var session)) return Results.NotFound();
    try { return Results.Ok(session.Pickup()); }
    catch (NotSupportedException ex) { return Results.Conflict(new { Message = ex.Message }); }
});
app.MapPost("/api/games/{id:guid}/move", (Guid id, GameMove request) =>
{
    if (!sessions.TryGetValue(id, out var session)) return Results.NotFound();
    try { return Results.Ok(session.Move(request.Action)); }
    catch (NotSupportedException ex) { return Results.Conflict(new { Message = ex.Message }); }
    catch (ArgumentException ex) { return Results.BadRequest(new { Message = ex.Message }); }
});
app.MapPost("/api/games/{id:guid}/merchant/buy", (Guid id, GamePurchase request) =>
{
    if (!sessions.TryGetValue(id, out var session)) return Results.NotFound();
    try { return Results.Ok(session.Buy(request.Handle)); }
    catch (ArgumentException ex) { return Results.BadRequest(new { Message = ex.Message }); }
    catch (NotSupportedException ex) { return Results.Conflict(new { Message = ex.Message }); }
});
app.MapPost("/api/games/{id:guid}/merchant/sell", (Guid id, GamePurchase request) =>
{
    if (!sessions.TryGetValue(id, out var session)) return Results.NotFound();
    try { return Results.Ok(session.Sell(request.Handle)); }
    catch (ArgumentException ex) { return Results.BadRequest(new { Message = ex.Message }); }
    catch (NotSupportedException ex) { return Results.Conflict(new { Message = ex.Message }); }
});
app.MapPost("/api/games/{id:guid}/merchant/close", (Guid id) =>
{
    if (!sessions.TryGetValue(id, out var session)) return Results.NotFound();
    try { return Results.Ok(session.CloseMerchant()); }
    catch (NotSupportedException ex) { return Results.Conflict(new { Message = ex.Message }); }
    catch (ArgumentException ex) { return Results.BadRequest(new { Message = ex.Message }); }
});
app.MapPost("/api/games/{id:guid}/equipment/equip", (Guid id, GamePurchase request) =>
{
    if (!sessions.TryGetValue(id, out var session)) return Results.NotFound();
    try { return Results.Ok(session.Equip(request.Handle)); }
    catch (ArgumentException ex) { return Results.BadRequest(new { Message = ex.Message }); }
    catch (NotSupportedException ex) { return Results.Conflict(new { Message = ex.Message }); }
});
app.MapPost("/api/games/{id:guid}/equipment/unequip", (Guid id, GameEquipmentSlot request) =>
{
    if (!sessions.TryGetValue(id, out var session)) return Results.NotFound();
    try { return Results.Ok(session.Unequip(request.Slot)); }
    catch (ArgumentException ex) { return Results.BadRequest(new { Message = ex.Message }); }
    catch (NotSupportedException ex) { return Results.Conflict(new { Message = ex.Message }); }
});
app.MapPost("/api/games/{id:guid}/spells/learn", (Guid id, GameSpellChoice request) =>
{
    if (!sessions.TryGetValue(id, out var session)) return Results.NotFound();
    if (request.Index is not int index) return Results.BadRequest(new { Message = "Choose an offered spell." });
    try { return Results.Ok(session.ChooseSpell(index)); }
    catch (ArgumentException ex) { return Results.BadRequest(new { Message = ex.Message }); }
    catch (NotSupportedException ex) { return Results.Conflict(new { Message = ex.Message }); }
});
app.MapPost("/api/games/{id:guid}/spells/cast", (Guid id, GameSpellChoice request) =>
{
    if (!sessions.TryGetValue(id, out var session)) return Results.NotFound();
    if (request.Index is not int index) return Results.BadRequest(new { Message = "Choose a learned spell." });
    try { return Results.Ok(session.CastSpell(index)); }
    catch (ArgumentException ex) { return Results.BadRequest(new { Message = ex.Message }); }
    catch (NotSupportedException ex) { return Results.Conflict(new { Message = ex.Message }); }
});
app.MapPost("/api/games/{id:guid}/spells/confirm", (Guid id, GameCastConfirmation request) =>
{
    if (!sessions.TryGetValue(id, out var session)) return Results.NotFound();
    if (request.CastId is not Guid castId || request.Proceed is not bool proceed) return Results.BadRequest(new { Message = "Answer the pending casting confirmation." });
    try { return Results.Ok(session.ConfirmCast(castId, proceed)); }
    catch (ArgumentException ex) { return Results.BadRequest(new { Message = ex.Message }); }
    catch (NotSupportedException ex) { return Results.Conflict(new { Message = ex.Message }); }
});
app.MapPost("/api/games/{id:guid}/spells/target", (Guid id, GameSpellTarget request) =>
{
    if (!sessions.TryGetValue(id, out var session)) return Results.NotFound();
    if (request.CastId is not Guid castId || request.X is not int x || request.Y is not int y) return Results.BadRequest(new { Message = "Choose a tile for the pending spell." });
    try { return Results.Ok(session.TargetSpell(castId, x, y)); }
    catch (ArgumentException ex) { return Results.BadRequest(new { Message = ex.Message }); }
    catch (NotSupportedException ex) { return Results.Conflict(new { Message = ex.Message }); }
});
app.MapPost("/api/games/{id:guid}/spells/cancel", (Guid id, GameCastIdentity request) =>
{
    if (!sessions.TryGetValue(id, out var session)) return Results.NotFound();
    if (request.CastId is not Guid castId) return Results.BadRequest(new { Message = "Choose the pending spell." });
    try { return Results.Ok(session.CancelTarget(castId)); }
    catch (ArgumentException ex) { return Results.BadRequest(new { Message = ex.Message }); }
    catch (NotSupportedException ex) { return Results.Conflict(new { Message = ex.Message }); }
});
app.MapPost("/api/games/{id:guid}/spells/frame", async (Guid id, GameCastFrame request) =>
{
    if (!sessions.TryGetValue(id, out var session)) return Results.NotFound();
    if (request.CastId is not Guid castId || request.Sequence is not int sequence) return Results.BadRequest(new { Message = "Choose the pending animation frame." });
    try { return Results.Ok(await session.AdvanceCastAsync(castId, sequence)); }
    catch (ArgumentException ex) { return Results.BadRequest(new { Message = ex.Message }); }
    catch (NotSupportedException ex) { return Results.Conflict(new { Message = ex.Message }); }
});
app.MapPost("/api/games/{id:guid}/story/close", (Guid id) =>
{
    if (!sessions.TryGetValue(id, out var session)) return Results.NotFound();
    try { return Results.Ok(session.CloseStory()); }
    catch (ArgumentException ex) { return Results.BadRequest(new { Message = ex.Message }); }
});
app.MapGet("/api/1/starting-spells", () => StartingSpellRecovery.ReadChoices(games[0]));
app.MapGet("/api/1/first-area-scene", () => SceneGraphicsRecovery.ReadFirstArea(games[0]));
app.MapGet("/api/1/opening-scene", () => SceneGraphicsRecovery.Read(games[0]));
app.MapGet("/api/1/opening-map", () => OpeningMapRecovery.Read(games[0]));
app.MapGet("/api/episodes", () => games.Select((g, i) => new { Episode = i + 1, g.FileName, g.Sha256, Resources = g.Resources.Count }));
app.MapGet("/api/{episode:int}/manifest", (int episode) => episode is 1 or 2 ? Results.Json(games[episode - 1].Manifest()) : Results.NotFound());
app.MapGet("/api/{episode:int}/resources", (int episode) => episode is 1 or 2 ? Results.Json(games[episode - 1].Resources.Select((r, i) => new { Index = i, r.Type, r.Name, r.Offset, r.Length, r.Sha256 })) : Results.NotFound());
app.MapGet("/api/{episode:int}/resource/{index:int}", (int episode, int index) =>
{
    if (episode is not (1 or 2)) return Results.NotFound();
    var game = games[episode - 1];
    if (index < 0 || index >= game.Resources.Count) return Results.NotFound();
    var resource = game.Resources[index];
    var data = game.Data(resource);
    return resource.Type switch
    {
        "bitmap" => Results.File(Images.Bitmap(data), "image/bmp"),
        "icon" => Results.File(Images.Icon(data), "image/x-icon"),
        "menu" => Results.Json(game.Menu(resource)),
        "custom-260" => Results.Text(Encoding.Latin1.GetString(data).TrimEnd('\0'), "text/plain; charset=utf-8"),
        _ => Results.File(data, "application/octet-stream", $"resource-{index}.bin")
    };
});
app.Run();
return 0;

public sealed record GameCreation(int[]? Attributes, bool Female, int StartingSpell = 0);
public sealed record GameMove(ushort Action);

public sealed record GamePurchase(ushort Handle);

public sealed record GameEquipmentSlot(ushort Slot);

public sealed record GameSpellChoice(int? Index);

public sealed record GameCastConfirmation(Guid? CastId, bool? Proceed);
public sealed record GameCastFrame(Guid? CastId, int? Sequence);

public sealed record GameSpellTarget(Guid? CastId, int? X, int? Y);
public sealed record GameCastIdentity(Guid? CastId);
