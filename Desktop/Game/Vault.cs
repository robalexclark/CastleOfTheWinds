using Godot;
using CastleOfTheWinds.Recovery;
using System.Collections.Generic;
using V = Godot.Vector3;

public partial class Main
{
    readonly List<Node3D> walls = new();
    static MeshInstance3D Shape(Node3D parent, Mesh mesh, V p, V size, string tint, bool glow = false)
    {
        var m = new MeshInstance3D
        {
            Mesh = mesh,
            Position = p,
            Scale = size,
            MaterialOverride = new StandardMaterial3D
            {
                AlbedoColor = Ink(tint),
                Roughness = .82f,
                EmissionEnabled = glow,
                Emission = Ink(tint),
                EmissionEnergyMultiplier = 2
            }
        };
        parent.AddChild(m); return m;
    }
    readonly List<ArrayMesh> stones = new();
    readonly List<StandardMaterial3D> slate = new();
    void PrepareStone()
    {
        if (stones.Count > 0) return;
        var noise = new FastNoiseLite { Frequency = .016f, FractalOctaves = 5 };
        var pixels = noise.GetSeamlessImage(256, 256);
        for (int y = 0; y < 256; y++) for (int x = 0; x < 256; x++)
            pixels.SetPixel(x, y, pixels.GetPixel(x, y).Lerp(Colors.White, .69f));
        pixels.GenerateMipmaps();
        var grain = ImageTexture.CreateFromImage(pixels);
        foreach (var tint in new[] { "444f62", "4c5c6d", "4d5a6b", "415069", "585f68" })
            slate.Add(new StandardMaterial3D
            {
                AlbedoColor = Ink(tint),
                AlbedoTexture = grain,
                Uv1Triplanar = true,
                Uv1WorldTriplanar = true,
                Uv1Scale = new(.32f, .32f, .32f),
                Roughness = .91f
            });
        var rng = new System.Random(792);
        for (int k = 0; k < 10; k++)
        {
            // Clip each corner independently and bevel the top edge.
            var st = new SurfaceTool();
            st.Begin(Mesh.PrimitiveType.Triangles);
            st.SetSmoothGroup(uint.MaxValue);
            V[] outline = new V[8];
            for (int i = 0; i < 4; i++)
            {
                float cut = .024f + rng.NextSingle() * .11f;
                float angle = -i * Mathf.Pi / 2;
                outline[2 * i] = new V(-.5f, 0, -.5f + cut).Rotated(V.Up, angle);
                outline[2 * i + 1] = new V(-.5f + cut, 0, -.5f).Rotated(V.Up, angle);
            }
            void Face(V a, V b, V c) { st.AddVertex(a); st.AddVertex(b); st.AddVertex(c); }
            for (int i = 0; i < 8; i++)
            {
                var a = outline[i]; var b = outline[(i + 1) % 8];
                var top = a * .91f + V.Up * .5f; var next = b * .91f + V.Up * .5f;
                var u = a + V.Up * .345f; var v = b + V.Up * .345f;
                Face(V.Up * .5f, top, next);
                Face(top, u, v); Face(top, v, next);
                Face(u, a - V.Up * .5f, b - V.Up * .5f); Face(u, b - V.Up * .5f, v);
            }
            st.GenerateNormals();
            stones.Add(st.Commit());
        }
    }
    static void Brazier(Node3D parent, float y)
    {
        var bowl = new Node3D { Position = V.Up * y }; parent.AddChild(bowl);
        Taper(bowl, V.Zero, V.Up * .14f, .24f, .135f, "292232");
        Taper(bowl, V.Up * .14f, V.Up * .31f, .135f, .315f, "4c3132");
        Taper(bowl, V.Up * .31f, V.Up * .35f, .315f, .315f, "a77138");
        for (int i = -1; i <= 1; i++)
        {
            var flame = Oval(bowl, new(i * .118f, .45f, .05f * i), new(.17f, .4f - .17f * i * i, .19f), i == 0 ? "ffac32" : "ff5e15", true);
            flame.RotateZ(i * .38f);
        }
        var light = new OmniLight3D { Position = V.Up * .76f, LightEnergy = 3.0f, LightColor = Ink("ff8430"), OmniRange = 5 };
        bowl.AddChild(light);
        var flicker = light.CreateTween().SetLoops();
        flicker.TweenProperty(light, "light_energy", 2.6f, .22);
        flicker.TweenProperty(light, "light_energy", 3.5f, .36);
    }
    V floorCenter;
    (int x, int y, int species)[] actors;
    void Orbit()
    {
        var eye = new V(Mathf.Sin(yaw), 1.25f, Mathf.Cos(yaw));
        // Center the revealed room beside the sidebar, keeping the hero in view at high zoom.
        var player = new V(state.X, 0, state.Y);
        var pivot = player + (floorCenter - player).LimitLength(camera.Size * .33f);
        var center = pivot + new V(eye.Z, 0, -eye.X) * (camera.Size * .23f) + new V(eye.X, 0, eye.Z) * (camera.Size * .021f);
        camera.Position = center + eye * 16; camera.LookAt(center);
        foreach (var wall in walls)
        {
            var offset = wall.Position - player;
            bool front = offset.Dot(eye) > .1f || (offset.LengthSquared() <= 2 && offset.Dot(eye) > -.5f);
            foreach (var a in actors)
            {
                var diff = wall.Position - new V(a.x, 0, a.y);
                if (diff.LengthSquared() <= 2 && diff.Dot(eye) > 0) front = true;
            }
            wall.Scale = new(1, front ? .16f : 1, 1);
        }
    }

