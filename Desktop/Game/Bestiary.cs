using Godot;
using V = Godot.Vector3;

public partial class Main
{
    // Species numbers differ by act. Age variants share their dragon's mesh.
    static string Form(bool actTwo, int id) => actTwo ? id switch
    {
        0 => "wizard", 1 => "thief", 2 => "bandit", 3 => "warrior", 4 => "berserker", 5 => "necromancer",
        8 => "goblin", 9 => "kobold", 10 => "hobgoblin", 11 => "orc", 12 => "goblin fighter",
        13 => "rat-man", 14 => "wolf-man", 15 => "bear-man", 16 => "bull-man",
        19 => "ogre", 20 => "troll", 21 => "fire giant", 22 => "frost giant",
        23 => "hill giant", 24 => "stone giant", 25 => "two heads",
        29 => "serpent", 30 => "viper", 31 => "lizard",
        >= 35 and <= 40 => "red", >= 41 and <= 46 => "blue", >= 47 and <= 52 => "frost", >= 53 and <= 58 => "green",
        65 => "slime", 66 => "glob", 72 => "skeleton", 73 => "corpse",
        74 => "ghost", 75 => "spectre", 76 => "vampire", 77 => "tunnel wight", 78 => "barrow wight",
        79 => "castle wight", 80 => "pale wraith", 81 => "dark wraith", 82 => "abyss wraith", 83 => "shadow",
        93 => "rat", 94 => "dog", 95 => "creeper", 96 => "bat", 97 => "manticore",
        98 => "wolf", 99 => "white wolf", 100 => "bear", 101 => "cave bear",
        104 => "ant", 105 => "spider", 106 => "scorpion",
        109 => "air", 110 => "earth", 111 => "fire", 112 => "water", 113 => "magma", 114 => "ice", 115 => "dust",
        118 => "spiked devil", 119 => "horned devil", 120 => "ice devil", 121 => "abyss fiend",
        126 => "bronze", 127 => "iron", 128 => "marble", 129 => "wood",
        131 => "flame king", 132 => "hill giant", 133 => "stone king", 134 => "frost giant", 135 => "stone giant",
        136 => "prisoner",
        _ => "unknown"
    } : id switch
    {
        0 => "thief", 1 => "bandit", 2 => "warrior", 3 => "berserker",
        6 => "goblin", 7 => "kobold", 8 => "hobgoblin", 9 => "orc", 10 => "goblin fighter",
        11 => "rat-man", 12 => "wolf-man", 13 => "bear-man",
        16 => "ogre", 17 => "troll", 18 => "hill giant",
        20 => "serpent", 21 => "viper", 22 => "lizard",
        25 or 26 => "red", 27 or 28 => "blue", 29 or 30 => "frost", 31 or 32 => "green",
        35 => "slime", 36 => "glob", 42 => "skeleton", 43 => "corpse", 44 => "ghost",
        45 => "tunnel wight", 46 => "barrow wight", 47 => "pale wraith", 48 => "shadow",
        51 => "rat", 52 => "dog", 53 => "creeper", 54 => "bat", 55 => "manticore",
        56 => "wolf", 57 => "white wolf", 58 => "bear", 59 => "cave bear",
        62 => "ant", 63 => "spider", 64 => "scorpion", 71 => "bronze", 72 => "wood", 74 => "stone king",
        _ => "unknown"
    };

