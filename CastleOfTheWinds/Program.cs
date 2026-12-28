using System.Text;
using System.Collections.Concurrent;
using CastleOfTheWinds.Runtime;
using CastleOfTheWinds.Game;
using System.Text.Json;
using CastleOfTheWinds.Recovery;

#if !GAME_DISTRIBUTION
if (args is ["--check-recovery-boundary"])
{
    try { RecoveryBoundarySelfTest.CheckProductionCalls(); return 0; }
    catch (InvalidDataException error) { Console.Error.WriteLine(error.Message); return 1; }
}
#endif

var json = new JsonSerializerOptions { WriteIndented = true };
string root = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../.."));
string publishedSource = Path.Combine(AppContext.BaseDirectory, "castwind");
string source = Directory.Exists(publishedSource) ? publishedSource : Path.Combine(root, "castwind");
string[] paths = [Path.Combine(source, "castle1/CASTLE1.EXE"), Path.Combine(source, "castle2/CASTLE2.EXE")];
if (args.Length == 2 && args[0] == "--source")
{
    source = Path.GetFullPath(args[1]);
    paths = [Path.Combine(source, "castle1/CASTLE1.EXE"), Path.Combine(source, "castle2/CASTLE2.EXE")];
}
if (args.Length == 0)
{
    var settings = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "CastleOfTheWinds", "game-files.txt");
    string[]? saved = null;
    bool changed = false;
    for (int i = 0; i < paths.Length; i++)
    {
        bool Valid(string file) => NeImage.IsGameFile(file, i + 1);
        if (NeImage.PackPath(AppContext.BaseDirectory, i + 1) is string pack) { paths[i] = pack; continue; }
        if (Valid(paths[i])) continue;
        saved ??= File.Exists(settings) ? File.ReadAllLines(settings) : [];
        if (saved.Length == 2 && Valid(saved[i])) { paths[i] = saved[i]; continue; }
        Console.WriteLine("Castle of the Winds | Set up your English Windows game files");
        Console.WriteLine("The game reads these locally. Only their locations are saved.");
        while (true)
        {
            Console.Write($"Paste the full path to CASTLE{i+1}.EXE (Enter to quit): ");
            string? input = Console.ReadLine()?.Trim().Trim('"', (char)39);
            if (string.IsNullOrEmpty(input)) return 1;
            if (Valid(input)) { paths[i] = Path.GetFullPath(input); changed = true; break; }
            Console.WriteLine("Missing or unsupported file. Check the path and episode.");
        }
    }
    if (changed)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(settings)!);
        File.WriteAllLines(settings, paths);
    }
    if (Environment.GetEnvironmentVariable("CASTLE_HTTP_URL") == null)
        Console.WriteLine("Keep this window open. Open http://127.0.0.1:5080/play.html or http://127.0.0.1:5080/episode-two.html in your browser.");
}
NeImage[] games;
try { games = paths.Select(p => new NeImage(p)).ToArray(); }
catch (Exception ex) when (ex is IOException or OverflowException or UnauthorizedAccessException)
{
    Console.Error.WriteLine($"Cannot recover game: {ex.Message}\nUse --source <directory containing castle1 and castle2>.");
    return 1;
}
#if !GAME_DISTRIBUTION
if (args is ["--turn-driver"])
{
    TurnStepDriver.Run(games[0]);
    return 0;
}
if (args is ["--self-test-list", "--suite", var listedSuite])
{
    SelfTest.List(games, paths, listedSuite);
    return 0;
}
if (args is ["--self-test"] or ["--self-test", "--suite", _] or
    ["--self-test", "--suite", _, "--groups-file", _])
{
    SelfTest.Run(games, paths, args.Length >= 3 ? args[2] : "all", args.Length == 5 ? args[4] : null);
    return 0;
}
#endif
#if !GAME_DISTRIBUTION
if (args is ["--export" or "--export-manifests", var directory])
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
        if (args[0] == "--export-manifests") continue;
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
#endif
if (args.Length != 0 && args[0] != "--source")
{
#if GAME_DISTRIBUTION
    Console.Error.WriteLine("Usage: CastleOfTheWinds [--source CASTWIND_DIRECTORY]");
#else
    Console.Error.WriteLine("Usage: dotnet run [-- --self-test [--suite all|default|contract|regression|evidence] | --export NEW_DIRECTORY | --export-manifests NEW_DIRECTORY | --source CASTWIND_DIRECTORY]");
#endif
    return 1;
}
var startupTimeZone = StartupClockRules.ParseTimeZone(Environment.GetEnvironmentVariable("TZ"));
#if !GAME_DISTRIBUTION
TimeProvider timeProvider = Environment.GetEnvironmentVariable("COTW_TEST_NOW") is { } testNow
    ? new FixedTimeProvider(DateTimeOffset.Parse(testNow)) : TimeProvider.System;
#else
TimeProvider timeProvider = TimeProvider.System;
#endif
var builder = WebApplication.CreateBuilder(new WebApplicationOptions { Args = args, ContentRootPath = AppContext.BaseDirectory, WebRootPath = "wwwroot" });
builder.WebHost.UseUrls(Environment.GetEnvironmentVariable("CASTLE_HTTP_URL") ?? "http://127.0.0.1:5080");
var app = builder.Build();
app.UseDefaultFiles();
app.UseStaticFiles();
#if !GAME_DISTRIBUTION
string scoreDirectory=Environment.GetEnvironmentVariable("COTW_TEST_SCORE_DIRECTORY") ?? AppContext.BaseDirectory;
#else
string scoreDirectory=AppContext.BaseDirectory;
#endif
var scoreStore=new HighScoreStore(scoreDirectory);
var sessions = new ConcurrentDictionary<Guid, OpeningGameSession>();
var episodeTwoSessions = new ConcurrentDictionary<Guid, EpisodeTwoStartSession>();
object SessionResponse(Guid id, OpeningGameSession session)
{
    var state = session.Snapshot();
    return new { Id = id, State = state, Difficulty = ItemStore.Word(session.Data, 0x4c60), AvatarResourceIndex = Images.GroupIconIndex(games[0], state.Female ? (ushort)324 : (ushort)323) };
}
object EpisodeTwoSessionResponse(Guid id, EpisodeTwoStartSession session) => new { Id = id, State = session.Snapshot() };
async Task<(byte[]? Bytes, IResult? Error)> ReadBoundedBody(HttpRequest request, string emptyMessage)
{
    const int maximumBytes = 1024 * 1024;
    if (request.ContentLength > maximumBytes) return (null, Results.StatusCode(StatusCodes.Status413PayloadTooLarge));
    using var upload = new MemoryStream(); var buffer = new byte[8192];
    while (true)
    {
        int read = await request.Body.ReadAsync(buffer.AsMemory(), request.HttpContext.RequestAborted);
        if (read == 0) break;
        if (upload.Length + read > maximumBytes) return (null, Results.StatusCode(StatusCodes.Status413PayloadTooLarge));
        upload.Write(buffer, 0, read);
    }
    return upload.Length == 0 ? (null, Results.BadRequest(new { Message = emptyMessage })) : (upload.ToArray(), null);
}
app.MapPost("/api/games", (GameCreation request) =>
{
    try
    {
        if (request.Attributes is not { Length: 4 } || request.Attributes.Any(value => value is < 20 or > 72))
            return Results.BadRequest(new { Message = "Choose four attribute values between 20 and 72." });
        if (request.Difficulty is < 0 or > 3)
            return Results.BadRequest(new { Message = "Choose a difficulty from 0 through 3." });
        uint seed = StartupClockRules.Sample(() => timeProvider.GetLocalNow().DateTime, startupTimeZone);
        var session = new OpeningGameSession(games[0], request.Attributes.Select(value => (byte)value).ToArray(), request.Female, request.StartingSpell, seed,
            timeProvider: timeProvider, startupTimeZone: startupTimeZone, animationTimeProvider: TimeProvider.System);
        session.BindHighScoreStore(scoreStore);
        ItemStore.Put(session.Data, 0x4c60, checked((ushort)request.Difficulty));
        Guid id = Guid.NewGuid(); sessions[id] = session;
        return Results.Ok(SessionResponse(id, session));
    }
    catch (ArgumentException ex) { return Results.BadRequest(new { Message = ex.Message }); }
});
app.MapGet("/api/games/{id:guid}", (Guid id) =>
{
    if (!sessions.TryGetValue(id, out var session)) return Results.NotFound();
    try { return Results.Ok(SessionResponse(id, session)); }
    catch (NotSupportedException ex) { return Results.Conflict(new { Message = ex.Message }); }
});
EpisodeTwoStartSession StartEpisodeTwo(RecoveredEpisodeTwoStartWorld world, bool loaded = false) =>
    new(games[1], world, importedPartOne: false, showPartOneStory: false, movementAllowed: true,
        coldStartConnector: loaded, readLocalClock: () => timeProvider.GetLocalNow().DateTime, startupTimeZone: startupTimeZone);