    void Build(RecoveredOpeningScene scene)
    {
        walls.Clear();
        floors.Clear();
        PrepareStone();
        var rng = new System.Random(64);
        void Stone(Node3D parent, V at, V size)
        {
            var m = new MeshInstance3D
            {
                Mesh = stones[rng.Next(stones.Count)],
                MaterialOverride = slate[rng.Next(slate.Count)],
                Position = at,
                Scale = size
            };
            parent.AddChild(m);
        }
        for (int z = 0; z < scene.Height; z++) for (int x = 0; x < scene.Width; x++)
        {
            var tile = scene.Cells[z * scene.Width + x];
            if ((tile.Flags & 2) == 0) continue;
            var p = new V(x, 0, z);
            if (!game.Wall(tile.Terrain)) floors.Add(new(x, z));
            Stone(room, p - V.Up * .16f, new(.999f, .31f, .999f));
            if (game.Wall(tile.Terrain))
            {
                var wall = new Node3D { Position = p }; room.AddChild(wall); walls.Add(wall);
                float height = 1.24f + rng.NextSingle() * .27f;
                for (int i = 0; i < 4; i++)
                {
                    var pos = V.Up * (height * (i + .5f) / 4);
                    if ((x + z + i) % 3 == 0)
                    {
                        for (int j = -1; j <= 1; j += 2) Stone(wall, pos + V.Right * .25f * j, new(.49f, height / 4, 1));
                    }
                    else Stone(wall, pos, new(.995f, height / 4, .99f));
                }
                Stone(wall, V.Up * (height + .11f), new(1, .22f, 1.065f));
                if ((x + z) % 5 == 0) Brazier(wall, height + .22f);
            }
            else if (rng.Next(5) == 0)
            {
                for (int j = 0; j < 4; j++)
                {
                    var chip = new V(rng.NextSingle() * .24f + .24f, .024f, rng.NextSingle() * .27f - .14f);
                    float size = rng.NextSingle() * .13f + .048f;
                    Stone(room, p + chip, new(size, size * .43f, size * .81f));
                }
            }
        }
        floorCenter = V.Zero;
        foreach (var tile in floors) floorCenter += new V(tile.X, 0, tile.Y);
        floorCenter = floors.Count > 0 ? floorCenter / floors.Count : new V(state.X, 0, state.Y);
        actors = System.Linq.Enumerable.ToArray(game.Actors());
        hero = Figure(state.X, state.Y, true);
        hero.AddChild(new OmniLight3D { Position = new(0, 2.8f, 0), LightColor = Ink("ffd494"), LightEnergy = .23f, OmniRange = 4 });
        foreach (var a in actors)
        {
            var actor = Figure(a.x, a.y, false);
            actor.Rotation = new(0, Mathf.Atan2(state.X - a.x, state.Y - a.y), 0);
            actor.AddChild(new Label3D
            {
                Text = game.Species(a.species),
                Position = V.Up * 2.14f,
                FontSize = 40,
                Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
                Modulate = Ink("ffc898")
            });
        }
    }

