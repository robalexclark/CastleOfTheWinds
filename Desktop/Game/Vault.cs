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
                Metallic = tint is "657e90" or "43576a" or "ddad61" or "d4a661" or "c58738" or "b6ccdd" or "d8e9ff" or "edbc70" or "abbccc" ? 1 : 0,
                Roughness = .82f,
                EmissionEnabled = glow,
                Emission = Ink(tint),
                EmissionEnergyMultiplier = 2
            }
        };
        parent.AddChild(m); return m;
    }
    static Texture2D Map(string name) => GD.Load<Texture2D>($"res://Materials/{name}.jpg");

    static StandardMaterial3D Masonry(string name, float scale) => new()
    {
        VertexColorUseAsAlbedo = true, VertexColorIsSrgb = true,
        AlbedoTexture = Map(name), NormalEnabled = true, NormalTexture = Map(name + "-n"),
        NormalScale = .88f, Uv1Triplanar = true, Uv1WorldTriplanar = true,
        Uv1Scale = V.One * scale, Roughness = .76f
    };

    readonly StandardMaterial3D pavingStone = Masonry("monastery_stone_floor", .35f);
    readonly StandardMaterial3D rampart = Masonry("castle_wall_slates", .43f);
    readonly StandardMaterial3D crag = Masonry("mossy_rock", .6f);
    readonly ShaderMaterial trail = new() { Shader = GD.Load<Shader>("res://Materials/Trail.gdshader") };
    readonly ShaderMaterial clothing = Relief(false), wood = Relief(true);

    static ShaderMaterial Relief(bool timber)
    {
        var material = new ShaderMaterial { Shader = GD.Load<Shader>("res://Materials/Relief.gdshader") };
        material.SetShaderParameter("grain", Map(timber ? "medieval_wood" : "mossy_rock"));
        material.SetShaderParameter("timber", timber);
        return material;
    }

    static SurfaceTool StoneSurface()
    {
        var st = new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);
        return st;
    }

    static void FinishStone(Node3D parent, SurfaceTool st, Material material)
    {
        st.GenerateNormals();
        st.Index();
        parent.AddChild(new MeshInstance3D { Mesh = st.Commit(), MaterialOverride = material });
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
        var player = new V(hero.Position.X, 0, hero.Position.Z);
        var pivot = Outdoors ? player : player + (floorCenter - player).LimitLength(camera.Size * .18f);
        var center = pivot + V.Up * .48f;
        camera.Position = center + eye * 16; camera.LookAt(center);
        lastPointer = null;
        miniMap.QueueRedraw();
        guideLayer.QueueRedraw();
        bool labels = (bool)prefs.GetValue("play", "labels", true);
        foreach (var sign in signs)
            sign.Visible = labels && sign.Position.DistanceTo(player) < camera.Size * .69f &&
                !view.Actors.Any(a => sign.Position.X == a.X && sign.Position.Z == a.Y);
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
        sun.LightColor = Ink(Outdoors ? "ffe3bf" : "95baff");
        sun.LightEnergy = Outdoors ? .82f : .51f;
        if (Outdoors) { Village(scene); return; }
        using var ground = StoneSurface();
        using var walls = StoneSurface();
        bool hasWalls = false;
        var paving = Rim(.47f);
        var wall = Rim(.42f);
        var tread = Rim(.445f).Select(v => v * new V(.91f, 1, .226f)).ToArray();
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
                var tint = Ink("c9eaff").Lerp(Ink("fff8ea"), rng.NextSingle());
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
                    Prop("door", V.Right * .38f, panel =>
                    {
                        for (int k = 0; k < 6; k++)
                            Timber(panel, new((k - 2.5f) * .126f, .32f, 0), new(.122f, .64f, .096f), k % 2 == 0 ? "a16340" : "895233");
                        foreach (float y in new[] { .13f, .52f })
                        {
                            Timber(panel, new(0, y, 0), new(.76f, .065f, .12f), "38343a");
                            for (int k = 0; k < 4; k++)
                                Oval(panel, new((k - 1.5f) * .195f, y, 0), new(.039f,.039f,.145f), "bf995e");
                        }
                    }, hinge);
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
                    for (int j = 0; j < 4; j++)
                    {
                        var step = p + new V(0, 0, .34f - .22f * j);
                        Slab(ground, step, 0, .08f + j * .08f, Ink("ffefd1"), tread);
                    }
                }
                else if (tile.Site != null) Sign(tile.Site, p + V.Up * .62f);
                continue;
            }

            hasWalls = true;
            var slate = Ink("6586a0").Lerp(Ink("97afbe"), rng.NextSingle() * .68f);
            var cuts = diagonals.Where(d => Open(x + d.X, z) && Open(x, z + d.Y) && !Open(x + d.X, z + d.Y)).ToArray();
            var rim = wall;
            if (cuts.Length != 0)
            {
                cutWalls[new(x, z)] = cuts;
                rim = CutRim(cuts);
                Slab(ground, p, -.11f, -.005f, Ink("def1ff"), paving);
            }
            Slab(walls, p, -.32f, .26f, slate.Darkened(.12f), rim);
            Slab(walls, p, .26f, .52f, slate, rim);
        }
        if (floors.Count != 0) FinishStone(terrain, ground, pavingStone);
        if (hasWalls) FinishStone(terrain, walls, rampart);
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
        hero.AddChild(new OmniLight3D { Position = new(0, 2.8f, 0), LightColor = Ink("ffbf7d"), LightEnergy = Outdoors ? .36f : 1.84f, OmniRange = Outdoors ? 4 : 6.3f, OmniAttenuation = .74f });
        opponents.Clear();
        foreach (var a in view.Actors)
        {
            var form = Form(second != null, a.Species);
            var actor = Figure(a.X, a.Y, false, form);
            opponents[a.Handle] = actor;
            actor.Rotation = new(0, Mathf.Atan2(state.X - a.X, state.Y - a.Y), 0);
            actor.AddChild(new Label3D
            {
                Text = a.Name, Visible = view.Actors.Length <= 6,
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
    ArrayMesh BakeFigure(Node3D body, bool building = false)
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
                var colors = arrays[(int)Mesh.ArrayType.Color];
                var pattern = colors.VariantType == Variant.Type.PackedColorArray ? colors.AsColorArray() : null;
                var normalMatrix = transform.Basis.Inverse().Transposed();
                surface.SetColor(mat.AlbedoColor);
                surface.SetUV(new(mat.Metallic, 0));
                for (int i = 0; i < positions.Length; i++)
                {
                    if (pattern != null) surface.SetColor(pattern[i] * mat.AlbedoColor);
                    surface.SetNormal((normalMatrix * normals[i]).Normalized());
                    surface.AddVertex(transform * positions[i]);
                }
                foreach (var i in indices) surface.AddIndex(offset + i);
                if (mat.EmissionEnabled) glowCount += positions.Length; else solidCount += positions.Length;
            }
            foreach (Node3D child in part.GetChildren()) Bake(child, transform * child.Transform);
        }
        Bake(body, Transform3D.Identity);
        solid.SetMaterial(building ? wood : clothing);
        var mesh = solid.Commit();
        if (glowCount > 0)
        {
            glow.SetMaterial(new StandardMaterial3D { EmissionEnabled = true, Emission = Ink("ffb31f"), EmissionEnergyMultiplier = 2 });
            glow.Commit(mesh);
        }
        return mesh;
    }

    readonly PlaneMesh shadow = new()
    {
        Size = new(.86f, .75f),
        Material = new StandardMaterial3D
        {
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            AlbedoTexture = new GradientTexture2D
            {
                Fill = GradientTexture2D.FillEnum.Radial, FillFrom = new(.5f,.5f), FillTo = new(1,.5f),
                Gradient = new Gradient { Colors = [Ink("0b0b13d9"), Ink("0b0b1300")] }
            }
        }
    };

    ArrayMesh MonsterMesh(string form)
    {
        if (!figures.TryGetValue(form, out var mesh))
        {
            var body = new Node3D();
            try
            {
                Monster(body, form);
                figures[form] = mesh = BakeFigure(body);
            }
            finally { body.Free(); }
        }
        return mesh;
    }

    Node3D Figure(int x, int z, bool player, string form = "hero")
    {
        float height = view.Cells[z * view.Width + x].Id is 18 or 19 ? .24f : 0;
        var n = new Node3D { Position = new(x, height, z) }; room.AddChild(n);
        var ring = Shape(n, new TorusMesh { InnerRadius = .41f, OuterRadius = .431f, Rings = 48, RingSegments = 6 }, V.Up * .018f, V.One, player ? "29b9b4" : "b43a1c", true);
        // Show the position ring through roofs without moving the buildings.
        if (player && Outdoors) ring.MaterialOverlay = new StandardMaterial3D
        {
            DepthTest = BaseMaterial3D.DepthTestEnum.Inverted,
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            AlbedoColor = Ink("65fff3b0")
        };
        n.AddChild(new MeshInstance3D
        {
            Mesh = shadow, Position = V.Up * .009f, Scale = height == 0 ? V.One : new(.9f, 1, .42f),
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
        });
        var mesh = player ? HeroMesh() : MonsterMesh(form);
        float scale = form switch
        {
            "stone king" or "flame king" => 1.59f,
            _ when Giant(form) => 1.18f,
            "bear" or "cave bear" => 1.13f,
            "rat" => .53f,
            "bat" => .61f,
            "creeper" or "scorpion" => .76f,
            "goblin" or "goblin fighter" or "spider" or "ant" => .72f,
            "kobold" => .87f,
            "hero" => .97f,
            _ => 1f
        };
        var model = new MeshInstance3D { Mesh = mesh, Scale = V.One * scale };
        if (player) model.Name = "HeroModel";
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

    // The portrait and map share the same silhouette. Keep only the current outfit.
    ItemKind?[] outfit;
    bool maiden;
    ArrayMesh champion;

    ArrayMesh HeroMesh()
    {
        var gear = new ItemKind?[13];
        foreach (var item in state.Equipment)
            if (item.Handle != 0) gear[item.Slot] = Kind(item.Handle);
        if (champion != null && maiden == state.Female && gear.SequenceEqual(outfit)) return champion;
        var body = new Node3D();
        try
        {
            Portrait(body, state.Female, gear);
            champion = BakeFigure(body);
            outfit = gear;
            maiden = state.Female;
            return champion;
        }
        finally { body.Free(); }
    }

    static void Mantle(Node3D body, bool cloak)
    {
        // Curved pleats sweep away from the calves. Stitch the border into the same surface.
        using var cloth = StoneSurface();
        V Point(int column, float drop)
        {
            float u = column / 16f - 1;
            float pleat = Mathf.Sin(17 * u + drop * .62f);
            return new V(u * (.255f + .154f * drop) + drop * drop * .077f,
                1.51f - .065f * u * u - drop * ((cloak ? 1.27f : .89f) - .17f * u * u + .034f * pleat),
                -.19f + .144f * u * u - drop * drop * .31f + .039f * pleat);
        }
        float[] rows = [0, .2f, .4f, .6f, .8f, .94f, 1];
        for (int i = 0; i < 32; i++) for (int j = 1; j < rows.Length; j++)
        {
            V a = Point(i, rows[j-1]), b = Point(i+1, rows[j-1]), c = Point(i, rows[j]), d = Point(i+1, rows[j]);
            foreach (var (x, y, z) in new[] { (a, b, c), (c, b, d) })
            {
                cloth.SetSmoothGroup(0);
                cloth.AddVertex(x); cloth.AddVertex(y); cloth.AddVertex(z);
                cloth.SetSmoothGroup(1);
                cloth.AddVertex(z); cloth.AddVertex(y); cloth.AddVertex(x);
            }
        }
        cloth.GenerateNormals();
        cloth.Index();
        Shape(body, cloth.Commit(), V.Zero, V.One, cloak ? "792940" : "14667a");
        for (int i = 0; i < 32; i++)
            Taper(body, Point(i, .94f), Point(i+1, .94f), .011f, .011f, "d4a661", 5);
        for (int s = -1; s <= 1; s += 2)
        {
            for (int i = 0; i < 12; i++)
            {
                float t = i / 11f;
                var p = new V(s * (.09f + t * .196f), 1.53f - t * .064f, -.04f + .07f * Mathf.Sin(i * 2));
                Curve(body, p, p + new V(s * .044f, .046f, .086f), p + new V(s * .067f, -.086f - .046f * Mathf.Cos(i), .151f), .054f, i % 3 == 0 ? "8c7764" : "ab9983");
            }
        }
    }

    static void RoundShield(Node3D body, V position)
    {
        const string gold = "c58738", iron = "364960";
        var shield = new Node3D { Position = position, Rotation = new(-.48f, .49f, 0) };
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
        const string russet = "893c29";
        const string leather = "39292a", bronze = "bf8246";
        V hips = new(0, .6f, -.14f), neck = new(0, 1.12f, .15f);
        Taper(body, hips, neck, .14f, .201f, "783728");
        Taper(body, hips, hips.Lerp(neck, .23f), .185f, .155f, leather);
        for (int s = -1; s <= 1; s += 2)
        {
            V foot = new(s * .185f, .075f, .14f * s), heel = foot + new V(.016f * s, .208f, -.144f);
            V knee = foot + new V(.027f * s, .344f, .065f);
            Taper(body, hips + V.Right * s * .082f, knee, .115f, .079f, russet);
            Taper(body, knee, heel, .074f, .055f, leather);
            Taper(body, heel, foot, .058f, .044f, russet);
            V shoulder = new(.178f * s, 1.02f, .13f), elbow = new(s * .31f, .756f, .053f);
            V hand = new(s * .33f, .71f - .12f * s, .35f);
            Taper(body, shoulder, elbow, .084f, .052f, russet);
            Taper(body, shoulder.Lerp(elbow, .29f), shoulder + V.Up * .065f, .116f, .066f, leather, 7);
            Taper(body, elbow, hand, .08f, .045f, leather);
            Taper(body, elbow.Lerp(hand,.69f),elbow.Lerp(hand,.77f),.066f,.064f,bronze);
            Oval(body, hand, new(.1f,.13f,.12f), russet);
            for (int k = -1; k <= 1; k++)
            {
                var toe = foot + new V(k * .043f, -.026f, .06f);
                Taper(body, toe, toe + new V(.033f * k, -.022f, .144f), .037f, 0, "d7be95", 5);
                if (s == 1) Taper(body, hand + V.Right * k * .037f, hand + new V(k * .058f,-.134f,.04f),.023f,0,"d7be95",5);
            }
            if (s == -1) PortraitWeapon(body, hand, 7);
        }
        var head = new Node3D { Position = new(0, 1.178f, .261f), Scale = new(.7f,.66f,.88f), Rotation = new(-.21f, 0, .07f) };
        body.AddChild(head);
        Oval(head, V.Zero, new(.55f, .49f, .52f), russet);
        Oval(head, new(0, -.07f, .218f), new(.275f, .18f, .35f), "b17144");
        Oval(head, new(0, -.027f, .38f), new(.105f, .076f, .082f), "371e26");
        for (int s = -1; s <= 1; s += 2)
        {
            var ear = Taper(head, new(.16f * s, .052f, 0), new(.45f * s, .237f, -.275f), .137f, 0, russet);
            ear.Scale = new(1, 1, .52f);
            Taper(head, new(.125f * s, .16f, 0), new(.24f * s, .4f, -.28f), .084f, 0, "5a3030");
            Oval(head, new(.124f * s, .032f, .219f), new(.125f, .084f, .067f), "351526").RotateZ(.42f * s);
            Oval(head, new(.128f * s, .034f, .247f), new(.074f, .032f, .027f), "ffb31f", true).RotateZ(.42f * s);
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
