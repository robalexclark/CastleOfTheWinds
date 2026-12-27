using Godot;
using CastleOfTheWinds.Runtime;
using System.Collections.Generic;
using System.Linq;
using V = Godot.Vector3;

public partial class Main
{
    readonly Dictionary<string, ArrayMesh> scenery = new();
    readonly List<(MeshInstance3D house, Vector2I door)> houses = new();
    readonly List<Label3D> signs = new();
    static MeshInstance3D Timber(Node3D parent, V position, V size, string tint, bool glow = false) =>
        Shape(parent, new BoxMesh(), position, size, tint, glow);

    MeshInstance3D Prop(string key, V position, System.Action<Node3D> create, Node3D parent = null)
    {
        if (!scenery.TryGetValue(key, out var mesh))
        {
            var body = new Node3D();
            try { create(body); scenery[key] = mesh = BakeFigure(body, building: true); }
            finally { body.Free(); }
        }
        var model = new MeshInstance3D { Mesh = mesh, Position = position };
        (parent ?? terrain).AddChild(model);
        return model;
    }

    static void Longhouse(Node3D h, bool temple, int style)
    {
        const string bark = "3c2828", oak = "84533a", gold = "c48c48";
        string roof = (style % 3) switch { 0 => "325661", 1 => "694139", _ => "434557" };
        Timber(h, new(0, .22f, 0), new(2.57f, .49f, 2.29f), "52505b");
        Timber(h, new(0, .83f, 0), new(2.42f, 1.06f, 2.12f), oak);
        for (int i = -4; i <= 4; i++)
        {
            float x = i * .278f;
            Timber(h, new(x, .97f, 0), new(.262f, 1.89f - Mathf.Abs(x) * .84f, 2.16f), i % 2 == 0 ? "80503a" : "714531");
        }
        for (int s = -1; s <= 1; s += 2)
        {
            Timber(h, new(s * 1.21f, .78f, 0), new(.11f, .87f, 2.16f), bark);
            for (int j = -1; j <= 1; j++)
            {
                Timber(h, new(s * 1.275f, .79f, j * .75f), new(.045f, .37f, .27f), "ffb458", true);
                Timber(h, new(s * 1.31f, .79f, j * .75f), new(.046f, .44f, .036f), bark);
            }
            Timber(h, new(s * .77f, 1.72f, 0), new(2.12f, .11f, 2.8f), bark).RotateZ(-s * .742f);
            Timber(h, new(s * 1.54f, 1.01f, 0), new(.092f, .15f, 2.94f), oak);
            for (int end = -1; end <= 1; end += 2)
            {
                Taper(h, new(1.58f * s, 1.01f, end * 1.41f), new(-.22f * s, 2.64f, end * 1.41f), .083f, .066f, oak);
                Curve(h, new(1.4f * s, 1.14f, end * 1.41f), new(1.68f * s, .88f, end * 1.41f), new(1.82f * s, 1.35f, end * 1.41f), .082f, gold);
                Taper(h, new(1.1f * s, .16f, end * 1.1f), new(1.1f * s, 1.45f, end * 1.1f), .09f, .112f, bark);
                Timber(h, new(.76f * s, .83f, end * 1.09f), new(.32f, .41f, .06f), "fec365", true);
                Timber(h, new(.76f * s, .83f, end * 1.14f), new(.04f, .46f, .04f), bark);
                Timber(h, new(.76f * s, .83f, end * 1.14f), new(.38f, .05f, .04f), bark);
            }
            Timber(h, new(s * .4f, .71f, 1.21f), new(.13f, 1.31f, .16f), bark);
            Curve(h, new(0, 2.35f, 1.04f * s), new(0, 2.27f, 1.82f * s), new(0, 2.98f, 1.61f * s), .118f, gold);
        }
        for (int i = -5; i <= 5; i++)
        {
            float x = i * .20f;
            Timber(h, new(x, 1.49f - Mathf.Abs(x) * .41f, -1.075f), new(.185f, 1.60f - Mathf.Abs(x) * .89f, .13f), i % 2 == 0 ? "81402b" : "724131");
        }
        for (int j = 0; j < 4; j++) Timber(h, new(0, .36f + j * .195f, -1.15f), new(2.24f, .155f, .09f), j % 2 == 0 ? oak : "6b402e");
        for (int k = -1; k <= 1; k++)
        {
            Timber(h, new(k * .68f, .84f, -1.23f), new(.33f, .48f, .07f), "e18940", true);
            Timber(h, new(k * .68f, .84f, -1.28f), new(.04f, .51f, .04f), bark);
            Timber(h, new(k * .68f, .84f, -1.28f), new(.41f, .055f, .04f), bark);
        }
        Timber(h, new(0, .63f, 1.12f), new(.72f, 1.23f, .14f), bark);
        Timber(h, new(0, .53f, 1.21f), new(.51f, .97f, .056f), "895133");
        for (int j = 0; j < 3; j++) Timber(h, new(0, j * .092f, 1.53f - j * .13f), new(1.13f, .12f, .32f), "736668");
        Timber(h, new(0, 2.43f, 0), new(.19f, .18f, 3.1f), bark);
        Timber(h, new(0, 1.31f, 1.23f), new(1.12f, .17f, .12f), gold);
        if (temple)
        {
            Taper(h, new(0, 1.6f, 0), new(0, 3.1f, 0), .59f, .46f, oak, 8);
            Taper(h, new(0, 2.95f, 0), new(0, 4.3f, 0), .81f, .03f, roof, 8);
            Oval(h, new(0, 4.28f, 0), V.One * .18f, gold);
        }
        else
        {
            Timber(h, new(.78f, 1.91f, -.54f), new(.35f, .95f, .34f), "493737");
            for (int i = 0; i < 5; i++)
                Timber(h, new(.78f, 1.99f + .104f * i, -.54f), new(.37f, .098f, .36f), i % 2 == 0 ? "77665a" : "675648");
            Timber(h, new(.78f, 2.48f, -.54f), new(.456f, .08f, .45f), "878281");
            Timber(h, new(.78f, 2.524f, -.54f), new(.28f, .014f, .28f), "1a1315");
        }
    }

