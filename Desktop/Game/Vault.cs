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
    static MeshInstance3D Block(Node3D n, V p, V size, string tint) => Shape(n, new BoxMesh(), p, size, tint);

    void Orbit()
    {
        var eye = new V(Mathf.Sin(yaw), 1.38f, Mathf.Cos(yaw));
        var center = new V(state.X, 0, state.Y) - new V(eye.Z, 0, -eye.X) * 1.5f;
        camera.Position = center + eye * 16; camera.LookAt(center);
        var actors = System.Linq.Enumerable.ToArray(game.Actors());
        foreach (var wall in walls)
        {
            bool front = (wall.Position - hero.Position).Dot(eye) > .1f;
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
        var rng = new System.Random(64);
        string[] slate = { "475568", "39485d", "435165", "4c5d70", "3c4a5b" };
        string Stone() => slate[rng.Next(slate.Length)];
        for (int z = 0; z < scene.Height; z++) for (int x = 0; x < scene.Width; x++)
        {
            var tile = scene.Cells[z * scene.Width + x];
            if ((tile.Flags & 2) == 0) continue;
            var p = new V(x, 0, z);
            Block(room, p - V.Up * .12f, new(.99f, .23f, .99f), Stone());
            if (game.Wall(tile.Terrain))
            {
                var wall = new Node3D { Position = p }; room.AddChild(wall); walls.Add(wall);
                for (int i = 0; i < 4; i++) Block(wall, new(0, .2f + i * .4f, 0), new(.985f, .39f, .98f), Stone());
                Block(wall, new(0, 1.67f, 0), new(1, .15f, 1), "677683");
                if ((x + z) % 5 == 0)
                {
                    Block(wall, new(0, 1.85f, 0), new(.5f, .24f, .5f), "201e27");
                    Shape(wall, new SphereMesh(), new(0, 2.16f, 0), new(.33f, .6f, .33f), "ff9930", true);
                    wall.AddChild(new OmniLight3D { Position = new(0, 2.4f, 0), LightEnergy = 2.6f, LightColor = Ink("ff993c"), OmniRange = 5 });
                }
            }
            else if (rng.Next(6) == 0)
            {
                for (int j = 0; j < 3; j++) Block(room, p + new V(rng.NextSingle() * .6f, .025f, rng.NextSingle() * .45f), new(.15f, .06f, .08f), Stone()).RotateY(j);
            }
        }
        hero = Figure(state.X, state.Y, true);
        hero.AddChild(new OmniLight3D { Position = new(0, 2, 0), LightColor = Ink("ffd494"), LightEnergy = .85f, OmniRange = 4 });
        foreach (var a in game.Actors())
        {
            var actor = Figure(a.x, a.y, false);
            actor.Rotation = new(0, Mathf.Atan2(state.X - a.x, state.Y - a.y), 0);
            actor.AddChild(new Label3D
            {
                Text = game.Species(a.species),
                Position = V.Up * 1.8f,
                FontSize = 42,
                Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
                Modulate = Ink("ffc898")
            });
        }
    }
    Node3D Figure(int x, int z, bool player)
    {
        var n = new Node3D { Position = new(x, 0, z) }; room.AddChild(n);
        Shape(n, new TorusMesh { InnerRadius = .39f, OuterRadius = .43f }, V.Up * .035f, V.One, player ? "48daca" : "ee5637", true);
        var body = new Node3D(); n.AddChild(body);
        if (!player) body.Scale = V.One * .72f;
        string coat = player ? "186e86" : "a24a26", metal = player ? "aac4ce" : "64534b";
        Shape(body, new CylinderMesh { TopRadius = .25f, BottomRadius = .32f, Height = .7f, RadialSegments = 8 }, V.Up * .69f, V.One, coat);
        Block(body, new(0, .63f, 0), new(.59f, .11f, .54f), "452735");
        Block(body, new(0, .64f, .29f), new(.14f, .13f, .05f), "f7bc55");
        Block(body, new(0, 1.21f, 0), new(.43f, .41f, .4f), player ? "cd8855" : "ad4928");
        Block(body, new(0, 1.15f, .23f), new(.33f, .24f, .22f), player ? "713826" : "d1773b");
        for (int s = -1; s <= 1; s += 2)
        {
            Block(body, new(.15f * s, .17f, 0), new(.21f, .34f, .33f), "382433");
            Block(body, new(.115f * s, 1.28f, .215f), new(.08f, .048f, .04f), "fff5aa");
            Block(body, new(.31f * s, .85f, 0), new(.22f, .33f, .29f), metal).RotateZ(.24f * s);
            Shape(body, new CylinderMesh { Height = .4f, TopRadius = 0, BottomRadius = .11f, RadialSegments = 6 }, new(.25f * s, 1.47f, 0), V.One, player ? "e8dabc" : "ba522d").RotateZ(-s * .77f);
        }
        if (player)
        {
            Block(body, new(0, 1.45f, 0), new(.52f, .2f, .48f), metal);
            Block(body, new(0, .8f, -.29f), new(.62f, 1, .1f), "103057").RotateX(.18f);
            Shape(body, new CylinderMesh { Height = .09f, TopRadius = .33f, BottomRadius = .33f, RadialSegments = 10 }, new(.38f, .8f, .26f), V.One, "c78439").RotateX(Mathf.Pi / 2);
            Block(body, new(.38f, .8f, .32f), new(.2f, .2f, .07f), metal).RotateZ(.78f);
        }
        Block(body, new(-.48f, 1.04f, .24f), new(.095f, .85f, .09f), "dcedf9").RotateZ(.2f);
        Block(body, new(-.43f, .78f, .24f), new(.33f, .08f, .09f), "d59444");
        return n;
    }
}