    static void Skeleton(Node3D body)
    {
        const string bone = "c1b9a5", joint = "ac9674", hollow = "170f16";
        // Tilt the face up so the sockets read from the tactical camera.
        var skull = new Node3D { Position = new(0, 1.49f, .07f), Scale = new(.62f, .7f, .72f), RotationDegrees = new(-32, 0, 0) };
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
            Oval(skull, new(.109f * s, .014f, .199f), new(.155f, .128f, .098f), hollow);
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

    static void WalkingCorpse(Node3D b)
    {
        const string skin = "819361", cloth = "634141", wound = "521e24";
        Taper(b, new(0, .53f, -.1f), new(-.05f, 1.06f, .13f), .2f, .29f, cloth);
        for (int i = -2; i <= 2; i++)
            Taper(b, new(i * .084f, .72f, .085f), new(i * .105f, .29f + .09f * ((i + 2) % 2), .14f), .09f, .013f, cloth);
        var head = new Node3D { Position = new(-.09f, 1.24f, .24f), Scale = new(.64f,.72f,.75f), RotationDegrees = new(-24, 0, 19) };
        b.AddChild(head);
        Oval(head, V.Zero, new(.51f, .56f, .49f), skin);
        Oval(head, new(.105f, .2f, .086f), new(.24f, .122f, .21f), wound);
        Oval(head, new(0, -.124f, .188f), new(.235f, .175f, .094f), "2e1920");
        for (int j = -1; j <= 1; j++) Timber(head, new(j * .062f, -.078f, .238f), new(.039f, .053f, .03f), "e4cc92");
        foreach (int s in new[] { -1, 1 })
        {
            Oval(head, new(.105f * s, .037f, .208f), new(.165f, .134f, .083f), "312629");
            if (s == -1) Oval(head, new(-.105f, .037f, .246f), V.One * .076f, "e5d497", true);
            V knee = new(.16f * s, .34f, .12f + .15f * s), foot = new(.21f * s, .08f, -.13f + .22f * s);
            Taper(b, new(.12f * s, .62f, -.1f), knee, .127f, .093f, "393036");
            Taper(b, knee, foot, .092f, .058f, skin);
            Oval(b, foot + V.Back * .07f, new(.19f, .16f, .33f), "43312a");
            V shoulder = new(.3f * s, 1.02f, .1f), elbow = new(.41f * s, .92f + .15f * s, .42f);
            V hand = new(.33f * s, .92f + .22f * s, .79f);
            Taper(b, shoulder, elbow, .14f, .078f, cloth);
            Taper(b, elbow, hand, .092f, .054f, skin);
            Taper(b, elbow.Lerp(hand, .4f), elbow.Lerp(hand, .56f), .083f, .079f, wound);
            Oval(b, hand, new(.17f, .112f, .18f), skin);
            for (int j = -1; j <= 1; j++)
                Curve(b, hand + V.Right * .05f * j, hand + new V(.094f * j, .02f, .18f),
                    hand + new V(.093f * j, -.169f, .16f), .036f, skin);
        }
    }

    static bool Giant(string form) => form is "hill giant" or "stone giant" or "two heads" or "fire giant"
        or "frost giant" or "ogre" or "troll" or "stone king" or "flame king";

    static void Humanoid(Node3D b, string form)
    {
        bool giant = Giant(form);
        bool statue = form is "bronze" or "iron" or "marble" or "wood";
        bool mage = form is "wizard" or "necromancer";
        bool beast = form.EndsWith("-man");
        bool goblin = form is "orc" or "goblin" or "hobgoblin" or "goblin fighter";
        bool devil = form is "spiked devil" or "horned devil" or "ice devil" or "abyss fiend";
        string skin = form switch
        {
            "bronze" => "ac744c", "iron" => "657387", "marble" => "b1afa9", "wood" => "8c532b",
            "fire giant" or "flame king" => "c64e24", "frost giant" or "ice devil" => "81c1d8",
            "stone king" or "stone giant" => "828287", "ogre" => "b28c53", "troll" => "66865d",
            "orc" => "69864a", "hobgoblin" => "ab5126", "goblin" or "goblin fighter" => "95ae55",
            "rat-man" => "94746c", "wolf-man" => "6d7988", "bull-man" or "bear-man" => "613a2b",
            "vampire" or "necromancer" => "c4b6b6", "tunnel wight" or "castle wight" or "barrow wight" => "64928b",
            "abyss fiend" => "502555", "horned devil" or "spiked devil" => "b33429",
            _ => "b97952"
        };
        string coat = form switch
        {
            "wizard" => "394792", "necromancer" => "3c214a", "vampire" => "581428",
            "warrior" or "castle wight" or "goblin fighter" => "4c6177",
            "thief" or "tunnel wight" => "302936", "barrow wight" => "625238", "prisoner" => "ab976f",
            "berserker" or "troll" or "ogre" => skin,
            _ => statue || beast || devil ? skin : "753829"
        };
        string trim = statue ? skin : "463132";
        float width = giant || beast || form == "orc" ? .35f : .256f;
        Taper(b, V.Up * .55f, V.Up * 1.06f, .149f, width, coat).Scale = new(1, 1, .79f);
        Taper(b, V.Up * 1.06f, V.Up * 1.16f, width, .112f, coat).Scale = new(1, 1, .79f);
        Taper(b, V.Up * 1.08f, V.Up * 1.26f, .096f, .078f, skin);
        Taper(b, V.Up * .47f, V.Up * .67f, .246f, .16f, coat).Scale = new(1, 1, .82f);
        Taper(b, V.Up * .615f, V.Up * .69f, .201f, .187f, trim).Scale = new(1, 1, .86f);
        if (!beast && !devil && !statue)
        {
            Timber(b, new(0, .653f, .168f), new(.078f, .058f, .02f), "d4a661");
            Taper(b, new(-.206f, 1.098f, .123f), new(.125f, .674f, .133f), .038f, .029f, trim, 6);
        }
        if (mage || form == "vampire") Taper(b, V.Up * .05f, V.Up * .94f, .377f, .204f, coat);
        foreach (int s in new[] { -1, 1 })
        {
            V foot = new(s * .167f, .09f, s * .091f), shoulder = new(s * width, 1, 0);
            V knee = foot + new V(.014f * s, .238f, .056f);
            Taper(b, new(s * .115f, .575f, 0), knee, .105f, .078f, trim);
            Taper(b, foot, knee + V.Up * .037f, .061f, .087f, trim);
            Taper(b, foot - V.Up * .086f + V.Back * .046f, foot, .084f, .069f, trim, 8).Scale = new(1,1,1.66f);
            V hand = new(s * (width + .105f), .805f - s * .092f, .324f);
            V elbow = new(s * (width + .093f), .771f, .071f);
            Taper(b, shoulder, elbow, .091f, .063f, coat);
            Taper(b, shoulder.Lerp(elbow, .35f), shoulder + V.Up * .075f, .115f, .077f, coat, 8);
            Taper(b, elbow, hand, .076f, .046f, mage ? coat : skin);
            Taper(b, elbow.Lerp(hand,.29f), elbow.Lerp(hand,.81f), .077f, .056f, trim);
            Oval(b, hand, new(.113f,.138f,.12f), skin);
            if (form == "vampire")
                Taper(b, shoulder, new(s * .58f, 1.53f, -.16f), .18f, 0, "a20e29", 5);
            if (s == 1 || form == "prisoner") continue;
            if (mage || giant)
            {
                V top = hand + V.Up * .59f;
                Taper(b, hand - V.Up * .89f, top, .049f, .05f, trim);
                if (mage) Oval(b, top, V.One * .21f, "efb64c", true);
                else Timber(b, top, new(.57f, .318f, .36f), "696374");
            }
            else if (statue) Taper(b, hand, hand + new V(-.234f, .58f, .083f), .085f, 0, skin, 4);
            else if (!devil) PortraitWeapon(b, hand, 7);
        }
        for (int i = 0; i < (form == "two heads" ? 2 : 1); i++)
        {
            var h = new Node3D { Position = new(form == "two heads" ? i * .454f - .227f : 0, 1.29f, .07f),
                Scale = giant ? new(.87f,.87f,.92f) : new(.66f,.73f,.75f), RotationDegrees = new(-16, 0, 0) };
            b.AddChild(h);
            Taper(h, new(0, -.231f, .065f), V.Zero, .128f, .211f, skin, 9);
            Taper(h, V.Zero, V.Up * .184f, .211f, .18f, skin, 9);
            Taper(h, V.Up * .184f, V.Up * .246f, .18f, .087f, skin, 9);
            Taper(h, new(0, -.094f, .234f), new(0, .064f, .174f), .041f, .022f, skin, 5);
            if (beast || form is "troll" or "ogre")
            {
                Oval(h, new(0, -.082f, .207f), new(.322f, .244f, .346f), skin);
                Oval(h, new(0, -.043f, .372f), new(.157f, .091f, .073f), "2a2126");
            }
            if (mage || giant || form == "berserker")
                Taper(h, new(0, -.4f, .266f), new(0, -.118f, .152f), .028f, .174f, mage ? "c1b9a7" : "562d22");
            if (form is "thief" or "necromancer" or "bandit")
            {
                Oval(h, new(0, .056f, -.074f), new(.546f, .575f, .49f), coat);
                Oval(h, new(0, -.094f, .17f), new(.413f, .233f, .239f), trim);
            }
            if (form is "berserker" or "vampire" or "prisoner" or "hill giant" or "frost giant")
            {
                string hair = form == "berserker" ? "994126" : form == "frost giant" ? "bfcdd1" : "38252a";
                Oval(h, new(0, .162f, -.053f), new(.501f, .286f, .47f), hair);
                foreach (int s in new[] { -1, 1 })
                    Taper(h, new(s * .185f, .19f, -.036f), new(s * .235f, -.193f, -.149f), .085f, .052f, hair);
            }
            if (form.EndsWith("wight") || form is "warrior" or "goblin fighter")
                foreach (int side in new[] { -1, 1 })
                    Taper(h, new(side * .03f, .039f, .228f), new(side * .182f, .109f, .131f), .031f, .049f, trim);
            if (form == "wizard") Taper(h, V.Up * .138f, new(-.12f, .67f, -.08f), .346f, .015f, coat);
            if (statue || form is "warrior" or "goblin fighter" or "castle wight")
                Taper(h, V.Up * .09f, V.Up * .32f, .27f, .176f, coat);
            foreach (int s in new[] { -1, 1 })
            {
                Oval(h, new(s * .086f, .034f, .182f), new(.077f, .034f, .04f), "221d22", devil || form.EndsWith("wight"));
                if (goblin || form == "troll") Taper(h, new(s * .17f, 0, 0), new(s * .448f, .173f, -.04f), .105f, 0, skin);
                if (goblin || form == "vampire") Taper(h, new(s * .105f, -.16f, .176f), new(s * .111f, -.036f, .29f), .048f, 0, "ead9af");
                if (devil || form is "bull-man" or "flame king" or "stone king")
                    Curve(h, new(.17f * s, .122f, 0), new(.461f * s, .18f, 0), new(.41f * s, .55f, -.112f), .108f, "dfc497");
                if (form == "wolf-man") Taper(h, new(.149f * s, .15f, 0), new(.23f * s, .391f, -.06f), .101f, 0, skin);
                if (form is "rat-man" or "bear-man") Oval(h, new(.21f * s, .2f, 0), V.One * (form == "rat-man" ? .261f : .15f), skin);
            }
        }
        if (statue) Taper(b, V.Zero, V.Up * .09f, .434f, .409f, skin, 8);
        if (form is "spiked devil" or "flame king" or "fire giant")
            for (int j = -3; j <= 3; j++)
                Curve(b, new(j * .117f, .87f, -.196f), new(j * .23f, 1.39f, -.29f),
                    new(j * .166f, 1.91f - .084f * j * j, -.38f), .115f, form == "spiked devil" ? "dcc599" : "f27622");
    }

    static void Elemental(Node3D b, string form)
    {
        string tint = form switch
        {
            "air" => "a6c5d7", "dust" => "c59155", "ice" => "74d5ef", "fire" => "f36514",
            "water" => "217eb5", "magma" => "7c3223", _ => "866448"
        };
        if (form is "air" or "dust" or "water")
        {
            for (int i = 0; i < 7; i++)
            {
                float r = .09f + .057f * i;
                var ring = Shape(b, new TorusMesh { InnerRadius = r * .31f, OuterRadius = r },
                    new(.09f * Mathf.Sin(i), .12f + i * .163f, 0), V.One, tint);
                ring.RotateZ(.19f * Mathf.Cos(i));
            }
        }
        else
        {
            Oval(b, V.Up * .62f, new(.7f, 1.16f, .7f), tint);
            for (int i = -3; i <= 3; i++)
            {
                V p = new(i * .152f, .63f + .079f * (i % 2), .08f * (i % 3));
                if (form is "earth" or "magma")
                {
                    Timber(b, p, new(.28f, 1.14f - .056f * i * i, .58f), tint).RotateZ(i * .11f);
                    if (form == "magma")
                        Taper(b, p + V.Back * .305f, p + new V(.067f, .47f, .31f), .034f, .007f, "ffa330", 5);
                }
                else if (form == "ice") Taper(b, p - V.Up * .31f, new(.216f * i, 1.74f - .09f * i * i, -.19f), .202f, 0, tint, 5);
                else Curve(b, p - V.Up * .29f, p + new V(.158f, .52f, 0), new(i * .199f, 1.78f - i * i * .077f, -.23f), .205f, i % 2 == 0 ? tint : "f7ac28");
            }
        }
        Oval(b, new(0, 1.026f, .173f), new(.52f, .489f, .45f), tint);
        foreach (int s in new[] { -1, 1 })
            Oval(b, new(s * .101f, 1.085f, .378f), V.One * .082f, "ff9324", true);
    }

    static void Wing(Node3D b, int side, float y, string hide)
    {
        V shoulder = new(0, y + .178f, 0), elbow = new(side * .766f, y + .846f, .321f);
        Taper(b, shoulder, elbow, .104f, .06f, hide);
        using var web = new SurfaceTool();
        web.Begin(Mesh.PrimitiveType.Triangles);
        V last = shoulder;
        for (int i = 0; i < 5; i++)
        {
            V tip = new(side * (.27f + .323f * i), y + .51f + .103f * i, -1.07f + .049f * i * i);
            Taper(b, elbow, tip, .042f, .009f, "392a35", 7);
            V notch = last.Lerp(tip, .5f).Lerp(elbow, .22f);
            foreach (var end in new[] { last, tip })
            {
                web.AddVertex(elbow); web.AddVertex(notch); web.AddVertex(end);
                web.AddVertex(end); web.AddVertex(notch); web.AddVertex(elbow);
            }
            last = tip;
        }
        web.GenerateNormals();
        web.Index();
        Shape(b, web.Commit(), V.Zero, V.One, hide);
    }

    static void Monster(Node3D b, string form)
    {
        void Eyes(V center, float gap)
        {
            foreach (int s in new[] { -1, 1 }) Oval(b, center + V.Right * s * gap, new(.071f, .062f, .06f), "ff9234", true);
        }
        if (form == "skeleton") { Skeleton(b); return; }
        if (form == "corpse") { WalkingCorpse(b); return; }
        if (form == "kobold") { Kobold(b); return; }
        if (form is "air" or "earth" or "water" or "fire" or "magma" or "dust" or "ice") { Elemental(b, form); return; }
        if (form is "ghost" or "spectre" or "shadow" || form.EndsWith("wraith"))
        {
            string veil = form switch
            {
                "ghost" => "c5dbd8", "spectre" => "73b59f", "pale wraith" => "879eb4",
                "dark wraith" => "342552", "abyss wraith" => "61294e", _ => "221d30"
            };
            Taper(b, V.Up * .14f, V.Up * 1.16f, .135f, .304f, veil);
            Oval(b, new(0, 1.23f, 0), new(.58f, .72f, .55f), veil);
            Oval(b, new(0, 1.24f, .208f), new(.418f, .45f, .19f), "131022");
            Eyes(new(0, 1.28f, .30f), .076f);
            for (int j = -2; j <= 2; j++) Curve(b, new(j * .097f, .99f, .05f), new(j * .29f, .51f, -.19f), new(j * .26f, .06f, -.39f), .144f, veil);
            return;
        }
        if (form is "slime" or "glob")
        {
            for (int j = -1; j <= 1; j++) Oval(b, new(.24f * j, .22f, 0), new(.66f, .95f - .45f * j * j, .85f), form == "slime" ? "59ae66" : "49a9bd");
            Eyes(new(0, .48f, .36f), .116f); return;
        }
        if (form is "serpent" or "viper")
        {
            bool viper = form == "viper";
            string scales = viper ? "925431" : "456042", stripe = viper ? "522d25" : "223d32";
            // A continuous, narrowing spiral lifts into a striking S-curve.
            V Spine(float t)
            {
                float angle = t * Mathf.Tau * 1.58f;
                if (t < 1)
                    return new V(Mathf.Cos(angle) * .44f, .065f + t * .25f, Mathf.Sin(angle) * .36f) * new V(1.2f - .62f * t, 1, 1);
                float u = t - 1;
                return new(-.224f + .224f * u, .315f + .603f * u, -.174f - .17f * Mathf.Sin(u * Mathf.Pi) + .256f * u);
            }
            using var coil = StoneSurface();
            V[] last = new V[12], ring = new V[12];
            for (int i = 0; i <= 56; i++)
            {
                float t = i < 40 ? i / 40f : 1 + (i - 40) / 16f;
                V tangent = (Spine(t + .01f) - Spine(t - .01f)).Normalized();
                V up = (t < 1 ? V.Up : V.Back).Slide(tangent).Normalized();
                float radius = .014f + .098f * Mathf.Min(1, t * 3) - .044f * Mathf.Max(0, t - 1);
                for (int j = 0; j < 12; j++)
                    ring[j] = Spine(t) + up.Rotated(tangent, j * Mathf.Tau / 12) * radius;
                if (i > 0) for (int j = 0; j < 12; j++)
                {
                    int next = (j + 1) % 12;
                    coil.SetColor(Ink((i + Mathf.Abs(j - 6) / 2) % 5 < 2 ? stripe : scales));
                    coil.AddVertex(last[j]); coil.AddVertex(ring[j]); coil.AddVertex(last[next]);
                    coil.AddVertex(last[next]); coil.AddVertex(ring[j]); coil.AddVertex(ring[next]);
                }
                (ring, last) = (last, ring);
            }
            coil.GenerateNormals();
            coil.Index();
            Shape(b, coil.Commit(), V.Zero, V.One, "ffffff");
            V head = Spine(2);
            Taper(b, head - V.Back * .09f, head + V.Back * .243f, viper ? .195f : .15f, .073f, scales, 9).Scale = new(1,1,.58f);
            Taper(b, head - V.Up * .054f, head + new V(0,-.12f,.226f), .105f, .056f, "ac8653", 8).Scale = new(1,1,.45f);
            Eyes(head + new V(0,.041f,.115f), .084f);
            foreach (int s in new[] { -1, 1 })
                Taper(b, head + new V(.052f*s,0,.182f), head + new V(.049f*s,-.114f,.214f), .022f, 0, "e2dcbe", 6);
            return;
        }
        if (form == "creeper")
        {
            for (int i = 0; i < 6; i++)
                Oval(b, new(.109f * Mathf.Sin(i), .262f, -.61f + .218f * i), new(.59f, .45f, .403f), i % 2 == 0 ? "958642" : "6d6a2e");
            for (int i = -3; i <= 3; i++)
                Curve(b, new(-.1f, .331f, .48f), new(i * .225f, .286f, .87f), new(i * .13f, .79f - .053f * i * i, 1), .065f, "ab7234");
            return;
        }
        if (form is "spider" or "ant" or "scorpion")
        {
            string shell = form == "ant" ? "b83b21" : form == "spider" ? "3a2633" : "a96a33";
            Oval(b, new(0, .38f, -.26f), new(.66f, .562f, .74f), shell);
            Oval(b, new(0, .36f, .2f), new(.51f, .4f, .41f), shell);
            bool ant = form == "ant";
            if (ant) Oval(b, new(0, .39f, .558f), V.One * .432f, shell);
            Eyes(new(0, .425f, ant ? .743f : .38f), .092f);
            foreach (int s in new[] { -1, 1 })
            {
                for (int i = 0; i < (ant ? 3 : 4); i++)
                {
                    V joint = new(s * .54f, .57f, .31f - .24f * i);
                    Taper(b, new(0, .36f, 0), joint, .064f, .04f, shell, 6);
                    Taper(b, joint, new(s * .67f, 0, .54f - .37f * i), .055f, .01f, shell, 6);
                }
                if (ant) Curve(b, new(s * .082f, .471f, .59f), new(s * .36f, .86f, .69f), new(s * .43f, .73f, 1), .036f, "522019");
                if (form != "scorpion") continue;
                Taper(b, new(0, .35f, .09f), new(s * .439f, .321f, .55f), .083f, .073f, shell);
                Oval(b, new(s * .439f, .321f, .55f), new(.36f, .312f, .475f), shell);
                for (int j = -1; j <= 1; j += 2)
                    Curve(b, new(s * .439f + .112f * j, .31f, .631f), new(s * .439f + .21f * j, .32f, .841f),
                        new(s * .439f, .372f, .966f), .104f, shell);
            }
            if (form == "scorpion")
            {
                for (int i = 0; i < 8; i++)
                    Oval(b, new(.17f, .6f + .53f * Mathf.Sin(i * .41f), -.276f - .53f * Mathf.Cos(i * .41f)), V.One * .28f, shell);
                Taper(b, new(.17f, .77f, .23f), new(.17f, .498f, .323f), .12f, 0, "391c26");
            }
            return;
        }
        string hide = form switch
        {
            "red" => "ad3320", "green" => "426535", "blue" => "215b89", "frost" => "93b1c1",
            "bat" => "463956", "manticore" => "bc7733", "lizard" => "517f39", "rat" => "68505b",
            "dog" => "a06637", "wolf" => "64707a", "white wolf" => "b9baca", "bear" => "653c2c", "cave bear" => "39282a",
            _ => null
        };
        if (hide == null) { Humanoid(b, form); return; }
        bool dragon = form is "red" or "green" or "frost" or "blue";
        bool wings = dragon || form is "bat" or "manticore";
        bool bear = form is "bear" or "cave bear";
        bool reptile = dragon || form == "lizard";
        float y = form == "bat" ? 1.08f : form is "rat" or "lizard" ? .27f : .49f;
        float girth = bear ? .393f : reptile ? .223f : .244f;
        V rump = new(0, y, -.406f), waist = new(0, y, -.138f), chest = new(0, y + .042f, .196f);
        Taper(b, rump, waist, girth * .93f, girth * .78f, hide);
        Taper(b, waist, chest, girth * .78f, girth, hide);
        Oval(b, rump, V.One * (girth * 1.85f), hide);
        Taper(b, chest, new(0, y + .19f, .476f), girth, girth * .65f, hide);
        if (form == "manticore")
        {
            Oval(b, new(0, y + .272f, .347f), V.One * .837f, "873b20");
            Oval(b, new(0, y + .349f, .614f), new(.516f, .533f, .503f), "ba7654");
            Oval(b, new(0, y + .354f, .847f), new(.102f, .123f, .093f), "91462b");
            Eyes(new(0, y + .462f, .815f), .108f);
        }
        else
        {
            V brow = new(0, y + .23f, .489f), snout = new(0, y + .122f, .888f);
            Oval(b, brow, bear ? new(.57f,.56f,.5f) : new(.435f,.385f,.427f), hide);
            Taper(b, brow, snout, .195f, reptile ? .109f : .077f, hide, 9).Scale = new(1, 1, .71f);
            Taper(b, brow - V.Up * .13f, snout - V.Up * .087f, .139f, .065f, hide, 8).Scale = new(1, 1, .55f);
            if (!reptile) Oval(b, snout, new(.153f,.095f,.097f), form == "rat" ? "bd866d" : "211b24");
            Eyes(new(0, y + .282f, .634f), .142f);
        }
        if (reptile)
            for (int i = 0; i < 6; i++)
                Taper(b, new(0, y + .245f, .196f - i * .135f), new(0, y + .563f - .027f * i, .015f - i * .135f), .102f, 0, "ceb969", 5);
        foreach (int s in new[] { -1, 1 })
        {
            if (bear || form == "rat") Oval(b, new(s * .25f, y + .439f, .38f), V.One * (bear ? .168f : .318f), hide);
            else if (form is not ("lizard" or "manticore"))
                Taper(b, new(s * .166f, y + .38f, .39f), new(s * .27f, y + .7f, .24f), .111f, 0, dragon ? "efdbad" : hide, 7);
            if (form != "bat") foreach (float z in new[] { .16f, -.39f })
            {
                float stride = s * (z < 0 ? -.087f : .087f);
                V hip = new(girth * .71f * s, y, z);
                V knee = new((reptile ? .402f : girth) * s, y * .58f, z + stride + (z < 0 ? .132f : -.107f));
                V paw = new((reptile ? .34f : girth) * s, .049f, z + stride + .062f);
                Taper(b, hip, knee, girth * .6f, girth * .31f, hide);
                Taper(b, knee, paw, girth * .33f, girth * .229f, hide);
                for (int k = -1; k <= 1; k++)
                    Taper(b, paw + V.Right * .044f * k, paw + new V(.081f * k, -.036f, .147f), .044f, .008f, hide, 6);
            }
            if (wings) Wing(b, s, y, hide);
        }
        if (form == "manticore")
        {
            Curve(b, new(0, y, -.35f), new(0, 1.82f, -1.31f), new(0, 1.97f, -.06f), .201f, hide);
            Taper(b, new(0, 1.97f, -.06f), new(0, 1.65f, .32f), .143f, 0, "452430");
        }
        else if (!bear && form != "bat")
            Curve(b, new(0, y, -.4f), new(.43f, y + .22f, -.88f), new(.26f, y, -1.34f), form == "rat" ? .049f : .137f, hide);
    }
}