    readonly PlaneMesh shingles = new() { Size = new(2.81f, 2.122f) };

    void Roof(MeshInstance3D house, int style)
    {
        var slate = new StandardMaterial3D
        {
            AlbedoTexture = Map("grey_roof_tiles_02"), NormalEnabled = true,
            NormalTexture = Map("grey_roof_tiles_02-n"), Roughness = .66f, Uv1Scale = new(1.3f, 1, 1),
            AlbedoColor = Ink((style % 3) switch { 0 => "8bc6ca", 1 => "f8ba9d", _ => "cad8ee" })
        };
        foreach (int s in new[] { -1, 1 })
        {
            var pitch = new Basis(V.Back, -s * .742f);
            house.AddChild(new MeshInstance3D
            {
                Mesh = shingles, MaterialOverride = slate,
                Position = new V(s * .77f, 1.72f, 0) + pitch.Y * .058f,
                Basis = pitch * new Basis(V.Up, s * Mathf.Pi / 2)
            });
        }
    }

    static void Gate(Node3D gate)
    {
        const string oak = "815137", iron = "39404c", brass = "c39053";
        for (int s = -1; s <= 1; s += 2)
        {
            float x = s * .92f;
            Timber(gate, new(x, .22f, 0), new(.54f, .46f, .58f), "646370");
            Timber(gate, new(x, 1.15f, 0), new(.32f, 1.94f, .36f), oak);
            foreach (float y in new[] { .52f, 1.61f, 2.04f })
                Timber(gate, new(x, y, 0), new(.36f, .09f, .40f), iron);
            Timber(gate, new(x * .78f, 1.64f, 0), new(.14f, .71f, .21f), oak).RotateZ(s * .78f);
            for (int i = 0; i < 4; i++)
                Timber(gate, new(s * (1.18f + .22f * i), .52f, 0), new(.20f, 1.06f, .19f), i % 2 == 0 ? "69412e" : oak);
            Timber(gate, new(s * 1.5f, .89f, 0), new(.91f, .13f, .26f), iron);
            Timber(gate, new(0, 1.91f, s * .185f), V.One * .28f, brass).RotateZ(Mathf.Pi / 4);
        }
        Timber(gate, new(0, 1.91f, 0), new(2.62f, .30f, .33f), oak);
        Timber(gate, new(0, 2.1f, 0), new(2.78f, .11f, .45f), "536271");
    }

