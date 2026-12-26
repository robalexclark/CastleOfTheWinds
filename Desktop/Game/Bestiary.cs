using Godot;
using V = Godot.Vector3;

public partial class Main
{
    // Use the original species numbers. Shared families reuse one mesh.
    static string Form(bool actTwo, int id) => actTwo ? id switch
    {
        9 => "kobold",
        13 or 14 or 15 or 16 => "beastman",
        >= 19 and <= 25 or >= 132 and <= 135 => "giant",
        29 or 30 => "serpent",
        31 => "lizard",
        >= 35 and <= 58 => new[] { "red", "blue", "frost", "green" }[(id - 35) / 6],
        65 or 66 => "slime",
        72 => "skeleton",
        73 => "corpse",
        >= 74 and <= 83 => "shade",
        93 => "rat",
        96 => "bat",
        94 or 98 or 99 => "wolf",
        100 or 101 => "bear",
        95 or 104 or 105 or 106 => "spider",
        97 or >= 118 and <= 121 => "fiend",
        >= 109 and <= 115 => "spirit",
        131 => "flame king",
        8 or 10 or 11 or 12 => "goblin",
        _ => "raider"
    } : id switch
    {
        7 => "kobold",
        6 or 8 or 9 or 10 => "goblin",
        11 or 12 or 13 => "beastman",
        16 or 17 or 18 => "giant",
        20 or 21 => "serpent",
        22 => "lizard",
        >= 25 and <= 32 => new[] { "red", "blue", "frost", "green" }[(id - 25) / 2],
        35 or 36 => "slime",
        42 => "skeleton",
        43 => "corpse",
        >= 44 and <= 48 => "shade",
        51 => "rat",
        54 => "bat",
        55 => "fiend",
        52 or 56 or 57 => "wolf",
        58 or 59 => "bear",
        53 or 62 or 63 or 64 => "spider",
        74 => "stone king",
        _ => "raider"
    };

    static void Skeleton(Node3D body)
    {
        const string bone = "c1b9a5", joint = "ac9674", hollow = "170f16";
        // Tilt the face up so the sockets read from the tactical camera.
        var skull = new Node3D { Position = new(0, 1.53f, .07f), RotationDegrees = new(-32, 0, 0) };
        body.AddChild(skull);
        Oval(skull, new(0, .045f, 0), new(.54f, .49f, .47f), bone);
        Oval(skull, new(0, -.093f, .09f), new(.41f, .20f, .28f), bone);
        Oval(skull, new(0, -.21f, .08f), new(.32f, .11f, .27f), joint);
        Taper(skull, new(0, -.122f, .23f), new(0, -.043f, .23f), .047f, .008f, hollow, 5);
        for (int i = -2; i <= 2; i++)
            Timber(skull, new(.053f * i, -.157f, .221f - .009f * i * i), new(.042f, .065f, .046f), bone);

        Taper(body, new(0, .64f, -.06f), new(0, 1.44f, -.04f), .055f, .044f, joint);
        Taper(body, new(0, .95f, .135f), new(0, 1.23f, .12f), .024f, .046f, bone);
        foreach (int s in new[] { -1, 1 })
        {
            Oval(skull, new(.109f * s, .014f, .199f), new(.172f, .176f, .115f), hollow);
            for (int i = 0; i < 4; i++)
            {
                float y = 1.19f - i * .088f;
                Curve(body, new(0, y, -.075f), new(s * (.51f - .014f * i * i), y - .06f, .07f),
                    new(0, y - .015f, .15f), .04f, bone);
            }
            V shoulder = new(s * .29f, 1.22f, 0), elbow = new(s * .39f, .92f, -.04f);
            V hand = new(s * .36f, .96f + .12f * s, .34f);
            Taper(body, new(0, 1.2f, .12f), shoulder, .03f, .047f, bone);
            Oval(body, shoulder, V.One * .15f, joint);
            Taper(body, shoulder, elbow, .046f, .036f, bone);
            foreach (int j in new[] { -1, 1 })
                Taper(body, elbow + V.Right * j * .039f, hand, .026f, .02f, bone);
            Oval(body, hand, new(.12f, .1f, .14f), joint);
            for (int j = -1; j <= 1; j++)
                Curve(body, hand + V.Right * j * .045f, hand + new V(j * .069f, .015f, .2f),
                    hand + new V(j * .05f, -.145f, .125f), .024f, bone);

            V hip = new(s * .123f, .65f, -.055f), knee = new(s * .204f, .36f, .11f + s * .105f);
            V ankle = new(s * .23f, .08f, -.1f + s * .13f);
            Taper(body, V.Up * .62f, hip + V.Up * .115f, .063f, .108f, joint);
            Taper(body, hip, knee, .058f, .039f, bone);
            Oval(body, knee, V.One * .134f, joint);
            Taper(body, knee, ankle, .05f, .031f, bone);
            Oval(body, ankle + V.Back * .064f, new(.125f, .1f, .25f), bone);
        }
    }

