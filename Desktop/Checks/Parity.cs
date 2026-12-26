using System.Diagnostics;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using CastleOfTheWinds.Recovery;
using CastleOfTheWinds.Runtime;
using Northkeep;

static class Parity
{
    public static async Task Run(string host)
    {
        var start = new ProcessStartInfo("dotnet")
        {
            ArgumentList = { host, "--source", Path.GetFullPath("castwind") },
            Environment = { ["CASTLE_HTTP_URL"] = "http://127.0.0.1:0", ["Logging__LogLevel__Default"] = "Warning",
                ["Logging__LogLevel__Microsoft.Hosting.Lifetime"] = "Information" },
            RedirectStandardOutput = true
        };
        using var server = Process.Start(start)!;
        try
        {
            var ready = new TaskCompletionSource<Uri>();
            server.OutputDataReceived += (_, e) =>
            {
                const string prefix = "Now listening on: ";
                if (e.Data == null) ready.TrySetException(new Exception("Browser host exited before startup"));
                else if (e.Data.TrimStart().StartsWith(prefix)) ready.TrySetResult(new Uri(e.Data.TrimStart()[prefix.Length..]));
            };
            server.BeginOutputReadLine();
            using var client = new HttpClient { BaseAddress = await ready.Task.WaitAsync(TimeSpan.FromSeconds(20)) };
            var encounter = Encounter.Start(".");
            encounter.ResolveTurn();
            var save = encounter.Save();
            var desktop = OpeningGameSession.Load(new NeImage("castwind/castle1/CASTLE1.EXE"), save, 42);
            using var load = await client.PostAsync("/api/games/load", new ByteArrayContent(save));
            var session = await load.EnsureSuccessStatusCode().Content.ReadFromJsonAsync<JsonObject>();
            string game = "/api/games/" + session["id"];

            async Task Compare(string label)
            {
                var view = desktop.ResolveTurn();
                var browser = await client.GetFromJsonAsync<JsonObject>(game + "/scene");
                var state = JsonSerializer.SerializeToNode(view.State, JsonSerializerOptions.Web);
                if (!JsonNode.DeepEquals(state, browser["state"]))
                    throw new Exception($"State mismatch after {label}");
                var scene = browser["scene"];
                var cells = scene["cells"].AsArray();
                if ((int)scene["width"] != view.Width || (int)scene["height"] != view.Height || cells.Count != view.Cells.Length)
                    throw new Exception($"Map size mismatch after {label}");
                for (int i = 0; i < cells.Count; i++)
                {
                    bool explored = ((int)cells[i]["flags"] & 2) != 0;
                    if ((int)cells[i]["terrain"] != view.Cells[i].Id || explored != view.Cells[i].Explored)
                        throw new Exception($"Tile {i} differs after {label}");
                }
                Console.WriteLine($"PASS browser and desktop state after {label}");
            }

            await Compare("load");
            foreach (string command in new[] { "movement", "melee" })
            {
                const int action = 5; // Step south, then attack the kobold directly south.
                using var move = await client.PostAsJsonAsync(game + "/move", new { action });
                move.EnsureSuccessStatusCode();
                desktop.Step(action);
                await Compare(command);
            }
            var bytes = await client.GetByteArrayAsync(game + "/save");
            if (!bytes.SequenceEqual(desktop.Save())) throw new Exception("Save mismatch after melee");
            Console.WriteLine("PASS identical browser and desktop save bytes");
        }
        finally
        {
            if (!server.HasExited) server.Kill();
            await server.WaitForExitAsync();
        }
    }
}