    static ArrayMesh Pine()
    {
        using var branches = StoneSurface();
        var rng = new System.Random(83);
        for (int layer = 0; layer < 12; layer++)
        {
            float t = layer / 12f;
            for (int j = 0; j < 7; j++)
            {
                var axis = V.Back.Rotated(V.Up, j * .898f + layer * 2.4f + rng.NextSingle() * .42f);
                var side = axis.Cross(V.Up);
                var stem = V.Up * (.74f + t * 2.3f + rng.NextSingle() * .16f);
                float length = (.7f + .33f * rng.NextSingle()) * (1 - t * .84f);
                var tip = stem + (axis - V.Up * (.63f - t * .43f)) * length;
                var tint = Ink("153330").Lerp(Ink("709590"), t * .72f + .23f * rng.NextSingle());
                for (int k = 0; k < 7; k++)
                {
                    float f = k / 7f;
                    var ridge = stem.Lerp(tip, f);
                    var next = ridge.Lerp(tip, .54f) + V.Up * .045f;
                    foreach (int s in new[] { -1, 1 })
                    {
                        float spread = length * (.28f + rng.NextSingle() * .17f) * (1 - f);
                        var end = ridge + (side * s + axis * 1.2f - V.Up * (rng.NextSingle() + .45f)) * spread;
                        branches.SetColor(tint.Darkened(.39f)); branches.AddVertex(ridge);
                        branches.SetColor(tint); branches.AddVertex(s == 1 ? end : next);
                        branches.AddVertex(s == 1 ? next : end);
                    }
                }
            }
        }
        branches.GenerateNormals();
        branches.Index();
        branches.SetMaterial(new StandardMaterial3D { VertexColorUseAsAlbedo = true, VertexColorIsSrgb = true,
            CullMode = BaseMaterial3D.CullModeEnum.Disabled, Roughness = .98f });
        return branches.Commit();
    }

    void Sign(string text, V p)
    {
        var label = new Label3D
        {
            Text = text,
            Position = p,
            FontSize = 33,
            OutlineSize = 7,
            PixelSize = .0051f,
            Modulate = Ink("ffe6b4"),
            Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
            NoDepthTest = true
        };
        if (Outdoors && text.Length > 26)
        {
            label.Width = 490;
            label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        }
        terrain.AddChild(label); signs.Add(label);
    }
    Vector2I? PickBuilding(Vector2 position, V origin, V ground)
    {
        float pixels = GetViewport().GetVisibleRect().Size.Y / camera.Size;
        foreach (var sign in signs)
        {
            if (!sign.Visible) continue;
            var delta = (camera.UnprojectPosition(sign.Position) - position).Abs();
            // Billboard bounds are cubic, so use the text height to keep nearby paths clickable.
            float height = sign.FontSize * sign.PixelSize * pixels;
            if (sign.AutowrapMode != TextServer.AutowrapMode.Off) height *= 2;
            if (delta.X <= sign.GetAabb().Size.X * .5f * pixels && delta.Y <= height * .7f)
                return new((int)sign.Position.X, (int)sign.Position.Z);
        }
        Vector2I? picked = null;
        foreach (var (house, door) in houses)
        {
            var hit = house.Mesh.GenerateTriangleMesh().IntersectSegment(house.ToLocal(origin), house.ToLocal(ground));
            if (hit.Count == 0) continue;
            ground = house.ToGlobal((V)hit["position"]);
            picked = door;
        }
        return picked;
    }