app.MapPost("/api/2/games", (EpisodeTwoGameCreation request) =>
{
    if (request.Attributes is not { Length: 4 } || request.Attributes.Any(value => value is < 20 or > 72))
        return Results.BadRequest(new { Message = "Choose four Episode Two attribute values between 20 and 72." });
    try
    {
        var session = StartEpisodeTwo(EpisodeTwoStartWorldRecovery.Create(games[1],
            request.Attributes.Select(value => checked((byte)value)).ToArray()));
        Guid id = Guid.NewGuid(); var response = EpisodeTwoSessionResponse(id, session);
        episodeTwoSessions[id] = session;
        return Results.Ok(response);
    }
    catch (ArgumentException ex) { return Results.BadRequest(new { Message = ex.Message }); }
    catch (InvalidDataException ex) { return Results.Conflict(new { Message = ex.Message }); }
});
app.MapPost("/api/2/games/import", async (HttpRequest request) =>
{
    var (bytes, error) = await ReadBoundedBody(request, "Choose a completed Episode One application-save file.");
    if (error is not null) return error;
    try
    {
        var session = CampaignContent.ContinueCampaign(games[0], games[1], bytes!,
            () => timeProvider.GetLocalNow().DateTime, startupTimeZone);
        Guid id = Guid.NewGuid(); var response = EpisodeTwoSessionResponse(id, session);
        episodeTwoSessions[id] = session;
        return Results.Ok(response);
    }
    catch (NotSupportedException ex) { return Results.Conflict(new { Message = ex.Message }); }
    catch (Exception ex) when (ex is InvalidDataException or ArgumentException or OverflowException)
    { return Results.BadRequest(new { Message = ex.Message }); }
});
app.MapPost("/api/2/games/load", async (HttpRequest request) =>
{
    var (bytes, error) = await ReadBoundedBody(request, "Choose an Episode Two application-save file.");
    if (error is not null) return error;
    try
    {
        RecoveredEpisodeTwoStartWorld world = EpisodeTwoApplicationSaveRecovery.CreateCold(games[1], bytes!);
        var session = StartEpisodeTwo(world, loaded: true);
        Guid id = Guid.NewGuid(); var response = EpisodeTwoSessionResponse(id, session);
        episodeTwoSessions[id] = session;
        return Results.Ok(response);
    }
    catch (NotSupportedException ex) { return Results.Conflict(new { Message = ex.Message }); }
    catch (Exception ex) when (ex is InvalidDataException or ArgumentException or OverflowException)
    { return Results.BadRequest(new { Message = ex.Message }); }
});
app.MapGet("/api/2/games/{id:guid}", (Guid id) =>
{
    if (!episodeTwoSessions.TryGetValue(id, out var session)) return Results.NotFound();
    try { return Results.Ok(EpisodeTwoSessionResponse(id, session)); }
    catch (NotSupportedException ex) { return Results.Conflict(new { Message = ex.Message }); }
});
app.MapGet("/api/2/games/{id:guid}/save", (Guid id) =>
{
    if (!episodeTwoSessions.TryGetValue(id, out var session)) return Results.NotFound();
    try { return Results.File(session.EncodeApplicationSave(), "application/octet-stream", "castle2.sav"); }
    catch (NotSupportedException ex) { return Results.Conflict(new { Message = ex.Message }); }
    catch (InvalidDataException ex) { return Results.Conflict(new { Message = ex.Message }); }
});
app.MapPost("/api/2/games/{id:guid}/door", SiteAction);
app.MapPost("/api/2/games/{id:guid}/site", SiteAction);
IResult SiteAction(Guid id, ushort action, int x, int y)
{
    if (!episodeTwoSessions.TryGetValue(id, out var session)) return Results.NotFound();
    try { return Results.Ok(session.SiteAction(action, x, y)); }
    catch (ArgumentException ex) { return Results.BadRequest(new { Message = ex.Message }); }
    catch (InvalidOperationException ex) { return Results.Conflict(new { Message = ex.Message }); }
    catch (NotSupportedException ex) { return Results.Conflict(new { Message = ex.Message }); }
}
app.MapGet("/api/2/games/{id:guid}/look", (Guid id, int x, int y) =>
{
    if (!episodeTwoSessions.TryGetValue(id, out var session)) return Results.NotFound();
    try { return Results.Ok(session.Look(x, y)); }
    catch (ArgumentException ex) { return Results.BadRequest(new { Message = ex.Message }); }
    catch (NotSupportedException ex) { return Results.Conflict(new { Message = ex.Message }); }
});
app.MapGet("/api/2/games/{id:guid}/scene", (Guid id) =>
{
    if (!episodeTwoSessions.TryGetValue(id, out var session)) return Results.NotFound();
    try { return Results.Ok(session.Scene()); }
    catch (NotSupportedException ex) { return Results.Conflict(new { Message = ex.Message }); }
});
app.MapPost("/api/2/games/{id:guid}/character/name", (Guid id, JsonElement request) =>
{
    if (!episodeTwoSessions.TryGetValue(id, out var session)) return Results.NotFound();
    if (request.ValueKind != JsonValueKind.String) return Results.BadRequest(new { Message = "Supply a character name." });
    try { return Results.Ok(session.Rename(request.GetString()!)); }
    catch (InvalidOperationException ex) { return Results.Conflict(new { Message = ex.Message }); }
    catch (ArgumentException ex) { return Results.BadRequest(new { Message = ex.Message }); }
});
app.MapPost("/api/2/games/{id:guid}/move", (Guid id, EpisodeTwoMove request) =>
{
    if (!episodeTwoSessions.TryGetValue(id, out var session)) return Results.NotFound();
    try { return Results.Ok(request.Run ? session.RunStep(request.Action, request.StopOnSpecial) : session.Move(request.Action)); }
    catch (NotSupportedException ex) { return Results.Conflict(new { Message = ex.Message }); }
    catch (ArgumentException ex) { return Results.BadRequest(new { Message = ex.Message }); }
});
app.MapPost("/api/2/games/{id:guid}/items/get", (Guid id) =>
{
    if (!episodeTwoSessions.TryGetValue(id, out var session)) return Results.NotFound();
    try { return Results.Ok(session.Pickup()); }
    catch (NotSupportedException ex) { return Results.Conflict(new { Message = ex.Message }); }
});
app.MapPost("/api/2/games/{id:guid}/items/take-to-free-hand", (Guid id) =>
{
    if (!episodeTwoSessions.TryGetValue(id, out var session)) return Results.NotFound();
    try { return Results.Ok(session.TakeFloorItemToFreeHand()); }
    catch (NotSupportedException ex) { return Results.Conflict(new { Message = ex.Message }); }
});
app.MapPost("/api/2/games/{id:guid}/merchant/identify", (Guid id, GamePurchase request) =>
{
    if (!episodeTwoSessions.TryGetValue(id, out var session)) return Results.NotFound();
    try { return Results.Ok(session.IdentifyAtSage(request.Handle)); }
    catch (ArgumentException ex) { return Results.BadRequest(new { Message = ex.Message }); }
    catch (NotSupportedException ex) { return Results.Conflict(new { Message = ex.Message }); }
});
app.MapPost("/api/2/games/{id:guid}/merchant/sell", (Guid id, GamePurchase request) =>
{
    if (!episodeTwoSessions.TryGetValue(id, out var session)) return Results.NotFound();
    try { return Results.Ok(session.Sell(request.Handle)); }
    catch (ArgumentException ex) { return Results.BadRequest(new { Message = ex.Message }); }
    catch (NotSupportedException ex) { return Results.Conflict(new { Message = ex.Message }); }
});
app.MapPost("/api/2/games/{id:guid}/merchant/buy", (Guid id, GamePurchase request) =>
{
    if (!episodeTwoSessions.TryGetValue(id, out var session)) return Results.NotFound();
    try { return Results.Ok(session.Buy(request.Handle)); }
    catch (ArgumentException ex) { return Results.BadRequest(new { Message = ex.Message }); }
    catch (NotSupportedException ex) { return Results.Conflict(new { Message = ex.Message }); }
});
app.MapPost("/api/2/games/{id:guid}/items/use", (Guid id, EpisodeTwoUse request) =>
{
    if (!episodeTwoSessions.TryGetValue(id, out var session)) return Results.NotFound();
    try { return Results.Ok(session.Use(request.Handle, request.TargetHandle)); }
    catch (ArgumentException ex) { return Results.BadRequest(new { Message = ex.Message }); }
    catch (NotSupportedException ex) { return Results.Conflict(new { Message = ex.Message }); }
});
app.MapPost("/api/2/games/{id:guid}/items/equip", (Guid id, GamePurchase request) =>
{
    if (!episodeTwoSessions.TryGetValue(id, out var session)) return Results.NotFound();
    try { return Results.Ok(session.Equip(request.Handle, request.Slot)); }
    catch (ArgumentException ex) { return Results.BadRequest(new { Message = ex.Message }); }
    catch (NotSupportedException ex) { return Results.Conflict(new { Message = ex.Message }); }
});
app.MapPost("/api/2/games/{id:guid}/items/unequip", (Guid id, GameEquipmentSlot request) =>
{
    if (!episodeTwoSessions.TryGetValue(id, out var session)) return Results.NotFound();
    try { return Results.Ok(session.Unequip(request.Slot)); }
    catch (ArgumentException ex) { return Results.BadRequest(new { Message = ex.Message }); }
    catch (NotSupportedException ex) { return Results.Conflict(new { Message = ex.Message }); }
});
app.MapPost("/api/2/games/{id:guid}/items/target", (Guid id, GameMapTarget request) =>
{
    if (!episodeTwoSessions.TryGetValue(id, out var session)) return Results.NotFound();
    if (request.X is not int x || request.Y is not int y) return Results.BadRequest(new { Message = "Choose a map tile for the pending item." });
    try { return Results.Ok(session.CompleteClairvoyanceTarget(x, y)); }
    catch (ArgumentException ex) { return Results.BadRequest(new { Message = ex.Message }); }
    catch (NotSupportedException ex) { return Results.Conflict(new { Message = ex.Message }); }
});
app.MapPost("/api/2/games/{id:guid}/items/cancel", (Guid id) =>
{
    if (!episodeTwoSessions.TryGetValue(id, out var session)) return Results.NotFound();
    try { return Results.Ok(session.CancelClairvoyanceTarget()); }
    catch (ArgumentException ex) { return Results.BadRequest(new { Message = ex.Message }); }
    catch (NotSupportedException ex) { return Results.Conflict(new { Message = ex.Message }); }
});
app.MapPost("/api/2/games/{id:guid}/spells/target", (Guid id, GameMapTarget request) =>
{
    if (!episodeTwoSessions.TryGetValue(id, out var session)) return Results.NotFound();
    if (request.X is not int x || request.Y is not int y) return Results.BadRequest(new { Message = "Choose a map tile for the pending spell." });
    try { return Results.Ok(session.CompleteSpellTarget(x, y)); }
    catch (ArgumentException ex) { return Results.BadRequest(new { Message = ex.Message }); }
    catch (NotSupportedException ex) { return Results.Conflict(new { Message = ex.Message }); }
});
app.MapPost("/api/2/games/{id:guid}/spells/cancel", (Guid id) =>
{
    if (!episodeTwoSessions.TryGetValue(id, out var session)) return Results.NotFound();
    try { return Results.Ok(session.CancelSpellTarget()); }
    catch (ArgumentException ex) { return Results.BadRequest(new { Message = ex.Message }); }
    catch (NotSupportedException ex) { return Results.Conflict(new { Message = ex.Message }); }
});
app.MapPost("/api/2/games/{id:guid}/spells/cast", (Guid id, GameSpellChoice request) =>
{
    if (!episodeTwoSessions.TryGetValue(id, out var session)) return Results.NotFound();
    if (request.Index is not int index) return Results.BadRequest(new { Message = "Choose a learned spell." });
    try { return Results.Ok(session.CastSpell(index, request.Handle, request.ContinueOverdraw)); }
    catch (ArgumentException ex) { return Results.BadRequest(new { Message = ex.Message }); }
    catch (NotSupportedException ex) { return Results.Conflict(new { Message = ex.Message }); }
});
app.MapPost("/api/2/games/{id:guid}/spells/learn", (Guid id, GameSpellChoice request) =>
{
    if (!episodeTwoSessions.TryGetValue(id, out var session)) return Results.NotFound();
    if (request.Index is not int index) return Results.BadRequest(new { Message = "Choose an offered spell." });
    try { return Results.Ok(session.ChooseLevelUpSpell(index)); }
    catch (ArgumentException ex) { return Results.BadRequest(new { Message = ex.Message }); }
    catch (NotSupportedException ex) { return Results.Conflict(new { Message = ex.Message }); }
});
app.MapPost("/api/2/games/{id:guid}/story/advance", (Guid id) =>
{
    if (!episodeTwoSessions.TryGetValue(id, out var session)) return Results.NotFound();
    try { return Results.Ok(session.AdvanceStory()); }
    catch (NotSupportedException ex) { return Results.Conflict(new { Message = ex.Message }); }
    catch (ArgumentException ex) { return Results.BadRequest(new { Message = ex.Message }); }
});
app.MapGet("/api/games/{id:guid}/save", (Guid id) =>
{
    if (!sessions.TryGetValue(id, out var session)) return Results.NotFound();
    try { return Results.File(session.EncodeApplicationSave(), "application/octet-stream", "castle1.sav"); }
    catch (NotSupportedException ex) { return Results.Conflict(new { Message = ex.Message }); }
    catch (InvalidDataException ex) { return Results.Conflict(new { Message = ex.Message }); }
});
app.MapPost("/api/games/load", async (HttpRequest request) =>
{
    var (bytes, error) = await ReadBoundedBody(request, "Choose a native application-save file.");
    if (error is not null) return error;
    try
    {
        ApplicationLoadContext? context = null;
        if (request.Query.TryGetValue("currentGameId", out var currentGame))
        {
            if (!Guid.TryParse(currentGame.ToString(), out Guid currentId)) return Results.BadRequest(new { Message = "Invalid current game." });
            if (!sessions.TryGetValue(currentId, out var current)) return Results.NotFound();
            context = current.CaptureApplicationLoadContext();
        }
        uint seed = context?.RandomState ?? StartupClockRules.Sample(() => timeProvider.GetLocalNow().DateTime, startupTimeZone);
        var session = OpeningGameSession.RestoreApplicationSave(games[0], bytes!, seed, timeProvider: timeProvider,
            startupTimeZone: startupTimeZone, animationTimeProvider: TimeProvider.System, loadContext: context);
        session.BindHighScoreStore(scoreStore);
        Guid id = Guid.NewGuid(); var response = SessionResponse(id, session);
        sessions[id] = session;
        return Results.Ok(response);
    }
    catch (NotSupportedException ex) { return Results.Conflict(new { Message = ex.Message }); }
    catch (Exception ex) when (ex is InvalidDataException or ArgumentException or OverflowException)
    { return Results.BadRequest(new { Message = ex.Message }); }
});
app.MapGet("/api/games/{id:guid}/scene", (Guid id) =>
{
    if (!sessions.TryGetValue(id, out var session)) return Results.NotFound();
    try
    {
        var (scene, state) = session.ResolveScene();
        return Results.Ok(new { scene.Scene,scene.Operations,scene.Assets,scene.Brushes,scene.Limitations,State=state });
    }
    catch (NotSupportedException ex) { return Results.Conflict(new { Message = ex.Message }); }
});
app.MapPost("/api/games/{id:guid}/scores", (Guid id, HighScoreAction request) =>
{
    if (!sessions.TryGetValue(id,out var session)) return Results.NotFound();
    try { return Results.Ok(session.ResolveHighScores(request.Action)); }
    catch (ArgumentException ex) { return Results.BadRequest(new { Message=ex.Message }); }
    catch (NotSupportedException ex) { return Results.Conflict(new { Message=ex.Message }); }
});
app.MapPost("/api/games/{id:guid}/inventory/sort", (Guid id) =>
{
    if (!sessions.TryGetValue(id,out var session)) return Results.NotFound();
    try { return Results.Ok(session.SortPack()); }
    catch (NotSupportedException ex) { return Results.Conflict(new { Message=ex.Message }); }
});
app.MapPost("/api/games/{id:guid}/items/free-hand", (Guid id) =>
{
    if (!sessions.TryGetValue(id, out var session)) return Results.NotFound();
    try { return Results.Ok(session.TakeFloorItemToFreeHand()); }
    catch (NotSupportedException ex) { return Results.Conflict(new { Message = ex.Message }); }
});
app.MapPost("/api/games/{id:guid}/items/get", (Guid id) =>
{
    if (!sessions.TryGetValue(id, out var session)) return Results.NotFound();
    try { return Results.Ok(session.Pickup()); }
    catch (NotSupportedException ex) { return Results.Conflict(new { Message = ex.Message }); }
});
app.MapPost("/api/games/{id:guid}/character", (Guid id) =>
{
    if (!sessions.TryGetValue(id, out var session)) return Results.NotFound();
    try { return Results.Ok(session.OpenCharacterDetails()); }
    catch (NotSupportedException ex) { return Results.Conflict(new { Message = ex.Message }); }
});
app.MapPost("/api/games/{id:guid}/character/attributes", (Guid id) =>
{
    if (!sessions.TryGetValue(id, out var session)) return Results.NotFound();
    try { return Results.Ok(session.OpenCharacterAttributes()); }
    catch (ArgumentException ex) { return Results.BadRequest(new { Message = ex.Message }); }
    catch (NotSupportedException ex) { return Results.Conflict(new { Message = ex.Message }); }
});
app.MapPost("/api/games/{id:guid}/character/attributes/close", (Guid id) =>
{
    if (!sessions.TryGetValue(id, out var session)) return Results.NotFound();
    try { return Results.Ok(session.CloseCharacterAttributes()); }
    catch (ArgumentException ex) { return Results.BadRequest(new { Message = ex.Message }); }
});
app.MapPost("/api/games/{id:guid}/character/resolve", (Guid id, JsonElement request) =>
{
    if (!sessions.TryGetValue(id, out var session)) return Results.NotFound();
    if (request.ValueKind != JsonValueKind.Object || !request.TryGetProperty("text", out var text) ||
        text.ValueKind is not (JsonValueKind.String or JsonValueKind.Null))
        return Results.BadRequest(new { Message = "Supply a character name or null to cancel." });
    try { return Results.Ok(session.ResolveCharacterDetails(text.ValueKind == JsonValueKind.Null ? null : text.GetString())); }
    catch (ArgumentException ex) { return Results.BadRequest(new { Message = ex.Message }); }
    catch (NotSupportedException ex) { return Results.Conflict(new { Message = ex.Message }); }
});
app.MapPost("/api/games/{id:guid}/spells/menu", (Guid id) =>
{
    if (!sessions.TryGetValue(id, out var session)) return Results.NotFound();
    try { return Results.Ok(session.OpenSpellMenu()); }
    catch (NotSupportedException ex) { return Results.Conflict(new { Message = ex.Message }); }
});
app.MapPost("/api/games/{id:guid}/spells/menu/assign", (Guid id, JsonElement request) =>
{
    if (!sessions.TryGetValue(id, out var session)) return Results.NotFound();
    if (request.ValueKind != JsonValueKind.Object || !request.TryGetProperty("slot", out var slot) || slot.ValueKind != JsonValueKind.Number || !slot.TryGetInt32(out int key) ||
        !request.TryGetProperty("spellIndex", out var spell) || spell.ValueKind != JsonValueKind.Null && (spell.ValueKind != JsonValueKind.Number || !spell.TryGetInt32(out _)))
        return Results.BadRequest(new { Message = "Choose a shortcut slot and a learned spell, or null for none." });
    try { return Results.Ok(session.AssignSpellShortcut(key,spell.ValueKind == JsonValueKind.Null ? null : spell.GetInt32())); }
    catch (ArgumentException ex) { return Results.BadRequest(new { Message = ex.Message }); }
    catch (NotSupportedException ex) { return Results.Conflict(new { Message = ex.Message }); }
});
app.MapPost("/api/games/{id:guid}/spells/menu/close", (Guid id) =>
{
    if (!sessions.TryGetValue(id, out var session)) return Results.NotFound();
    try { return Results.Ok(session.CloseSpellMenu()); }
    catch (ArgumentException ex) { return Results.BadRequest(new { Message = ex.Message }); }
    catch (NotSupportedException ex) { return Results.Conflict(new { Message = ex.Message }); }
});
app.MapPost("/api/games/{id:guid}/options", (Guid id) =>
{
    if (!sessions.TryGetValue(id, out var session)) return Results.NotFound();
    try { return Results.Ok(session.OpenGameplayOptions()); }
    catch (NotSupportedException ex) { return Results.Conflict(new { Message = ex.Message }); }
});
app.MapPost("/api/games/{id:guid}/options/resolve", (Guid id, JsonElement request) =>
{
    if (!sessions.TryGetValue(id, out var session)) return Results.NotFound();
    if (request.ValueKind != JsonValueKind.Object || !request.TryGetProperty("checks", out var checks) ||
        checks.ValueKind != JsonValueKind.Array || checks.GetArrayLength() != 7 ||
        checks.EnumerateArray().Any(value => value.ValueKind is not (JsonValueKind.True or JsonValueKind.False)))
        return Results.BadRequest(new { Message = "Supply all seven original options as booleans." });
    try { return Results.Ok(session.ResolveGameplayOptions(checks.EnumerateArray().Select(value => value.GetBoolean()).ToArray())); }
    catch (ArgumentException ex) { return Results.BadRequest(new { Message = ex.Message }); }
    catch (NotSupportedException ex) { return Results.Conflict(new { Message = ex.Message }); }
});
app.MapPost("/api/games/{id:guid}/items/name", (Guid id, GamePurchase request) =>
{
    if (!sessions.TryGetValue(id, out var session)) return Results.NotFound();
    try { return Results.Ok(session.BeginNameObject(request.Handle)); }
    catch (ArgumentException ex) { return Results.BadRequest(new { Message = ex.Message }); }
    catch (NotSupportedException ex) { return Results.Conflict(new { Message = ex.Message }); }
});
app.MapPost("/api/games/{id:guid}/items/name/resolve", (Guid id, JsonElement request) =>
{
    if (!sessions.TryGetValue(id, out var session)) return Results.NotFound();
    if (request.ValueKind != JsonValueKind.Object || !request.TryGetProperty("text", out var text) ||
        text.ValueKind is not (JsonValueKind.String or JsonValueKind.Null))
        return Results.BadRequest(new { Message = "Enter a name or explicitly cancel with null." });
    try { return Results.Ok(session.ResolveNameObject(text.ValueKind == JsonValueKind.Null ? null : text.GetString())); }
    catch (ArgumentException ex) { return Results.BadRequest(new { Message = ex.Message }); }
    catch (NotSupportedException ex) { return Results.Conflict(new { Message = ex.Message }); }
});
app.MapPost("/api/games/{id:guid}/items/use", (Guid id, GameItemUse request) =>
{
    if (!sessions.TryGetValue(id, out var session)) return Results.NotFound();
    try
    {
        if (request.SelectionIndex is not null && request.Handle is not null) return Results.BadRequest(new { Message = "Specify one original Use-menu selection." });
        if (request.SelectionIndex is ushort selection) return Results.Ok(session.UseSelection(selection));
        if (request.Handle is ushort handle) return Results.Ok(session.Use(handle));
        return Results.BadRequest(new { Message = "Select an original Use-menu entry." });
    }
    catch (ArgumentException ex) { return Results.BadRequest(new { Message = ex.Message }); }
    catch (NotSupportedException ex) { return Results.Conflict(new { Message = ex.Message }); }
});
app.MapPost("/api/games/{id:guid}/items/quantity/resolve", (Guid id, JsonElement request) =>
{
    if (!sessions.TryGetValue(id, out var session)) return Results.NotFound();
    if (request.ValueKind != JsonValueKind.Object || !request.TryGetProperty("text", out var text) ||
        text.ValueKind is not (JsonValueKind.String or JsonValueKind.Null))
        return Results.BadRequest(new { Message = "Enter quantity text or explicitly cancel with null." });
    try { return Results.Ok(session.ResolveQuantitySelection(text.ValueKind == JsonValueKind.Null ? null : text.GetString())); }
    catch (ArgumentException ex) { return Results.BadRequest(new { Message = ex.Message }); }
    catch (NotSupportedException ex) { return Results.Conflict(new { Message = ex.Message }); }
});
app.MapPost("/api/games/{id:guid}/items/transfer", (Guid id, GameItemTransfer request) =>
{
    if (!sessions.TryGetValue(id, out var session)) return Results.NotFound();
    try { return Results.Ok(session.TransferItem(request.Handle, request.Destination, request.Slot)); }
    catch (ArgumentException ex) { return Results.BadRequest(new { Message = ex.Message }); }
    catch (NotSupportedException ex) { return Results.Conflict(new { Message = ex.Message }); }
});
app.MapPost("/api/games/{id:guid}/items/drop", (Guid id, GamePurchase request) =>
{
    if (!sessions.TryGetValue(id, out var session)) return Results.NotFound();
    try { return Results.Ok(session.Drop(request.Handle)); }
    catch (ArgumentException ex) { return Results.BadRequest(new { Message = ex.Message }); }
    catch (NotSupportedException ex) { return Results.Conflict(new { Message = ex.Message }); }
    catch (InvalidDataException ex) { return Results.Conflict(new { Message = ex.Message }); }
});
app.MapPost("/api/games/{id:guid}/items/container/open", (Guid id, GamePurchase request) =>
{
    if (!sessions.TryGetValue(id, out var session)) return Results.NotFound();
    try { return Results.Ok(session.OpenContainer(request.Handle)); }
    catch (ArgumentException ex) { return Results.BadRequest(new { Message = ex.Message }); }
    catch (NotSupportedException ex) { return Results.Conflict(new { Message = ex.Message }); }
    catch (InvalidDataException ex) { return Results.Conflict(new { Message = ex.Message }); }
});
app.MapPost("/api/games/{id:guid}/items/container/close", (Guid id) =>
{
    if (!sessions.TryGetValue(id, out var session)) return Results.NotFound();
    try { return Results.Ok(session.CloseContainer()); }
    catch (NotSupportedException ex) { return Results.Conflict(new { Message = ex.Message }); }
});
app.MapPost("/api/games/{id:guid}/items/container/back", (Guid id) =>
{
    if (!sessions.TryGetValue(id, out var session)) return Results.NotFound();
    try { return Results.Ok(session.BackContainer()); }
    catch (ArgumentException ex) { return Results.BadRequest(new { Message = ex.Message }); }
    catch (NotSupportedException ex) { return Results.Conflict(new { Message = ex.Message }); }
    catch (InvalidDataException ex) { return Results.Conflict(new { Message = ex.Message }); }
});
app.MapPost("/api/games/{id:guid}/items/container/take", (Guid id, GamePurchase request) =>
{
    if (!sessions.TryGetValue(id, out var session)) return Results.NotFound();
    try { return Results.Ok(session.TakeFromContainer(request.Handle)); }
    catch (ArgumentException ex) { return Results.BadRequest(new { Message = ex.Message }); }
    catch (NotSupportedException ex) { return Results.Conflict(new { Message = ex.Message }); }
    catch (InvalidDataException ex) { return Results.Conflict(new { Message = ex.Message }); }
});
app.MapPost("/api/games/{id:guid}/fountain/drink", (Guid id) =>
{
    if (!sessions.TryGetValue(id, out var session)) return Results.NotFound();
    try { return Results.Ok(session.DrinkFromFountain()); }
    catch (NotSupportedException ex) { return Results.Conflict(new { Message = ex.Message }); }
});
app.MapPost("/api/games/{id:guid}/run", (Guid id, GameMove request) =>
{
    if (!sessions.TryGetValue(id, out var session)) return Results.NotFound();
    try { return Results.Ok(session.Run(request.Action)); }
    catch (NotSupportedException ex) { return Results.Conflict(new { Message = ex.Message }); }
    catch (ArgumentException ex) { return Results.BadRequest(new { Message = ex.Message }); }
});
app.MapPost("/api/games/{id:guid}/move", (Guid id, GamePlayerMove request) =>
{
    if (!sessions.TryGetValue(id, out var session)) return Results.NotFound();
    try
    {
        if (request.ClientX.HasValue != request.ClientY.HasValue) throw new ArgumentException("Supply both cursor client coordinates.");
        if (request.Regenerate && request.ClientX.HasValue) throw new ArgumentException("Regeneration requires a stair action.");
        if (request.RestRequestId.HasValue && (request.Action is not (59 or 80) || request.ClientX.HasValue || request.Regenerate))
            throw new ArgumentException("Rest request identity requires a rest action.");
        if (request.RestRequestId is Guid restId) return Results.Ok(session.MoveWithInterruptibleRest(request.Action, restId));
        return Results.Ok(request.ClientX is short x && request.ClientY is short y ?
            session.MoveTargetCursor(request.Action, x, y) : session.MovePlayerInput(request.Action, request.Regenerate));
    }
    catch (NotSupportedException ex) { return Results.Conflict(new { Message = ex.Message }); }
    catch (ArgumentException ex) { return Results.BadRequest(new { Message = ex.Message }); }
});
app.MapPost("/api/games/{id:guid}/rest/interrupt", (Guid id, GameRestInterrupt request) =>
    sessions.TryGetValue(id, out var session) ? Results.Ok(new { accepted = session.InterruptRest(request.RequestId) }) : Results.NotFound());