    // A tapered section between two joints. The local Y axis follows the limb.
    static Node3D Taper(Node3D parent, V a, V b, float start, float end, string color, int sides = 12)
    {
        var mesh = new CylinderMesh { BottomRadius = start, TopRadius = end, Height = a.DistanceTo(b), RadialSegments = sides, Rings = 1 };
        var part = Shape(parent, mesh, (a + b) / 2, V.One, color);
        part.Quaternion = new Quaternion(V.Up, (b - a).Normalized());
        return part;
    }

    static MeshInstance3D Oval(Node3D parent, V center, V size, string color, bool glow = false) =>
        Shape(parent, new SphereMesh { RadialSegments = 16, Rings = 8 }, center, size, color, glow);

    Node3D Figure(int x, int z, bool player)
    {
        var n = new Node3D { Position = new(x, 0, z) }; room.AddChild(n);
        Shape(n, new TorusMesh { InnerRadius = .41f, OuterRadius = .431f }, V.Up * .018f, V.One, player ? "29b9b4" : "b43a1c", true);
        Oval(n, new(0, .01f, 0), new(.79f, .019f, .58f), "171722");
        var body = new Node3D { Scale = V.One * (player ? 1f : .81f) }; n.AddChild(body);
        const string leather = "402531", brass = "d49645", steel = "52667b", fur = "b95529";
        string coat = player ? "156279" : fur;
        // Stagger the feet and bend the knees, with a lower stance for the kobolds.
        for (int s = -1; s <= 1; s += 2)
        {
            V foot = new(.16f * s, .1f, .09f * s), knee = new(.17f * s, .36f, .1f + .08f * s);
            Oval(body, foot + V.Back * .044f, new(.19f, .18f, .32f), leather);
            Taper(body, foot, knee, .078f, .098f, leather);
            Taper(body, knee, new(.106f * s, .64f, 0), .094f, .13f, player ? "243341" : "692d20");
            Oval(body, knee, new(.198f, .14f, .20f), player ? steel : "81402c");
            V elbow = new(.33f * s, .75f, .11f), hand = new(.36f * s, .84f, .31f);
            Taper(body, new(.18f * s, 1, 0), elbow, .12f, .082f, coat);
            Taper(body, elbow, hand, .1f, .07f, leather);
            Oval(body, hand, new(.145f, .17f, .14f), player ? leather : fur);
            Oval(body, new(.242f * s, 1, .02f), new(.29f, .25f, .33f), player ? steel : leather);
            if (player) Oval(body, new(.248f * s, .96f, .02f), new(.31f, .08f, .35f), brass);
        }
        Taper(body, new(0, .47f, 0), new(0, .73f, 0), .28f, .2f, player ? "0b425d" : leather);
        Taper(body, new(0, .68f, 0), new(0, 1.06f, .048f), .205f, .265f, coat);
        Taper(body, new(0, .61f, 0), new(0, .70f, 0), .259f, .23f, leather);
        Oval(body, new(0, .66f, .24f), new(.13f, .12f, .055f), brass);
        if (player) Raider(body); else Kobold(body);
        // The blade narrows from a brass crossguard to a point.
        V hilt = new(-.36f, .84f, .31f), dir = new(-.36f, .83f, .33f);
        Taper(body, hilt - dir * .21f, hilt + dir * .11f, .028f, .03f, leather);
        Taper(body, hilt + dir * .11f, hilt + dir * (player ? .68f : .54f), .075f, 0, "a3becf", 4);
        Taper(body, hilt + new V(-.17f, .038f, .035f), hilt + new V(.1f, .15f, .035f), .026f, .026f, brass);
        return n;
    }