    void Village(TacticalView map)
    {
        using var turf = StoneSurface();
        using var ground = StoneSurface();
        trail.SetShaderParameter("soil", Map("grass_path_3"));
        trail.SetShaderParameter("soil_normal", Map("grass_path_3-n"));
        trail.SetShaderParameter("heath", Map("mossy_rock"));
        trail.SetShaderParameter("heath_normal", Map("mossy_rock-n"));

        bool Road(int x, int z)
        {
            var cell = map.Cells[Mathf.Clamp(z, 0, map.Height - 1) * map.Width + Mathf.Clamp(x, 0, map.Width - 1)];
            return cell.Id is 3 or 100 or 101 or 86 or 129 || cell.Site == "Passage";
        }
        var used = new HashSet<int>();
        for (int i = 0; i < map.Cells.Length; i++)
        {
            var tile = map.Cells[i];
            int x = i % map.Width, z = i / map.Width;
            var p = new V(x, 0, z);
            var rng = new System.Random(i * 337 + 17);
            if (tile.Enterable) floors.Add(new(x, z));
            bool path = Road(x, z);
            bool water = tile.Id is 13 or 14 or 15;
            float Weight(int u, int v) => ((path ? 1 : 0) + (Road(x + u, z) ? 1 : 0)
                + (Road(x, z + v) ? 1 : 0) + (Road(x + u, z + v) ? 1 : 0)) * .25f;
            // Share path weights on both sides of every cell edge, including bends.
            turf.SetColor(Ink(water ? "447ebb" : tile.Id is 5 or 6 ? "8eabb0" : "ffffff"));
            for (int j = 0; j < 4; j++)
            {
                int dx = j is 0 or 3 ? -1 : 1, dz = j < 2 ? -1 : 1;
                var a = new V(dx, 0, dz) * .5f;
                var b = new V(-dz, 0, dx) * .5f;
                turf.SetUV(new(path ? 1 : 0, 0)); turf.AddVertex(p);
                turf.SetUV(new(Weight(dx, dz), 0)); turf.AddVertex(p + a);
                turf.SetUV(new(Weight(-dz, dx), 0)); turf.AddVertex(p + b);
            }
            if (tile.Id is 5 or 6)
            {
                if (!scenery.TryGetValue("pine", out var crown)) scenery["pine"] = crown = Pine();
                var tree = Prop("trunk", p + new V(rng.NextSingle() - .5f, 0, rng.NextSingle() - .5f) * .56f,
                    h => Taper(h, V.Zero, V.Up * 2.93f, .115f, .013f, "583d30", 7));
                tree.AddChild(new MeshInstance3D { Mesh = crown });
                tree.Scale = V.One * (.57f + rng.NextSingle() * .61f);
                tree.RotateY(rng.NextSingle() * 6);
            }
            else if (tile.Id is 4 or 3 or 129)
            {
                for (int k = 0; k < (path ? 1 : 5); k++)
                {
                    var at = p + new V(rng.NextSingle() - .5f, 0, rng.NextSingle() - .5f);
                    if (path || k == 0) Boulder(ground, at, new(.038f + .068f * rng.NextSingle(), .03f, .056f), Ink("cdbda4"), rng);
                    else for (int q = 0; q < 5; q++)
                    {
                        var side = new V(.018f, 0, 0).Rotated(V.Up, q * 1.28f);
                        ground.SetColor(Ink("637940")); ground.AddVertex(at - side); ground.AddVertex(at + side);
                        ground.SetColor(Ink(q == 0 && i % 4 == 0 ? "ffbc74" : "d9ef91")); ground.AddVertex(at + V.Up * (.07f + rng.NextSingle() * .19f) + side * 3);
                    }
                }
            }
            else if (tile.Wall)
                Boulder(ground, p, new(.86f, 1 + rng.NextSingle() * .8f, .78f), Ink("9eafbb"), rng);
            if (tile.Site != null && tile.Site != "Passage") Sign(tile.Site, p + V.Up * 2.2f);
            if (tile.Id == 129) Prop("fountain", p, fountain =>
            {
                Taper(fountain, V.Zero, V.Up * .35f, .45f, .444f, "524b47", 24);
                Taper(fountain, V.Up * .35f, V.Up * .36f, .38f, .382f, "326273", 24);
                for (int j = 0; j < 16; j++)
                {
                    float angle = j * Mathf.Tau / 16;
                    var stone = Timber(fountain, V.Back.Rotated(V.Up, angle) * .416f + V.Up * .36f,
                        new(.159f,.16f,.126f), j % 2 == 0 ? "877b70" : "746b69");
                    stone.RotateY(angle);
                }
                Taper(fountain, V.Up * .35f, V.Up * .56f, .12f, .065f, "786b5e");
                Taper(fountain, V.Up * .54f, V.Up * .67f, .07f, .213f, "928473", 16);
                Taper(fountain, V.Up * .67f, V.Up * .68f, .201f, .202f, "5598a3", 16);
                for (int j = 0; j < 6; j++)
                {
                    var radial = V.Back.Rotated(V.Up, j * Mathf.Tau / 6);
                    Curve(fountain, radial * .197f + V.Up * .676f, radial * .3f + V.Up * .738f,
                        radial * .316f + V.Up * .35f, .017f, "a5d9ed");
                }
            });
            if (tile.Id == 86) Prop("lamp", p, h =>
            {
                Taper(h, V.Zero, V.Up * 1.2f, .057f, .038f, "573933");
                Taper(h, V.Up * .02f, V.Up * .18f, .13f, .088f, "514346", 8);
                Taper(h, V.Up * 1.12f, V.Up * 1.2f, .06f, .146f, "322e34", 6);
                Timber(h, V.Up * 1.34f, new(.159f,.268f,.159f), "ffae45", true);
                for (int j = 0; j < 4; j++)
                    Timber(h, V.Up * 1.34f + new V(.087f,0,.087f).Rotated(V.Up,j * Mathf.Pi / 2), new(.021f,.32f,.021f), "2e292e");
                Taper(h, V.Up * 1.48f, V.Up * 1.65f, .193f, .019f, "3e3130", 6);
            });
            if (tile.Id < 103 || tile.Id > (second == null ? 118 : 128) || !used.Add(i)) continue;
            int w = 1, d = 1;
            while (x + w < map.Width && map.Cells[i + w].Id == tile.Id) w++;
            while (z + d < map.Height && map.Cells[i + d * map.Width].Id == tile.Id) d++;
            int entrance = -1, facing = 0;
            for (int j = 0; j < d; j++) for (int k = 0; k < w; k++)
            {
                int index = i + j * map.Width + k;
                used.Add(index);
                if (map.Cells[index].Site == null) continue;
                entrance = index;
                facing = k == 0 ? 3 : k == w - 1 ? 1 : j == 0 ? 2 : 0;
            }
            if (entrance >= 0 && map.Cells[entrance].Site == "Passage")
            {
                var gate = Prop("gate", new(entrance % map.Width, 0, entrance / map.Width), Gate);
                gate.Name = "RoadGate";
                if (d > w) gate.RotateY(Mathf.Pi / 2);
                continue;
            }
            if (w > 7 || d > 7) continue;
            bool temple = tile.Id == 104 && second == null;
            var center = p + new V(w - 1, 0, d - 1) * .5f;
            var house = Prop($"home{tile.Id}-{temple}", center, h => Longhouse(h, temple, tile.Id));
            Roof(house, tile.Id);
            house.RotateY(facing * Mathf.Pi / 2);
            house.Scale = new((facing % 2 == 0 ? w : d) / 3f, 1, (facing % 2 == 0 ? d : w) / 3f);
            if (entrance >= 0) houses.Add((house, new(entrance % map.Width, entrance / map.Width)));
            terrain.AddChild(new OmniLight3D
            {
                Position = center + V.Up * 1.6f + V.Back.Rotated(V.Up, facing * Mathf.Pi / 2) * 1.55f,
                LightColor = Ink("ffa04f"),
                LightEnergy = 2.05f,
                OmniRange = 3.5f
            });
        }
        FinishStone(terrain, turf, trail);
        FinishStone(terrain, ground, crag);
    }
}