app.MapPost("/api/games/{id:guid}/door", (Guid id, GameDoorInteraction request) =>
{
    if (!sessions.TryGetValue(id, out var session)) return Results.NotFound();
    try { return Results.Ok(session.InteractDoor(request.Action, request.X, request.Y)); }
    catch (NotSupportedException ex) { return Results.Conflict(new { Message = ex.Message }); }
    catch (ArgumentException ex) { return Results.BadRequest(new { Message = ex.Message }); }
});
app.MapPost("/api/games/{id:guid}/traps/disarm", (Guid id, GameMapTarget request) =>
{
    if (!sessions.TryGetValue(id, out var session)) return Results.NotFound();
    try { return Results.Ok(session.BeginDisarm(request.X, request.Y)); }
    catch (NotSupportedException ex) { return Results.Conflict(new { Message = ex.Message }); }
    catch (ArgumentException ex) { return Results.BadRequest(new { Message = ex.Message }); }
});
app.MapPost("/api/games/{id:guid}/traps/disarm/target", (Guid id, GameMapTarget request) =>
{
    if (!sessions.TryGetValue(id, out var session)) return Results.NotFound();
    if (request.X is not int x || request.Y is not int y) return Results.BadRequest(new { Message = "Select a trap target." });
    try { return Results.Ok(session.ResolveDisarm(x, y)); }
    catch (NotSupportedException ex) { return Results.Conflict(new { Message = ex.Message }); }
    catch (ArgumentException ex) { return Results.BadRequest(new { Message = ex.Message }); }
});
app.MapPost("/api/games/{id:guid}/traps/disarm/cancel", (Guid id) =>
{
    if (!sessions.TryGetValue(id, out var session)) return Results.NotFound();
    try { return Results.Ok(session.CancelDisarm()); }
    catch (NotSupportedException ex) { return Results.Conflict(new { Message = ex.Message }); }
    catch (ArgumentException ex) { return Results.BadRequest(new { Message = ex.Message }); }
});
app.MapPost("/api/games/{id:guid}/examine", (Guid id) =>
{
    if (!sessions.TryGetValue(id, out var session)) return Results.NotFound();
    try { return Results.Ok(session.BeginExamine()); }
    catch (NotSupportedException ex) { return Results.Conflict(new { Message = ex.Message }); }
    catch (ArgumentException ex) { return Results.BadRequest(new { Message = ex.Message }); }
});
app.MapPost("/api/games/{id:guid}/examine/target", (Guid id, GameMapTarget request) =>
{
    if (!sessions.TryGetValue(id, out var session)) return Results.NotFound();
    if (request.X is not int x || request.Y is not int y) return Results.BadRequest(new { Message = "Select a map target." });
    try { return Results.Ok(session.ResolveExamine(x, y)); }
    catch (NotSupportedException ex) { return Results.Conflict(new { Message = ex.Message }); }
    catch (ArgumentException ex) { return Results.BadRequest(new { Message = ex.Message }); }
});
app.MapPost("/api/games/{id:guid}/examine/cancel", (Guid id) =>
{
    if (!sessions.TryGetValue(id, out var session)) return Results.NotFound();
    try { return Results.Ok(session.CancelExamine()); }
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
app.MapPost("/api/games/{id:guid}/merchant/buy/resolve", (Guid id, GameIdentificationConfirmation request) =>
{
    if (!sessions.TryGetValue(id, out var session)) return Results.NotFound();
    if (request.Proceed is null) return Results.BadRequest(new { Message = "Choose Yes or No." });
    try { return Results.Ok(session.ResolvePurchase(request.Proceed.Value)); }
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
app.MapPost("/api/games/{id:guid}/merchant/identify", (Guid id, GamePurchase request) =>
{
    if (!sessions.TryGetValue(id, out var session)) return Results.NotFound();
    try { return Results.Ok(session.Identify(request.Handle)); }
    catch (ArgumentException ex) { return Results.BadRequest(new { Message = ex.Message }); }
    catch (NotSupportedException ex) { return Results.Conflict(new { Message = ex.Message }); }
});
app.MapPost("/api/games/{id:guid}/merchant/sale/resolve", (Guid id, GameIdentificationConfirmation request) =>
{
    if (!sessions.TryGetValue(id, out var session)) return Results.NotFound();
    if (request.Proceed is null) return Results.BadRequest(new { Message = "Choose Yes or No." });
    try { return Results.Ok(session.ResolveJunkSale(request.Proceed.Value)); }
    catch (ArgumentException ex) { return Results.BadRequest(new { Message = ex.Message }); }
    catch (NotSupportedException ex) { return Results.Conflict(new { Message = ex.Message }); }
});
app.MapPost("/api/games/{id:guid}/merchant/sale/acknowledge", (Guid id) =>
{
    if (!sessions.TryGetValue(id, out var session)) return Results.NotFound();
    try { return Results.Ok(session.AcknowledgeJunkSale()); }
    catch (ArgumentException ex) { return Results.BadRequest(new { Message = ex.Message }); }
    catch (NotSupportedException ex) { return Results.Conflict(new { Message = ex.Message }); }
});
app.MapPost("/api/games/{id:guid}/merchant/identify/resolve", (Guid id, GameIdentificationConfirmation request) =>
{
    if (!sessions.TryGetValue(id, out var session)) return Results.NotFound();
    if (request.Proceed is null) return Results.BadRequest(new { Message = "Choose Yes or No." });
    try { return Results.Ok(session.ResolveIdentification(request.Proceed.Value)); }
    catch (ArgumentException ex) { return Results.BadRequest(new { Message = ex.Message }); }
});
app.MapPost("/api/games/{id:guid}/merchant/close", (Guid id) =>
{
    if (!sessions.TryGetValue(id, out var session)) return Results.NotFound();
    try { return Results.Ok(session.CloseMerchant()); }
    catch (NotSupportedException ex) { return Results.Conflict(new { Message = ex.Message }); }
    catch (ArgumentException ex) { return Results.BadRequest(new { Message = ex.Message }); }
});
app.MapPost("/api/games/{id:guid}/bank/resolve", (Guid id, GameBankDepositConfirmation request) =>
{
    if (!sessions.TryGetValue(id, out var session)) return Results.NotFound();
    if (request.Proceed is not bool proceed) return Results.BadRequest(new { Message = "Answer the bank deposit question." });
    try { return Results.Ok(session.ResolveBankDeposit(proceed)); }
    catch (ArgumentException ex) { return Results.BadRequest(new { Message = ex.Message }); }
    catch (NotSupportedException ex) { return Results.Conflict(new { Message = ex.Message }); }
});
app.MapPost("/api/games/{id:guid}/bank/close", (Guid id) =>
{
    if (!sessions.TryGetValue(id, out var session)) return Results.NotFound();
    try { return Results.Ok(session.CloseBankDeposit()); }
    catch (ArgumentException ex) { return Results.BadRequest(new { Message = ex.Message }); }
    catch (NotSupportedException ex) { return Results.Conflict(new { Message = ex.Message }); }
});
app.MapPost("/api/games/{id:guid}/church/service", (Guid id, GameChurchService request) =>
{
    if (!sessions.TryGetValue(id, out var session)) return Results.NotFound();
    try { return Results.Ok(session.UseChurchService(request.Id)); }
    catch (ArgumentException ex) { return Results.BadRequest(new { Message = ex.Message }); }
    catch (NotSupportedException ex) { return Results.Conflict(new { Message = ex.Message }); }
});
app.MapPost("/api/games/{id:guid}/church/service/target", (Guid id, GameChurchServiceTarget request) =>
{
    if (!sessions.TryGetValue(id, out var session)) return Results.NotFound();
    try { return Results.Ok(session.ResolveChurchRemoveCurseTarget(request.Handle, request.Submit, request.Proceed)); }
    catch (ArgumentException ex) { return Results.BadRequest(new { Message = ex.Message }); }
    catch (NotSupportedException ex) { return Results.Conflict(new { Message = ex.Message }); }
});
app.MapPost("/api/games/{id:guid}/church/service/confirm", (Guid id, GameChurchConfirmation request) =>
{
    if (!sessions.TryGetValue(id, out var session)) return Results.NotFound();
    if (request.Proceed is not bool proceed) return Results.BadRequest(new { Message = "Choose Yes or No." });
    try { return Results.Ok(session.ResolveChurchServiceConfirmation(proceed)); }
    catch (ArgumentException ex) { return Results.BadRequest(new { Message = ex.Message }); }
    catch (NotSupportedException ex) { return Results.Conflict(new { Message = ex.Message }); }
});
app.MapPost("/api/games/{id:guid}/church/close", (Guid id) =>
{
    if (!sessions.TryGetValue(id, out var session)) return Results.NotFound();
    try { return Results.Ok(session.CloseChurch()); }
    catch (ArgumentException ex) { return Results.BadRequest(new { Message = ex.Message }); }
});
app.MapPost("/api/games/{id:guid}/equipment/equip", (Guid id, GamePurchase request) =>
{
    if (!sessions.TryGetValue(id, out var session)) return Results.NotFound();
    try { return Results.Ok(session.Equip(request.Handle, request.Slot)); }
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
    try { return Results.Ok(session.CastSpell(index, request.Handle)); }
    catch (ArgumentException ex) { return Results.BadRequest(new { Message = ex.Message }); }
    catch (NotSupportedException ex) { return Results.Conflict(new { Message = ex.Message }); }
});
app.MapPost("/api/games/{id:guid}/spells/identify", (Guid id, GameIdentifySelection request) =>
{
    if (!sessions.TryGetValue(id, out var session)) return Results.NotFound();
    if (request.CastId is not Guid castId) return Results.BadRequest(new { Message = "Choose the pending Identify selection." });
    try { return Results.Ok(session.SelectIdentifyItem(castId, request.Handle, request.Submit, request.Proceed)); }
    catch (ArgumentException ex) { return Results.BadRequest(new { Message = ex.Message }); }
    catch (NotSupportedException ex) { return Results.Conflict(new { Message = ex.Message }); }
});
app.MapPost("/api/games/{id:guid}/spells/remove-curse", (Guid id, GameIdentifySelection request) =>
{
    if (!sessions.TryGetValue(id, out var session)) return Results.NotFound();
    if (request.CastId is not Guid castId) return Results.BadRequest(new { Message = "Choose the pending Remove Curse selection." });
    try { return Results.Ok(session.SelectRemoveCurseItem(castId, request.Handle, request.Submit, request.Proceed)); }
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
app.MapPost("/api/games/{id:guid}/story/review", (Guid id) =>
{
    if (!sessions.TryGetValue(id, out var session)) return Results.NotFound();
    try { return Results.Ok(session.OpenStoryReview()); }
    catch (ArgumentException ex) { return Results.BadRequest(new { Message = ex.Message }); }
    catch (NotSupportedException ex) { return Results.Conflict(new { Message = ex.Message }); }
});
app.MapPost("/api/games/{id:guid}/story/review/select", (Guid id, GameReviewSelection request) =>
{
    if (!sessions.TryGetValue(id, out var session)) return Results.NotFound();
    try { return Results.Ok(session.SelectReviewStory(request.Index)); }
    catch (ArgumentException ex) { return Results.BadRequest(new { Message = ex.Message }); }
    catch (NotSupportedException ex) { return Results.Conflict(new { Message = ex.Message }); }
});
app.MapPost("/api/games/{id:guid}/story/review/view", (Guid id) =>
{
    if (!sessions.TryGetValue(id, out var session)) return Results.NotFound();
    try { return Results.Ok(session.ViewReviewStory()); }
    catch (ArgumentException ex) { return Results.BadRequest(new { Message = ex.Message }); }
    catch (NotSupportedException ex) { return Results.Conflict(new { Message = ex.Message }); }
});
app.MapPost("/api/games/{id:guid}/story/review/text/next", (Guid id, GameReviewWindow request) =>
{
    if (!sessions.TryGetValue(id, out var session)) return Results.NotFound();
    try { return Results.Ok(session.NextReviewText(request.WindowId)); }
    catch (ArgumentException ex) { return Results.BadRequest(new { Message = ex.Message }); }
    catch (NotSupportedException ex) { return Results.Conflict(new { Message = ex.Message }); }
});
app.MapPost("/api/games/{id:guid}/story/review/text/close", (Guid id, GameReviewClose request) =>
{
    if (!sessions.TryGetValue(id, out var session)) return Results.NotFound();
    if (request.Done is null) return Results.BadRequest(new { Message = "Provide the text window close response." });
    try { return Results.Ok(session.CloseReviewText(request.WindowId, request.Done.Value)); }
    catch (ArgumentException ex) { return Results.BadRequest(new { Message = ex.Message }); }
    catch (NotSupportedException ex) { return Results.Conflict(new { Message = ex.Message }); }
});
app.MapPost("/api/games/{id:guid}/story/review/close", (Guid id) =>
{
    if (!sessions.TryGetValue(id, out var session)) return Results.NotFound();
    try { return Results.Ok(session.CloseStoryReview()); }
    catch (ArgumentException ex) { return Results.BadRequest(new { Message = ex.Message }); }
    catch (NotSupportedException ex) { return Results.Conflict(new { Message = ex.Message }); }
});
app.MapPost("/api/games/{id:guid}/story/text/next", (Guid id, GameReviewWindow request) =>
{
    if (!sessions.TryGetValue(id, out var session)) return Results.NotFound();
    try { return Results.Ok(session.NextStoryText(request.WindowId)); }
    catch (ArgumentException ex) { return Results.BadRequest(new { Message = ex.Message }); }
    catch (NotSupportedException ex) { return Results.Conflict(new { Message = ex.Message }); }
});
app.MapPost("/api/games/{id:guid}/story/text/close", (Guid id, GameReviewClose request) =>
{
    if (!sessions.TryGetValue(id, out var session)) return Results.NotFound();
    if (request.Done is null) return Results.BadRequest(new { Message = "Provide the text window close response." });
    try { return Results.Ok(session.CloseStoryText(request.WindowId, request.Done.Value)); }
    catch (ArgumentException ex) { return Results.BadRequest(new { Message = ex.Message }); }
    catch (NotSupportedException ex) { return Results.Conflict(new { Message = ex.Message }); }
});
app.MapPost("/api/games/{id:guid}/story/close", (Guid id) =>
{
    if (!sessions.TryGetValue(id, out var session)) return Results.NotFound();
    try { return Results.Ok(session.CloseStory()); }
    catch (ArgumentException ex) { return Results.BadRequest(new { Message = ex.Message }); }
    catch (NotSupportedException ex) { return Results.Conflict(new { Message = ex.Message }); }
});
app.MapPost("/api/games/{id:guid}/story/ending", (Guid id, GameEndingResult request) =>
{
    if (!sessions.TryGetValue(id, out var session)) return Results.NotFound();
    if (request.Result is not int result) return Results.BadRequest(new { Message = "Provide the native ending response." });
    try { return Results.Ok(session.ResolvePartOneEnding(result)); }
    catch (ArgumentException ex) { return Results.BadRequest(new { Message = ex.Message }); }
    catch (NotSupportedException ex) { return Results.Conflict(new { Message = ex.Message }); }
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
#if !GAME_DISTRIBUTION
if (Environment.GetEnvironmentVariable("COTW_DEV_STEP_STATE") == "1")
{
    string assemblyPath = Path.GetFullPath(typeof(OpeningGameSession).Assembly.Location);
    string episode1Path = Path.GetFullPath(paths[0]);
    app.MapGet("/__dev/step-config", (HttpContext context) =>
        context.Connection.RemoteIpAddress is { } address && System.Net.IPAddress.IsLoopback(address)
            ? Results.Json(new { utcNow = timeProvider.GetUtcNow(), fixedClock = timeProvider is FixedTimeProvider, startupTimeZone.OffsetSeconds, startupTimeZone.HasDaylight,
                assemblyPath, episode1Path, episode1Sha256 = games[0].Sha256 })
            : Results.NotFound());
    app.MapGet("/__dev/games/{id:guid}/step-state", (HttpContext context, Guid id) =>
    {
        if (context.Connection.RemoteIpAddress is not { } address || !System.Net.IPAddress.IsLoopback(address) || !sessions.TryGetValue(id, out var session))
            return Results.NotFound();
        session.EnableAnimationClockTrace();
        return Results.Json(TurnStepDriver.ExportState(session));
    });
}
#endif
app.Run();
return 0;

public sealed record GameCreation(int[]? Attributes, bool Female, int StartingSpell = 0, int Difficulty = 0);
public sealed record EpisodeTwoGameCreation(int[]? Attributes);
public sealed record EpisodeTwoMove(ushort Action, bool Run = false, bool StopOnSpecial = true);
public sealed record GameMove(ushort Action, short? ClientX = null, short? ClientY = null);
public sealed record GamePlayerMove(ushort Action, short? ClientX = null, short? ClientY = null, bool Regenerate = false, Guid? RestRequestId = null);
public sealed record GameRestInterrupt(Guid RequestId);
public sealed record GameChurchService(ushort Id);
public sealed record GameBankDepositConfirmation(bool? Proceed);
public sealed record GameChurchServiceTarget(ushort? Handle, bool Submit = false, bool? Proceed = null);
public sealed record GameChurchConfirmation(bool? Proceed);
public sealed record GameDoorInteraction(ushort Action, int X, int Y);

public sealed record GameItemUse(ushort? SelectionIndex = null, ushort? Handle = null);
public sealed record GameItemTransfer(ushort Handle, string Destination, ushort? Slot = null);
public sealed record EpisodeTwoUse(ushort Handle, ushort? TargetHandle = null);
public sealed record GamePurchase(ushort Handle, ushort? Slot = null);
public sealed record GameIdentificationConfirmation(bool? Proceed);
public sealed record GameMapTarget(int? X, int? Y);

public sealed record GameEquipmentSlot(ushort Slot);

public sealed record GameSpellChoice(int? Index, ushort? Handle = null, bool? ContinueOverdraw = null);

public sealed record GameCastConfirmation(Guid? CastId, bool? Proceed);
public sealed record GameIdentifySelection(Guid? CastId, ushort? Handle, bool Submit = false, bool? Proceed = null);
public sealed record GameCastFrame(Guid? CastId, int? Sequence);

public sealed record GameSpellTarget(Guid? CastId, int? X, int? Y);
public sealed record GameCastIdentity(Guid? CastId);
public sealed record GameEndingResult(int? Result);
public sealed record GameReviewSelection(int? Index);
public sealed record GameReviewWindow(Guid WindowId);
public sealed record GameReviewClose(Guid WindowId, bool? Done);

#if !GAME_DISTRIBUTION
sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => now.ToUniversalTime();
    public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
}
#endif

record HighScoreAction(string Action);
