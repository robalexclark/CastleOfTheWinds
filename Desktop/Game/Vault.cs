using Godot;
using CastleOfTheWinds.Runtime;
using System.Collections.Generic;
using V = Godot.Vector3;

public partial class Main
{
    readonly List<(Node3D stone, Node3D brazier)> walls = new();
    Node3D terrain;
    TacticalView lastScene;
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
    StandardMaterial3D rock;
    void PrepareStone()
    {
        if (rock != null) return;
        var noise = new FastNoiseLite { Frequency = .028f, FractalOctaves = 5 };
        var pixels = noise.GetSeamlessImage(256, 256);
        for (int y = 0; y < 256; y++) for (int x = 0; x < 256; x++)
            pixels.SetPixel(x, y, pixels.GetPixel(x, y).Lerp(Colors.White, .56f));
        pixels.GenerateMipmaps();
        rock = new StandardMaterial3D
        {
            VertexColorUseAsAlbedo = true,
            VertexColorIsSrgb = true,
            AlbedoTexture = ImageTexture.CreateFromImage(pixels),
            Uv1Triplanar = true,
            Uv1WorldTriplanar = true,
            Uv1Scale = new(.27f, .27f, .27f),
            Roughness = .92f
        };
    }

    static SurfaceTool StoneSurface()
    {
        var st = new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);
        return st;
    }

    void FinishStone(Node3D parent, SurfaceTool st)
    {
        st.GenerateNormals();
        st.Index();
        parent.AddChild(new MeshInstance3D { Mesh = st.Commit(), MaterialOverride = rock });
        st.Dispose();
    }

    // Cut each flagstone halfway to the surrounding jittered centers. The seams
    // are independent of movement squares and remain fixed when more tiles appear.
    static void Flagstone(SurfaceTool st, Vector2I tile)
    {
        static V Site(int x, int z)
        {
            var rand = new System.Random(x * 7919 ^ z * 1553);
            return new V(x + (rand.NextSingle() - .5f) * .64f, 0, z + (rand.NextSingle() - .5f) * .64f);
        }
        V p = Site(tile.X, tile.Y);
        List<V> rim = [new(-1, 0, -1), new(1, 0, -1), new(1, 0, 1), new(-1, 0, 1)];
        for (int z = -2; z <= 2; z++) for (int x = -2; x <= 2; x++)
        {
            if (x == 0 && z == 0) continue;
            var axis = Site(tile.X + x, tile.Y + z) - p;
            float plane = axis.LengthSquared() * .5f;
            var cut = new List<V>();
            var prev = rim[^1]; float from = prev.Dot(axis) - plane;
            foreach (var point in rim)
            {
                float to = point.Dot(axis) - plane;
                if ((from > 0) != (to > 0)) cut.Add(prev.Lerp(point, from / (from - to)));
                if (to <= 0) cut.Add(point);
                prev = point; from = to;
            }
            rim = cut;
        }
        // Mortar under the rounded corners.
        st.SetColor(Ink("282734"));
        var basePoint = new V(tile.X, -.077f, tile.Y);
        for (int i = 0; i < 4; i++)
        {
            st.AddVertex(basePoint);
            st.AddVertex(basePoint + new V(-.52f, 0, -.52f).Rotated(V.Up, -i * Mathf.Pi / 2));
            st.AddVertex(basePoint + new V(.52f, 0, -.52f).Rotated(V.Up, -i * Mathf.Pi / 2));
        }
        var rand = new System.Random(tile.X * 151 + tile.Y * 3947);
        var tint = Ink("52657a").Lerp(Ink("867e76"), rand.NextSingle() * .67f);
        p.Y = -.012f;
        var edges = new List<V>();
        for (int i = 0; i < rim.Count; i++)
        {
            var a = rim[i]; var b = rim[(i + 1) % rim.Count];
            edges.Add(a.Lerp(b, .09f)); edges.Add(a.Lerp(b, .91f));
        }
        for (int i = 0; i < edges.Count; i++)
        {
            var a = edges[i]; var b = edges[(i + 1) % edges.Count];
            var u = p + a * .927f; var v = p + b * .927f;
            var l = p + a + V.Down * .048f; var r = p + b + V.Down * .048f;
            st.SetColor(tint);
            st.AddVertex(p); st.AddVertex(u); st.AddVertex(v);
            st.AddVertex(u);
            st.SetColor(tint.Darkened(.4f));
            st.AddVertex(l); st.AddVertex(r); st.AddVertex(r);
            st.SetColor(tint);
            st.AddVertex(v); st.AddVertex(u);
        }
    }

    // Weathered outcrops with a broad foot and a round, off-center crown.
    static void Boulder(SurfaceTool st, V p, V size, Color tint, System.Random rng)
    {
        int count = size.X < .5f ? 7 : 14;
        V[] lower = new V[count], upper = new V[count];
        float angle = rng.NextSingle();
        V tilt = new((rng.NextSingle() - .5f) * .28f, 0, (rng.NextSingle() - .5f) * .28f);
        foreach (var (height, radius, shade) in new[] { (0f, .78f, .47f), (.27f, 1f, .74f), (.71f, .91f, .94f), (.923f, .68f, 1.02f), (1f, 0f, 1.17f) })
        {
            for (int i = 0; i < count; i++)
            {
                float t = angle + Mathf.Tau * i / count;
                var lateral = new V(Mathf.Sin(t), 0, Mathf.Cos(t)) * (radius * (.92f + rng.NextSingle() * .14f));
                upper[i] = p + (lateral + tilt * height + V.Up * (height + radius * (rng.NextSingle() - .5f) * .11f)) * size;
            }
            if (height > 0) for (int i = 0; i < count; i++)
            {
                int j = (i + 1) % count;
                st.SetColor(tint * new Color(shade, shade, shade));
                st.AddVertex(lower[i]); st.AddVertex(upper[i]); st.AddVertex(lower[j]);
                if (radius > 0) { st.AddVertex(upper[i]); st.AddVertex(upper[j]); st.AddVertex(lower[j]); }
            }
            (lower, upper) = (upper, lower);
        }
    }
    static Node3D Brazier(Node3D parent, float y)
    {
        var bowl = new Node3D { Position = V.Up * y }; parent.AddChild(bowl);
        Taper(bowl, V.Zero, V.Up * .14f, .24f, .135f, "292232");
        Taper(bowl, V.Up * .14f, V.Up * .31f, .135f, .315f, "4c3132");
        Taper(bowl, V.Up * .31f, V.Up * .35f, .315f, .315f, "a77138");
        for (int i = -1; i <= 1; i++)
        {
            var flame = Oval(bowl, new(i * .118f, .46f, .05f * i), new(.176f, .42f - .17f * i * i, .19f), i == 0 ? "ffba42" : "ff5315", true);
            Curve(bowl, new(i * .112f, .425f, .04f * i), new(i * .21f - .08f, .63f, .017f), new(.07f + i * .14f, .895f - .21f * i * i, 0), .095f, "ff711b");
            flame.RotateZ(i * .38f);
        }
        var light = new OmniLight3D { LightEnergy = 3.0f, LightColor = Ink("ff8430"), OmniRange = 5 };
        // The light stays in the world when foreground rocks drop for visibility.
        light.Position = parent.Position + V.Up * (y + .76f);
        parent.GetParent().AddChild(light);
        var flicker = light.CreateTween().SetLoops();
        flicker.TweenProperty(light, "light_energy", 2.6f, .22);
        flicker.TweenProperty(light, "light_energy", 3.5f, .36);
        return bowl;
    }
    V floorCenter;
    void Orbit()
    {
        var eye = new V(Mathf.Sin(yaw), 1.25f, Mathf.Cos(yaw));
        // Center the revealed room beside the sidebar, keeping the hero in view at high zoom.
        var player = new V(state.X, 0, state.Y);
        var pivot = Outdoors ? player : player + (floorCenter - player).LimitLength(camera.Size * .33f);
        var center = pivot + new V(eye.Z, 0, -eye.X) * (camera.Size * .23f) + new V(eye.X, 0, eye.Z) * (camera.Size * .021f);
        camera.Position = center + eye * 16; camera.LookAt(center);
        bool labels = (bool)prefs.GetValue("play", "labels", true);
        foreach (var sign in signs) sign.Visible = labels && sign.Position.DistanceTo(player) < camera.Size * .69f;
        foreach (var (house, centerPoint) in houses)
        {
            V diff = centerPoint - player;
            var screenDistance = Mathf.Abs(diff.Dot(new V(eye.Z, 0, -eye.X)));
            float toward = diff.Dot(eye);
            float cut = toward > 0 ? (1 - Mathf.SmoothStep(1.15f, 2.7f, screenDistance)) * (1 - Mathf.SmoothStep(2.1f, 4.4f, toward)) : 0;
            house.Scale = new(house.Scale.X, Mathf.Lerp(1, .18f, cut), house.Scale.Z);
        }
        foreach (var (wall, brazier) in walls)
        {
            V position = wall.Position;
            var offset = position - player;
            float height = Mathf.SmoothStep(-.8f, .85f, -offset.Dot(eye));
            if (offset.LengthSquared() <= 2)
                height = Mathf.Min(height, Mathf.SmoothStep(.15f, 1.2f, -offset.Dot(eye)));
            foreach (var a in view.Actors)
            {
                var diff = position - new V(a.X, 0, a.Y);
                if (diff.LengthSquared() <= 2)
                    height = Mathf.Min(height, Mathf.SmoothStep(0, 1, -diff.Dot(eye)));
            }
            float scale = Mathf.Lerp(.14f, 1, height);
            if (Mathf.Abs(wall.Scale.Y - scale) > .0001f)
            {
                wall.Scale = new(1, scale, 1);
                if (brazier != null) brazier.Scale = new(1, 1 / scale, 1);
            }
        }
    }

    bool SameTerrain(TacticalView scene)
    {
        if (lastScene == null || scene.Width != lastScene.Width || scene.Height != lastScene.Height) return false;
        for (int i = 0; i < scene.Cells.Length; i++)
        {
            var a = scene.Cells[i]; var b = lastScene.Cells[i];
            if (a != b) return false;
        }
        return true;
    }

    void BuildTerrain(TacticalView scene)
    {
        terrain?.QueueFree();
        terrain = new Node3D();
        AddChild(terrain);
        lastScene = scene;
        walls.Clear(); houses.Clear(); signs.Clear();
        floors.Clear();
        PrepareStone();
        if (Outdoors) { Village(scene); return; }
        var ground = StoneSurface();
        for (int z = 0; z < scene.Height; z++) for (int x = 0; x < scene.Width; x++)
        {
            var tile = scene.Cells[z * scene.Width + x];
            if (!tile.Explored) continue;
            V p = new(x, 0, z);
            var rng = new System.Random(7919 * x + z);
            if (tile.Site != null) Sign(tile.Site, p + V.Up * .62f);
            if (tile.Id is 18 or 19)
            {
                Sign(tile.Id == 18 ? "Ascend" : "Descend", p + V.Up * .72f);
                for (int j = 0; j < 4; j++) Timber(terrain, p + new V(0, .04f + j * .08f, .34f - .22f * j), new(.86f, .09f, .24f), "a18e79");
            }
            if (tile.Id is 16 or 17)
            {
                Timber(terrain, p + V.Up * .44f, new(.84f, .88f, .16f), "93592c").RotateY(tile.Id == 16 ? 0 : 1.43f);
                floors.Add(new(x, z)); Flagstone(ground, new(x, z)); continue;
            }
            if (!tile.Wall)
            {
                floors.Add(new(x, z));
                Flagstone(ground, new(x, z));
                continue;
            }
            // Keep the outer lip solid even when the camera lowers the wall.
            Boulder(ground, p - V.Up * .54f, new(.695f, .60f, .695f), Ink("364155"), rng);
            var wall = new Node3D { Position = p }; terrain.AddChild(wall);
            var cliff = StoneSurface();
            float height = .79f + rng.NextSingle() * .96f;
            Boulder(cliff, V.Down * .18f, new(.676f, height + .18f, .667f), Ink("4f5e72"), rng);
            for (int j = 0; j < 7; j++)
            {
                float angle = (j + rng.NextSingle()) * Mathf.Tau / 7;
                float size = .13f + rng.NextSingle() * .23f;
                var foot = new V(.54f * Mathf.Sin(angle), -.11f, .54f * Mathf.Cos(angle));
                Boulder(cliff, foot, new(size, .25f + 1.4f * size, size), j % 3 == 0 ? Ink("566858") : Ink("66677a"), rng);
            }
            if ((x + z) % 5 != 0 && rng.Next(3) == 1)
            {
                var moss = new V(rng.NextSingle() * .4f - .2f, height - .147f, rng.NextSingle() * .38f - .19f);
                Boulder(cliff, moss, new(.38f, .174f, .34f), Ink("355d43"), rng);
                for (int i = 0; i < 9; i++)
                {
                    V o = new(rng.NextSingle() * .42f - .21f, .098f, rng.NextSingle() * .36f - .18f);
                    V tip = o + new V(o.X * 1.22f, .07f + rng.NextSingle() * .25f, o.Z * 1.45f);
                    V side = new V(-o.Z, 0, o.X).Normalized() * .041f;
                    cliff.SetColor(i % 2 == 0 ? Ink("87a36d") : Ink("688763"));
                    cliff.AddVertex(moss + o - side); cliff.AddVertex(moss + tip); cliff.AddVertex(moss + o + side);
                }
            }
            FinishStone(wall, cliff);
            walls.Add((wall, (x + z) % 5 == 0 ? Brazier(wall, height - .025f) : null));
        }
        FinishStone(terrain, ground);
        floorCenter = V.Zero;
        foreach (var tile in floors) floorCenter += new V(tile.X, 0, tile.Y);
        floorCenter = floors.Count > 0 ? floorCenter / floors.Count : new V(state.X, 0, state.Y);
    }

    void Build(TacticalView scene)
    {
        if (!SameTerrain(scene)) BuildTerrain(scene);
        hero = Figure(state.X, state.Y, true);
        if (!Reduced)
        {
            var breath = hero.GetChild<Node3D>(2);
            float scale = breath.Scale.Y;
            var idle = breath.CreateTween().SetLoops();
            idle.TweenProperty(breath, "scale:y", scale * 1.022f, 1.48).SetTrans(Tween.TransitionType.Sine);
            idle.TweenProperty(breath, "scale:y", scale, 1.48).SetTrans(Tween.TransitionType.Sine);
        }
        for (int i = 0; i < scene.Cells.Length; i++) if (scene.Cells[i].Loot)
        {
            var pos = new V(i % scene.Width, .12f, i / scene.Width);
            Timber(room, pos, new(.42f, .28f, .31f), "805130");
            Timber(room, pos + V.Up * .08f, new(.45f, .04f, .34f), "e2ac55");
        }
        hero.AddChild(new OmniLight3D { Position = new(0, 2.8f, 0), LightColor = Ink("ffd494"), LightEnergy = .23f, OmniRange = 4 });
        foreach (var a in view.Actors)
        {
            var actor = Figure(a.X, a.Y, false, Form(second != null, a.Species));
            actor.Rotation = new(0, Mathf.Atan2(state.X - a.X, state.Y - a.Y), 0);
            actor.AddChild(new Label3D
            {
                Text = a.Name,
                Position = V.Up * 2.14f,
                FontSize = 40,
                Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
                Modulate = Ink("ffc898")
            });
        }
    }

    // Sweep a tapered curve through the bend, using the tangent for each cross-section.
    static void Curve(Node3D parent, V a, V bend, V end, float radius, string tint)
    {
        using var st = new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);
        const int count = 12;
        var previous = new V[count];
        var rim = new V[count];
        V binormal = (bend - a).Cross(end - bend).Normalized();
        for (int ring = 0; ring <= 9; ring++)
        {
            float t = ring / 9f;
            V p = a.Lerp(bend, t).Lerp(bend.Lerp(end, t), t);
            var normal = (bend - a).Lerp(end - bend, t).Normalized().Cross(binormal);
            for (int i = 0; i < count; i++)
            {
                float angle = i * Mathf.Tau / count;
                rim[i] = p + (binormal * Mathf.Cos(angle) + normal * Mathf.Sin(angle)) * (radius * (1 - t * t));
            }
            if (ring != 0) for (int i = 0; i < count; i++)
            {
                int j = (i + 1) % count;
                st.AddVertex(previous[i]); st.AddVertex(rim[i]); st.AddVertex(previous[j]);
                if (ring < 9) { st.AddVertex(rim[i]); st.AddVertex(rim[j]); st.AddVertex(previous[j]); }
            }
            (previous, rim) = (rim, previous);
        }
        st.GenerateNormals();
        st.Index();
        Shape(parent, st.Commit(), V.Zero, V.One, tint);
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

    // All parts move together. Bake them once per model, keeping glowing eyes separate.
    readonly Dictionary<string, ArrayMesh> figures = new();
    static ArrayMesh BakeFigure(Node3D body)
    {
        using var solid = new SurfaceTool();
        using var glow = new SurfaceTool();
        solid.Begin(Mesh.PrimitiveType.Triangles);
        glow.Begin(Mesh.PrimitiveType.Triangles);
        int solidCount = 0, glowCount = 0;
        void Bake(Node3D part, Transform3D transform)
        {
            if (part is MeshInstance3D model)
            {
                var mat = (StandardMaterial3D)model.MaterialOverride;
                var surface = mat.EmissionEnabled ? glow : solid;
                var offset = mat.EmissionEnabled ? glowCount : solidCount;
                using var arrays = model.Mesh.SurfaceGetArrays(0);
                var positions = arrays[(int)Mesh.ArrayType.Vertex].AsVector3Array();
                var normals = arrays[(int)Mesh.ArrayType.Normal].AsVector3Array();
                var indices = arrays[(int)Mesh.ArrayType.Index].AsInt32Array();
                var normalMatrix = transform.Basis.Inverse().Transposed();
                surface.SetColor(mat.AlbedoColor);
                for (int i = 0; i < positions.Length; i++)
                {
                    surface.SetNormal((normalMatrix * normals[i]).Normalized());
                    surface.AddVertex(transform * positions[i]);
                }
                foreach (var i in indices) surface.AddIndex(offset + i);
                if (mat.EmissionEnabled) glowCount += positions.Length; else solidCount += positions.Length;
            }
            foreach (Node3D child in part.GetChildren()) Bake(child, transform * child.Transform);
        }
        Bake(body, Transform3D.Identity);
        solid.SetMaterial(new StandardMaterial3D { VertexColorUseAsAlbedo = true, VertexColorIsSrgb = true, Roughness = .82f });
        var mesh = solid.Commit();
        if (glowCount > 0)
        {
            glow.SetMaterial(new StandardMaterial3D { EmissionEnabled = true, Emission = Ink("ffb31f"), EmissionEnergyMultiplier = 2 });
            glow.Commit(mesh);
        }
        return mesh;
    }

    Node3D Figure(int x, int z, bool player, string form = "hero")
    {
        var n = new Node3D { Position = new(x, 0, z) }; room.AddChild(n);
        Shape(n, new TorusMesh { InnerRadius = .41f, OuterRadius = .431f, Rings = 48, RingSegments = 6 }, V.Up * .018f, V.One, player ? "29b9b4" : "b43a1c", true);
        Oval(n, new(0, .01f, 0), new(.79f, .019f, .58f), "171722");
        if (player && state.Female) form = "maiden";
        if (!figures.TryGetValue(form, out var mesh))
        {
            var body = new Node3D();
            try
            {
                if (player) Sculpt(body, true, state.Female); else Monster(body, form);
                figures[form] = mesh = BakeFigure(body);
            }
            finally { body.Free(); }
        }
        float scale = form switch
        {
            "stone king" or "flame king" => 1.59f,
            "giant" or "bear" => 1.2f,
            "rat" or "bat" => .53f,
            "goblin" or "spider" => .72f,
            "kobold" => .81f,
            _ => 1f
        };
        var model = new MeshInstance3D { Mesh = mesh, Scale = V.One * scale };
        n.AddChild(model);
        if (!player && !Reduced)
        {
            var sway = model.CreateTween().SetLoops();
            float bob = form is "bat" or "shade" ? .16f : .036f;
            sway.TweenProperty(model, "position:y", bob, .94f).SetTrans(Tween.TransitionType.Sine);
            sway.TweenProperty(model, "position:y", 0, .94f).SetTrans(Tween.TransitionType.Sine);
        }
        return n;
    }

    static void Sculpt(Node3D body, bool player, bool female = false)
    {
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
        if (player) Raider(body, female); else Kobold(body);
        // The blade narrows from a brass crossguard to a point.
        V hilt = new(-.36f, .84f, .31f), dir = new(-.36f, .83f, .33f);
        Taper(body, hilt - dir * .21f, hilt + dir * .11f, .028f, .03f, leather);
        Taper(body, hilt + dir * .11f, hilt + dir * (player ? .68f : .54f), .075f, 0, "a3becf", 4);
        Taper(body, hilt + new V(-.17f, .038f, .035f), hilt + new V(.1f, .15f, .035f), .026f, .026f, brass);
    }

    static void Raider(Node3D body, bool female)
    {
        const string gold = "c58738", iron = "364960";
        for (int i = -2; i <= 2; i++)
        {
            var fold = Taper(body, new(i * .144f, .23f + .018f * i * i, -.43f), new(i * .09f, 1.07f, -.12f), .12f, .07f, i % 2 == 0 ? "0a4b71" : "083858");
            fold.Scale = new(1, 1, .42f);
        }
        Oval(body, new(0, 1.085f, 0), new(.69f, .18f, .58f), "96816b");
        Oval(body, new(0, 1.293f, .056f), new(.38f, .46f, .39f), "cb8052");
        if (female)
        {
            for (int side = -1; side <= 1; side += 2)
                for (int j = 0; j < 7; j++)
                    Oval(body, new(side * (.18f + .012f * (j % 2)), 1.28f - j * .064f, .108f + .026f * j), new(.112f, .126f, .114f), "ce853b");
        }
        else
        {
            Oval(body, new(0, 1.16f, .193f), new(.36f, .26f, .21f), "7a3828");
            for (int i = -3; i <= 3; i++)
            {
                Curve(body, new(i * .039f, 1.218f, .224f), new(i * .063f, 1.06f, .352f),
                    new(i * .03f, .893f + .012f * i * i, .305f), .057f, i % 2 == 0 ? "a74e27" : "833822");
            }
        }
        Oval(body, new(0, 1.287f, .25f), new(.084f, .112f, .079f), "db9465");
        for (int s = -1; s <= 1; s += 2)
        {
            Oval(body, new(.085f * s, 1.31f, .231f), new(.045f, .029f, .029f), "201723");
            Taper(body, new(.147f * s, 1.16f, .2f), new(.19f * s, 1.38f, .12f), .044f, .074f, iron);
            Curve(body, new(.16f * s, 1.42f, .025f), new(.39f * s, 1.45f, .014f), new(.348f * s, 1.71f, -.118f), .084f, "e6c899");
            Taper(body, new(.175f * s, 1.428f, .023f), new(.228f * s, 1.447f, .02f), .094f, .093f, gold);
            if (!female) Curve(body, new(0, 1.224f, .265f), new(.097f * s, 1.22f, .337f), new(.19f * s, 1.141f, .308f), .035f, "c16a39");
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
        Curve(body, new(0, .57f, -.14f), new(.23f, .22f, -.62f), new(.4f, .73f, -.76f), .09f, russet);
        for (int i = -1; i <= 1; i++)
            Curve(head, new(i * .085f, .182f, -.046f), new(i * .126f, .315f, -.132f), new(i * .145f, .239f, -.375f), .061f, "713334");
        Taper(body, new(-.216f, 1.03f, -.118f), new(.117f, .704f, -.182f), .047f, .038f, "412437");
        Oval(body, new(.136f, .678f, -.21f), new(.224f, .19f, .142f), "6d3f31");
        Oval(body, new(.132f, .706f, -.279f), new(.039f, .04f, .021f), "ebb95d");
    }
}
