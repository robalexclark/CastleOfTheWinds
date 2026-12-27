using Godot;
using CastleOfTheWinds.Runtime;
using System.Linq;
using System.Collections.Generic;
using V = Godot.Vector3;

public partial class Main
{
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

    const float HalfTile = .498f, PierRadius = .24f;
    static V[] Rim(float corner)
    {
        const float r = HalfTile;
        return [new(-corner, 0, -r), new(corner, 0, -r), new(r, 0, -corner), new(r, 0, corner),
            new(corner, 0, r), new(-corner, 0, r), new(-r, 0, corner), new(-r, 0, -corner)];
    }

    static readonly Vector2I[] diagonals = [new(-1, -1), new(1, -1), new(1, 1), new(-1, 1)];
    readonly Dictionary<Vector2I, Vector2I[]> cutWalls = new();

    // Opposing cuts would erase an isolated wall. Keep a small stone pier.
    static bool IsPier(Vector2I[] cuts) => cuts.Length > 2 || (cuts.Length == 2 && cuts[0] == -cuts[1]);

    static V[] CutRim(Vector2I[] cuts)
    {
        if (IsPier(cuts))
            return [V.Forward * PierRadius, V.Right * PierRadius, V.Back * PierRadius, V.Left * PierRadius];
        var toward = cuts.Length == 1 ? cuts[0] : (cuts[0] + cuts[1]) / 2;
        var far = new V(-toward.X, 0, -toward.Y) * HalfTile;
        var side = new V(far.Z, 0, -far.X);
        return cuts.Length == 1 ? [side, far, -side] : [V.Zero, far + side, far - side];
    }

