using Godot;
using CastleOfTheWinds.Runtime;
using System.Collections.Generic;
using System.Linq;
using V = Godot.Vector3;

public partial class Main
{
    readonly Dictionary<string, ArrayMesh> scenery = new();
    readonly List<(MeshInstance3D house, Vector2I? door)> houses = new();
    readonly List<Label3D> signs = new();
    static MeshInstance3D Timber(Node3D parent, V position, V size, string tint, bool glow = false) =>
        Shape(parent, new BoxMesh(), position, size, tint, glow);

    MeshInstance3D Prop(string key, V position, System.Action<Node3D> create)
    {
        if (!scenery.TryGetValue(key, out var mesh))
        {
            var body = new Node3D();
            try { create(body); scenery[key] = mesh = BakeFigure(body); }
            finally { body.Free(); }
        }
        var model = new MeshInstance3D { Mesh = mesh, Position = position };
        terrain.AddChild(model);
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
            for (int j = 0; j <= 6; j++)
            {
                float x = .14f + j * .219f;
                var shingle = Timber(h, new(s * x, 2.39f - x * .92f, 0), new(.4f, .118f, 2.82f), j % 2 == 0 ? roof : "33404b");
                shingle.Rotation = new(0, 0, -s * .57f);
                if (j < 4 && style % 3 != 0) Timber(h, new(s * x, 2.47f - x * .92f, .01f), new(.393f, .068f, 2.79f), j % 2 == 0 ? "849ca9" : "788f9f").RotateZ(-s * .65f);
            }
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
            Timber(h, new(.78f, 1.86f, -.54f), new(.38f, .95f, .37f), "56444a");
            Timber(h, new(.78f, 2.35f, -.54f), new(.43f, .12f, .43f), "859497");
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

    static void Pine(Node3D tree)
    {
        Taper(tree, V.Zero, V.Up * 2.6f, .12f, .04f, "4c3430", 7);
        for (int k = 0; k < 5; k++)
        {
            float radius = .75f - k * .108f, y = .35f + k * .397f;
            var bough = Taper(tree, V.Up * y, V.Up * (y + 1.24f - k * .052f), radius, 0, k % 2 == 0 ? "164042" : "234d4c", 9);
            bough.RotateY(k * 1.2f);
            Taper(tree, V.Up * (y + .17f), V.Up * (y + 1.29f - k * .052f), radius * .894f, 0, k < 3 ? "507378" : "9cbac3", 9).RotateY(k * 1.2f);
        }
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
            if (door == null) continue;
            var hit = house.Mesh.GenerateTriangleMesh().IntersectSegment(house.ToLocal(origin), house.ToLocal(ground));
            if (hit.Count == 0) continue;
            ground = house.ToGlobal((V)hit["position"]);
            picked = door;
        }
        return picked;
    }

    void Village(TacticalView map)
    {
        using var ground = StoneSurface();
        var used = new HashSet<int>();
        for (int i = 0; i < map.Cells.Length; i++)
        {
            var tile = map.Cells[i];
            int x = i % map.Width, z = i / map.Width;
            var p = new V(x, 0, z);
            var rng = new System.Random(i * 337 + 17);
            if (tile.Enterable) floors.Add(new(x, z));
            bool path = tile.Id is 3 or 100 or 101 or 86 or 129 || tile.Site == "Passage";
            bool water = tile.Id is 13 or 14 or 15;
            var shade = Ink(path ? "785e46" : water ? "245775" : tile.Id is 5 or 6 ? "244947" : "587467");
            for (int j = 0; j < 4; j++)
            {
                var a = new V(-.505f, 0, -.505f).Rotated(V.Up, -j * Mathf.Pi / 2);
                var b = new V(.505f, 0, -.505f).Rotated(V.Up, -j * Mathf.Pi / 2);
                ground.SetColor(shade.Lightened(rng.NextSingle() * .07f));
                ground.AddVertex(p); ground.AddVertex(p + a); ground.AddVertex(p + b);
            }
            if (tile.Id is 5 or 6)
            {
                var tree = Prop("pine", p + new V(rng.NextSingle() - .5f, 0, rng.NextSingle() - .5f) * .56f, Pine);
                tree.Scale = V.One * (.57f + rng.NextSingle() * .61f);
                tree.RotateY(rng.NextSingle() * 6);
            }
            else if (tile.Id is 4 or 3 or 129)
            {
                for (int k = 0; k < 3; k++)
                {
                    var at = p + new V(rng.NextSingle() - .5f, 0, rng.NextSingle() - .5f);
                    if (path || k == 0) Boulder(ground, at, new(.085f + .08f * rng.NextSingle(), .045f, .088f), Ink(path ? "967e68" : "738085"), rng);
                    else for (int q = 0; q < 5; q++)
                    {
                        var side = new V(.022f, 0, 0).Rotated(V.Up, q * 1.28f);
                        ground.SetColor(Ink("314c39")); ground.AddVertex(at - side); ground.AddVertex(at + side);
                        ground.SetColor(Ink(q == 0 && i % 4 == 0 ? "ffbc74" : "a4b976")); ground.AddVertex(at + V.Up * (.07f + rng.NextSingle() * .19f) + side * 3);
                    }
                }
            }
            else if (tile.Wall)
                Boulder(ground, p, new(.86f, 1 + rng.NextSingle() * .8f, .78f), Ink("596176"), rng);
            if (tile.Site != null && tile.Site != "Passage") Sign(tile.Site, p + V.Up * 2.2f);
            if (tile.Id == 129)
            {
                Taper(terrain, p, p + V.Up * .37f, .445f, .475f, "68606a", 14);
                Taper(terrain, p + V.Up * .37f, p + V.Up * .383f, .377f, .38f, "295779", 14);
                Taper(terrain, p + V.Up * .36f, p + V.Up * .95f, .102f, .077f, "a6987b");
                Oval(terrain, p + V.Up * 1.02f, V.One * .226f, "75a4c0", true);
            }
            if (tile.Id == 86) Prop("lamp", p, h =>
            {
                Taper(h, V.Zero, V.Up * 1.28f, .063f, .049f, "573933");
                Oval(h, V.Up * 1.28f, new(.23f, .37f, .23f), "ffb343", true);
                Taper(h, V.Up * 1.44f, V.Up * 1.59f, .21f, .03f, "3e3130", 8);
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
            house.RotateY(facing * Mathf.Pi / 2);
            house.Scale = new((facing % 2 == 0 ? w : d) / 3f, 1, (facing % 2 == 0 ? d : w) / 3f);
            houses.Add((house, entrance < 0 ? null : new Vector2I(entrance % map.Width, entrance / map.Width)));
            terrain.AddChild(new OmniLight3D
            {
                Position = center + V.Up * 1.6f + V.Back.Rotated(V.Up, facing * Mathf.Pi / 2) * 1.55f,
                LightColor = Ink("ffa04f"),
                LightEnergy = 2.3f,
                OmniRange = 3.5f
            });
        }
        FinishStone(terrain, ground);
    }
}