    static void Raider(Node3D body)
    {
        const string gold = "c58738", iron = "364960";
        for (int i = -2; i <= 2; i++)
        {
            var fold = Taper(body, new(i * .144f, .23f + .018f * i * i, -.43f), new(i * .09f, 1.07f, -.12f), .12f, .07f, i % 2 == 0 ? "0a4b71" : "083858");
            fold.Scale = new(1, 1, .42f);
        }
        Oval(body, new(0, 1.085f, 0), new(.69f, .18f, .58f), "96816b");
        Oval(body, new(0, 1.293f, .056f), new(.38f, .46f, .39f), "cb8052");
        Taper(body, new(0, .93f, .32f), new(0, 1.27f, .172f), .035f, .168f, "823c22");
        Oval(body, new(0, 1.287f, .25f), new(.084f, .112f, .079f), "db9465");
        for (int s = -1; s <= 1; s += 2)
        {
            Oval(body, new(.085f * s, 1.31f, .231f), new(.045f, .029f, .029f), "201723");
            Taper(body, new(.147f * s, 1.16f, .2f), new(.19f * s, 1.38f, .12f), .044f, .074f, iron);
            Taper(body, new(.16f * s, 1.42f, .03f), new(.31f * s, 1.48f, 0), .086f, .058f, "c8aa7e");
            Taper(body, new(.31f * s, 1.48f, 0), new(.365f * s, 1.64f, -.08f), .058f, 0, "f0d4a4");
        }
        Oval(body, new(0, 1.385f, .04f), new(.46f, .41f, .48f), iron);
        Taper(body, new(0, 1.344f, .04f), new(0, 1.39f, .04f), .235f, .234f, gold);
        Oval(body, new(0, 1.407f, .04f), new(.052f, .408f, .489f), gold);
        var shield = new Node3D { Position = new(.38f, .88f, .34f), Rotation = new(-.48f, .49f, 0) };
        body.AddChild(shield);
        Taper(shield, V.Zero, V.Back * .072f, .329f, .32f, gold, 28);
        Taper(shield, V.Back * .072f, V.Back * .087f, .29f, .28f, "103a52", 28);
        for (int i = 0; i < 8; i++)
        {
            var radial = V.Up.Rotated(V.Back, i * Mathf.Tau / 8);
            Taper(shield, V.Back * .089f, radial * .257f + V.Back * .089f, .039f, 0, gold, 5);
            Oval(shield, radial * .298f + V.Back * .08f, V.One * .029f, iron);
        }
        Oval(shield, V.Back * .09f, new(.214f, .214f, .155f), "7b92a5");
    }

    static void Kobold(Node3D body)
    {
        const string russet = "ae4927";
        var head = new Node3D { Position = new(0, 1.22f, .195f), Rotation = new(-.32f, 0, .07f) };
        body.AddChild(head);
        Oval(head, V.Zero, new(.55f, .49f, .52f), russet);
        Oval(head, new(0, -.07f, .218f), new(.3f, .21f, .37f), "d98848");
        Oval(head, new(0, -.027f, .38f), new(.15f, .091f, .09f), "371e26");
        for (int s = -1; s <= 1; s += 2)
        {
            var ear = Taper(head, new(.16f * s, .052f, 0), new(.51f * s, .34f, -.14f), .137f, 0, russet);
            ear.Scale = new(1, 1, .52f);
            Taper(head, new(.125f * s, .16f, 0), new(.147f * s, .36f, -.13f), .084f, 0, "5a3030");
            Oval(head, new(.124f * s, .032f, .219f), new(.125f, .084f, .067f), "351526").RotateZ(.42f * s);
            Oval(head, new(.128f * s, .034f, .247f), new(.081f, .046f, .035f), "ffb31f", true).RotateZ(.42f * s);
            Taper(head, new(.09f * s, -.093f, .34f), new(.08f * s, -.202f, .352f), .032f, 0, "f6deaa");
        }
        Taper(body, new(0, .57f, -.14f), new(.235f, .39f, -.52f), .102f, .06f, russet);
        Taper(body, new(.235f, .39f, -.52f), new(.39f, .67f, -.67f), .06f, 0, "823623");
    }
}