    static void Slab(SurfaceTool st, V p, float bottom, float top, Color tint, V[] rim)
    {
        void Face(V a, V b, V c)
        {
            st.AddVertex(a); st.AddVertex(b); st.AddVertex(c);
        }
        V foot = p + V.Up * bottom, cap = p + V.Up * top, edge = cap - V.Up * .045f;
        // A triangle's tile center lies on its edge. Inset the bevel toward its centroid.
        V center = rim.Length == 3 ? (rim[0] + rim[1] + rim[2]) / 3 : V.Zero;
        for (int i = 0; i < rim.Length; i++)
        {
            V a = rim[i], b = rim[(i + 1) % rim.Length];
            V u = cap + a.Lerp(center, .07f), v = cap + b.Lerp(center, .07f);
            st.SetColor(tint.Darkened(.25f));
            Face(foot + a, foot + b, edge + a);
            Face(edge + a, foot + b, edge + b);
            st.SetColor(tint.Lightened(.09f));
            Face(edge + a, edge + b, u);
            Face(u, edge + b, v);
            st.SetColor(tint);
            Face(cap + center, u, v);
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
    V floorCenter;
    void Orbit()
    {
        var eye = new V(Mathf.Sin(yaw), 1.25f, Mathf.Cos(yaw));
        // Center the revealed room beside the sidebar, keeping the hero in view at high zoom.
        var player = new V(hero.Position.X, 0, hero.Position.Z);
        var pivot = Outdoors ? player : player + (floorCenter - player).LimitLength(camera.Size * .33f);
        var center = pivot + new V(eye.Z, 0, -eye.X) * (camera.Size * .23f) + new V(eye.X, 0, eye.Z) * (camera.Size * .021f);
        camera.Position = center + eye * 16; camera.LookAt(center);
        bool labels = (bool)prefs.GetValue("play", "labels", true);
        foreach (var sign in signs)
            sign.Visible = labels && sign.Position.DistanceTo(player) < camera.Size * .69f &&
                !view.Actors.Any(a => sign.Position.X == a.X && sign.Position.Z == a.Y);
        foreach (var (house, _) in houses)
        {
            V diff = house.Position - player;
            var screenDistance = Mathf.Abs(diff.Dot(new V(eye.Z, 0, -eye.X)));
            float toward = diff.Dot(eye);
            float cut = toward > 0 ? (1 - Mathf.SmoothStep(1.15f, 2.7f, screenDistance)) * (1 - Mathf.SmoothStep(2.1f, 4.4f, toward)) : 0;
            house.Scale = new(house.Scale.X, Mathf.Lerp(1, .18f, cut), house.Scale.Z);
        }
    }

    bool SameTerrain(TacticalView scene)
    {
        if (lastScene == null || scene.Width != lastScene.Width || scene.Height != lastScene.Height) return false;
        for (int i = 0; i < scene.Cells.Length; i++)
        {
            var a = scene.Cells[i]; var b = lastScene.Cells[i];
            if (a.Id != b.Id || a.Wall != b.Wall || a.Enterable != b.Enterable || a.Explored != b.Explored || a.Site != b.Site || a.Trap != b.Trap) return false;
        }
        return true;
    }

    void BuildTerrain(TacticalView scene)
    {
        terrain?.QueueFree();
        terrain = new Node3D();
        AddChild(terrain);
        var previous = lastScene;
        lastScene = scene;
        houses.Clear(); signs.Clear();
        floors.Clear();
        cutWalls.Clear();
        PrepareStone();
        if (Outdoors) { Village(scene); return; }
        var ground = StoneSurface();
        var paving = Rim(.47f);
        var wall = Rim(.42f);
        bool Passage(int x, int z) => x >= 0 && x < scene.Width && z >= 0 && z < scene.Height &&
            scene.Cells[z * scene.Width + x] is { Wall: false } or { Id: 16 or 17 };
        bool Open(int x, int z) => Passage(x, z) && scene.Cells[z * scene.Width + x].Explored;
        for (int z = 0; z < scene.Height; z++) for (int x = 0; x < scene.Width; x++)
        {
            var tile = scene.Cells[z * scene.Width + x];
            if (!tile.Explored) continue;
            V p = new(x, 0, z);
            var rng = new System.Random(7919 * x + z);
            bool door = tile.Id is 16 or 17;
            if (Open(x, z))
            {
                floors.Add(new(x, z));
                var tint = Ink("87919b").Lerp(Ink("a99b85"), rng.NextSingle() * .65f);
                Slab(ground, p, -.11f, -.005f, tint, paving);
                if (door)
                {
                    var frame = new Node3D { Position = p };
                    terrain.AddChild(frame);
                    // Exploration changes the visible floor, never the axis of the door frame.
                    if (!Passage(x, z - 1) && !Passage(x, z + 1)) frame.RotateY(Mathf.Pi / 2);
                    foreach (int side in new[] { -1, 1 })
                        Timber(frame, new(.44f * side, .36f, 0), new(.12f, .72f, .18f), "624235");
                    var hinge = new Node3D { Name = "DoorHinge", Position = V.Left * .38f };
                    frame.AddChild(hinge);
                    Timber(hinge, new(.38f, .32f, 0), new(.76f, .64f, .1f), "b57842");
                    foreach (float y in new[] { .13f, .52f })
                        Timber(hinge, new(.38f, y, 0), new(.76f, .07f, .13f), "3e3232");
                    if (tile.Id == 16) Sign("Door", p + V.Up * .94f);
                    float angle = tile.Id == 17 ? Mathf.Pi / 2 : 0;
                    if (!Reduced && previous?.State.Area == state.Area && previous.Width == scene.Width &&
                        previous.Height == scene.Height && previous.Cells[z * scene.Width + x] is
                        { Explored: true, Id: 16 or 17 } old && old.Id != tile.Id)
                    {
                        hinge.RotateY(Mathf.Pi / 2 - angle);
                        hinge.CreateTween().TweenProperty(hinge, "rotation:y", angle, .16).SetTrans(Tween.TransitionType.Sine);
                    }
                    else hinge.RotateY(angle);
                }
                if (tile.Trap is { } trap)
                {
                    Shape(terrain, new TorusMesh { InnerRadius = .392f, OuterRadius = .43f }, p + V.Up * .02f, V.One, "da4825");
                    terrain.AddChild(new Sprite3D
                    {
                        Texture = TrapIcon(trap), Position = p + V.Up * .052f, PixelSize = .022f,
                        RotationDegrees = new(-90, 0, 0), TextureFilter = BaseMaterial3D.TextureFilterEnum.Nearest,
                        CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
                    });
                    Sign(trap.Name, p + V.Up * .71f);
                }
                if (tile.Id is 18 or 19)
                {
                    Sign(tile.Id == 18 ? "Ascend" : "Descend", p + V.Up * .72f);
                    for (int j = 0; j < 4; j++) Timber(terrain, p + new V(0, .04f + j * .08f, .34f - .22f * j), new(.86f, .09f, .24f), "a18e79");
                }
                else if (tile.Site != null) Sign(tile.Site, p + V.Up * .62f);
                continue;
            }

            var slate = Ink("404c62").Lerp(Ink("626276"), rng.NextSingle() * .55f);
            var cuts = diagonals.Where(d => Open(x + d.X, z) && Open(x, z + d.Y) && !Open(x + d.X, z + d.Y)).ToArray();
            var rim = wall;
            if (cuts.Length != 0)
            {
                cutWalls[new(x, z)] = cuts;
                rim = CutRim(cuts);
                Slab(ground, p, -.11f, -.005f, Ink("a29b8e"), paving);
            }
            Slab(ground, p, -.32f, .26f, slate.Darkened(.12f), rim);
            Slab(ground, p, .26f, .52f, slate, rim);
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
        for (int i = 0; i < scene.Cells.Length; i++)
        {
            if (scene.Cells[i].Loot is not { } loot) continue;
            var pos = new V(i % scene.Width, .24f, i / scene.Width);
            Oval(room, pos - V.Up * .22f, new(.73f, .035f, .60f), "242338");
            room.AddChild(new Sprite3D
            {
                Texture = GearIcon(loot.Icon), Position = pos, PixelSize = .019f,
                Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
            });
            if (loot.Count > 1) room.AddChild(new Label3D
            {
                Text = "×" + loot.Count, Position = pos + V.Up * .45f, FontSize = 28,
                Billboard = BaseMaterial3D.BillboardModeEnum.Enabled
            });
        }
        hero.AddChild(new OmniLight3D { Position = new(0, 2.8f, 0), LightColor = Ink("ffd494"), LightEnergy = Outdoors ? .23f : 1.25f, OmniRange = Outdoors ? 4 : 7 });
        foreach (var a in view.Actors)
        {
            var form = Form(second != null, a.Species);
            var actor = Figure(a.X, a.Y, false, form);
            actor.Rotation = new(0, Mathf.Atan2(state.X - a.X, state.Y - a.Y), 0);
            actor.AddChild(new Label3D
            {
                Text = a.Name,
                Position = V.Up * (Giant(form) ? 3.08f : 2.14f),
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
        float height = view.Cells[z * view.Width + x].Id is 18 or 19 ? .24f : 0;
        var n = new Node3D { Position = new(x, height, z) }; room.AddChild(n);
        Shape(n, new TorusMesh { InnerRadius = .41f, OuterRadius = .431f, Rings = 48, RingSegments = 6 }, V.Up * .018f, V.One, player ? "29b9b4" : "b43a1c", true);
        Oval(n, new(0, .01f, 0), height == 0 ? new(.79f, .019f, .58f) : new(.58f, .019f, .22f), "171722");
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
            _ when Giant(form) => 1.18f,
            "bear" or "cave bear" => 1.13f,
            "rat" => .53f,
            "bat" => .61f,
            "creeper" or "scorpion" => .76f,
            "goblin" or "goblin fighter" or "spider" or "ant" => .72f,
            "kobold" => .81f,
            _ => 1f
        };
        var model = new MeshInstance3D { Mesh = mesh, Scale = V.One * scale };
        n.AddChild(model);
        if (!player && !Reduced)
        {
            var sway = model.CreateTween().SetLoops();
            float bob = form is "bat" or "ghost" or "spectre" ? .16f : .036f;
            sway.TweenProperty(model, "position:y", bob, .94f).SetTrans(Tween.TransitionType.Sine);
            sway.TweenProperty(model, "position:y", 0, .94f).SetTrans(Tween.TransitionType.Sine);
        }
        return n;
    }

    static void Sculpt(Node3D body, bool player, bool female = false, ItemKind?[] equipped = null)
    {
        const string leather = "402531", brass = "d49645", steel = "52667b", fur = "b95529";
        bool Has(int slot) => equipped == null || equipped[slot] != null;
        bool armored = player && Has(0);
        string coat = player ? armored ? "156279" : "245468" : fur;
        // Stagger the feet and bend the knees, with a lower stance for the kobolds.
        for (int s = -1; s <= 1; s += 2)
        {
            V foot = new(.16f * s, .1f, .09f * s), knee = new(.17f * s, .36f, .1f + .08f * s);
            Oval(body, foot + V.Back * .044f, new(.19f, .18f, .32f), leather);
            Taper(body, foot, knee, .078f, .098f, Has(9) ? leather : "243341");
            Taper(body, knee, new(.106f * s, .64f, 0), .094f, .13f, player ? "243341" : "692d20");
            Oval(body, knee, new(.198f, .14f, .20f), armored ? steel : player ? "243341" : "81402c");
            V elbow = new(.33f * s, .75f, .11f), hand = new(.36f * s, .84f, .31f);
            Taper(body, new(.18f * s, 1, 0), elbow, .12f, .082f, coat);
            Taper(body, elbow, hand, .1f, .07f, Has(1) ? leather : coat);
            Oval(body, hand, new(.145f, .17f, .14f), player ? Has(6) ? leather : "cb8052" : fur);
            Oval(body, new(.242f * s, 1, .02f), new(.29f, .25f, .33f), armored ? steel : player ? coat : leather);
            if (armored) Oval(body, new(.248f * s, .96f, .02f), new(.31f, .08f, .35f), brass);
        }
        Taper(body, new(0, .47f, 0), new(0, .73f, 0), .28f, .2f, player ? "0b425d" : leather);
        Taper(body, new(0, .68f, 0), new(0, 1.06f, .048f), .205f, .265f, coat);
        if (Has(4))
        {
            Taper(body, new(0, .61f, 0), new(0, .70f, 0), .259f, .23f, leather);
            Oval(body, new(0, .66f, .24f), new(.13f, .12f, .055f), brass);
        }
        if (player) Raider(body, female, Has); else Kobold(body);
        if (equipped?[10] != null)
        {
            foreach (var side in new[] { -1, 1 })
                Taper(body, new(side * .13f, 1.07f, .26f), new(0, .88f, .31f), .009f, .009f, brass);
            Oval(body, new(0, .87f, .31f), new(.095f, .125f, .045f), brass);
        }
        if (!Has(2)) return;
        // The blade narrows from a brass crossguard to a point.
        V hilt = new(-.36f, .84f, .31f), dir = new(-.36f, .83f, .33f);
        int weapon = equipped?[2]?.Variant ?? 0;
        if (weapon is 1 or 3 or 4 or 5 or 6 or 8 or 9 or 10 or 11 or 13 or 15)
        {
            bool pole = weapon is 5 or 6;
            var head = hilt + dir * (pole ? .73f : .52f);
            Taper(body, hilt - dir * (pole ? .85f : .26f), head, .032f, .027f, "754630");
            var across = new V(.9f, .39f, 0);
            if (weapon == 6) Taper(body, head, head + dir * .21f, .072f, 0, "bcd8e3", 4);
            else if (weapon is 3 or 11)
                Timber(body, head, new(.35f, .16f, .17f), "899eb2").RotateZ(.41f);
            else if (weapon is 4 or 10 or 13)
                Taper(body, head, head - across * .19f, .055f, .18f, "b1c6d7", 6).Scale = new(1, 1, .24f);
            else if (!pole) Oval(body, head, V.One * .21f, weapon == 1 ? "754630" : "899eb2");
            return;
        }
        Taper(body, hilt - dir * .21f, hilt + dir * .11f, .028f, .03f, leather);
        Taper(body, hilt + dir * .11f, hilt + dir * (weapon == 2 ? .4f : player ? .68f : .54f), .075f, 0, "a3becf", 4);
        Taper(body, hilt + new V(-.17f, .038f, .035f), hilt + new V(.1f, .15f, .035f), .026f, .026f, brass);
    }

    static void Raider(Node3D body, bool female, System.Func<int, bool> worn)
    {
        const string gold = "c58738", iron = "364960";
        if (worn(11)) for (int i = -2; i <= 2; i++)
        {
            var fold = Taper(body, new(i * .144f, .23f + .018f * i * i, -.43f), new(i * .09f, 1.07f, -.12f), .12f, .07f, i % 2 == 0 ? "0a4b71" : "083858");
            fold.Scale = new(1, 1, .42f);
        }
        Oval(body, new(0, 1.085f, 0), new(.69f, .18f, .58f), "96816b");
        Oval(body, new(0, 1.293f, .056f), new(.38f, .46f, .39f), "cb8052");
        if (female)
        {
            Curve(body, new(-.053f, 1.22f, .23f), new(0, 1.198f, .24f), new(.053f, 1.22f, .23f), .009f, "853831");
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
            if (!female) Curve(body, new(0, 1.224f, .265f), new(.097f * s, 1.22f, .337f), new(.19f * s, 1.141f, .308f), .035f, "c16a39");
            if (!worn(12)) continue;
            Taper(body, new(.147f * s, 1.16f, .2f), new(.19f * s, 1.38f, .12f), .044f, .074f, iron);
            Curve(body, new(.16f * s, 1.42f, .025f), new(.39f * s, 1.45f, .014f), new(.348f * s, 1.71f, -.118f), .084f, "e6c899");
            Taper(body, new(.175f * s, 1.428f, .023f), new(.228f * s, 1.447f, .02f), .094f, .093f, gold);
        }
        if (worn(12))
        {
            Oval(body, new(0, 1.385f, .04f), new(.46f, .41f, .48f), iron);
            Taper(body, new(0, 1.344f, .04f), new(0, 1.39f, .04f), .235f, .234f, gold);
            Oval(body, new(0, 1.407f, .04f), new(.052f, .408f, .489f), gold);
        }
        else
        {
            string hair = female ? "ce853b" : "a74e27";
            Oval(body, new(0, 1.416f, .024f), new(.406f, .25f, .44f), hair);
            for (int i = -2; i <= 2; i++)
                Oval(body, new(.069f * i, 1.419f + .01f * i, .18f - .012f * i * i), new(.127f, .15f, .13f), hair);
        }
        if (!worn(5)) return;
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