    static void Monster(Node3D b, string form)
    {
        string hide = form switch
        {
            "red" or "flame king" or "fiend" => "ad3320",
            "green" or "lizard" or "serpent" => "426535",
            "blue" => "215b89",
            "frost" => "adcdd7",
            "rat" => "68505b",
            "wolf" => "64707a",
            "bear" => "593938",
            "spider" => "3a2633",
            _ => "4a4658"
        };
        void Eyes(V center, float gap)
        {
            foreach (int s in new[] { -1, 1 }) Oval(b, center + V.Right * s * gap, new(.071f, .062f, .06f), "ff9234", true);
        }
        if (form == "skeleton") { Skeleton(b); return; }
        if (form == "kobold" || form == "beastman") { Sculpt(b, false); return; }
        if (form is "raider" or "giant" or "stone king" or "flame king" or "goblin" or "corpse")
        {
            Sculpt(b, true);
            if (form is "stone king" or "flame king" or "giant")
            {
                Taper(b, new(-.39f, .39f, .39f), new(-.39f, 1.59f, .39f), .067f, .054f, "774938");
                Timber(b, new(-.39f, 1.63f, .39f), new(.67f, .37f, .29f), hide);
                for (int j = -2; j <= 2; j++)
                    Taper(b, new(j * .079f, 1.48f, .14f), new(j * .124f, 1.89f - .05f * (j * j), .12f), .074f, 0, "e29741", 6);
                if (form == "flame king") for (int j = -3; j <= 3; j++)
                    Curve(b, new(j * .13f, 1, -.28f), new(j * .25f, 1.4f, -.21f), new(j * .16f, 2 - .08f * j * j, -.46f), .157f, "ef5a17");
            }
            if (form == "corpse") { Oval(b, new(0, 1.26f, .24f), new(.41f, .46f, .29f), "ddd3b6"); Eyes(new(0, 1.26f, .38f), .086f); }
            return;
        }
        if (form is "shade" or "spirit")
        {
            Taper(b, V.Up * .14f, V.Up * 1.16f, .42f, .225f, "383353");
            Oval(b, new(0, 1.23f, 0), new(.58f, .72f, .55f), "302744");
            Oval(b, new(0, 1.24f, .208f), new(.418f, .45f, .19f), "131022");
            Eyes(new(0, 1.28f, .30f), .076f);
            for (int j = -2; j <= 2; j++) Curve(b, new(j * .097f, .99f, .05f), new(j * .29f, .51f, -.19f), new(j * .26f, .06f, -.39f), .144f, "625582");
            return;
        }
        if (form == "slime")
        {
            for (int j = -1; j <= 1; j++) Oval(b, new(.24f * j, .22f, 0), new(.66f, .95f - .45f * j * j, .85f), "59ae66");
            Eyes(new(0, .48f, .36f), .116f); return;
        }
        if (form == "serpent")
        {
            for (int j = 0; j < 2; j++) Shape(b, new TorusMesh { InnerRadius = .19f, OuterRadius = .45f }, V.Up * (.14f + j * .18f), V.One, hide);
            Curve(b, new(0, .21f, 0), new(-.48f, .8f, 0), new(0, 1, .18f), .16f, hide);
            Oval(b, new(0, .97f, .17f), new(.44f, .34f, .43f), hide); Eyes(new(0, 1.02f, .33f), .125f); return;
        }
        if (form == "spider")
        {
            Oval(b, new(0, .38f, -.22f), new(.66f, .63f, .74f), hide);
            Oval(b, new(0, .36f, .2f), new(.54f, .4f, .41f), "743342");
            Eyes(new(0, .41f, .38f), .092f);
            foreach (int s in new[] { -1, 1 }) for (int i = 0; i < 4; i++)
            {
                V joint = new(s * .54f, .57f, .31f - .24f * i);
                Taper(b, new(0, .36f, 0), joint, .064f, .04f, hide, 6);
                Taper(b, joint, new(s * .67f, 0, .54f - .37f * i), .055f, .01f, hide, 6);
            }
            return;
        }
        bool wings = form is "red" or "green" or "frost" or "blue" or "bat" or "fiend";
        float y = form == "bat" ? 1.08f : form == "rat" ? .27f : .49f;
        Oval(b, new(0, y, -.1f), new(.62f, .67f, 1.05f), hide);
        Oval(b, new(0, y + .21f, .44f), new(.61f, .58f, .59f), hide);
        Oval(b, new(0, y + .12f, .73f), new(.38f, .27f, .47f), form == "rat" ? "ad7a68" : hide);
        Oval(b, new(0, y + .18f, .938f), new(.155f, .11f, .094f), "211b24");
        Eyes(new(0, y + .27f, .689f), .13f);
        foreach (int s in new[] { -1, 1 })
        {
            Taper(b, new(s * .166f, y + .38f, .39f), new(s * .27f, y + .7f, .24f), .111f, 0, hide, 7);
            if (form != "bat") foreach (float z in new[] { .16f, -.39f })
            {
                Taper(b, new(.19f * s, y, z), new(.237f * s, .07f, z + .045f), .126f, .078f, hide);
                Oval(b, new(.237f * s, .081f, z + .1f), new(.23f, .16f, .29f), hide);
            }
            if (!wings) continue;
            var elbow = new V(s * .75f, y + .84f, -.04f);
            Taper(b, new(0, y + .15f, 0), elbow, .114f, .058f, hide, 7);
            for (int j = 0; j < 5; j++)
            {
                V tip = new(s * (1.43f - .207f * j), y + .69f - .154f * j, -.41f - .132f * j);
                var web = Taper(b, elbow, tip, .148f, .029f, hide, 8);
                web.Scale = new(1, 1, .41f);
                Taper(b, elbow, tip, .035f, .01f, "302838", 6);
            }
        }
        Curve(b, new(0, y, -.4f), new(.43f, y + .22f, -.88f), new(.26f, y, -1.34f), form == "rat" ? .049f : .137f, hide);
    }
}
