using CastleOfTheWinds.Runtime;
using Godot;
using V = Godot.Vector3;

public partial class Main
{
    // The inventory camera sees a full-height figure, unlike the small overhead map pieces.
    static void Portrait(Node3D body, bool female, ItemKind?[] gear)
    {
        const string gold = "ddad61", iron = "657e90", hide = "512e26", cloth = "174f5b", skin = "c98660";
        bool Worn(int slot) => gear[slot] != null;
        string coat = !Worn(0) ? cloth : gear[0]?.Variant == 1 ? "78432a" : iron;
        float chest = female ? .211f : .244f, waist = female ? .146f : .175f;
        V hilt = new(-.362f, 1.008f, .25f);
        void Band(float y, float top, float w, float width, string color, float depth = .74f) =>
            Taper(body, new(0, y, 0), new(0, top, 0), w, width, color).Scale = new(1, 1, depth);

        if (Worn(11))
            for (int i = -3; i <= 3; i++)
                Taper(body, new(i * .112f, .2f + i * i * .018f, -.28f), new(i * .061f, 1.49f, -.09f),
                    .087f, .065f, i % 2 == 0 ? "68304a" : "421d32", 6).Scale = new(1, 1, .48f);
        Band(.755f, .929f, .258f, .219f, "103a47", .83f);
        Band(.929f, 1.024f, .219f, waist, "103a47", .83f);
        Band(.77f, .787f, .258f, .254f, "c19955", .83f);
        Band(.799f, .805f, .251f, .25f, gold, .83f);
        Band(1.04f, 1.38f, waist, chest, coat);
        Band(1.38f, 1.485f, chest, chest * .94f, coat);
        Band(1.485f, 1.537f, chest * .94f, .102f, "253646");
        Band(1.5f, 1.674f, .079f, .061f, skin, .98f);
        Band(1.51f, 1.56f, .13f, .101f, hide, .97f);
        Band(1.553f, 1.565f, .107f, .102f, gold, .97f);
        Timber(body, new(0, .878f, .203f), new(.104f, .337f, .014f), "702a29").RotateX(-.25f);
        Timber(body, new(0, .783f, .242f), new(.05f, .05f, .009f), gold).RotateZ(.785f);
        if (Worn(0))
            for (int i = 0; i < 4; i++)
                Band(1.1f + i * .055f, 1.143f + i * .055f, waist + .029f + i * .012f, waist + .035f + i * .012f, coat);
        Timber(body, new(0, 1.293f, .163f), new(.054f, .486f, .029f), hide).Rotation = new(.117f, 0, -.623f);
        for (int i = -3; i <= 3; i++) Oval(body, new(i * .034f, 1.299f + i * .047f, .183f + i * .006f), V.One * .014f, gold);
        Band(1.002f, 1.096f, waist + .048f, waist + .02f, Worn(4) ? hide : "852f26", .88f);
        if (!Worn(4))
            Timber(body, new(0, 1.052f, .184f), new(.061f, .061f, .032f), gold).RotateZ(.785f);
        if (Worn(4))
        {
            Timber(body, new(0, 1.05f, .20f), new(.098f, .072f, .03f), gold);
            Timber(body, new(0, 1.05f, .218f), new(.069f, .048f, .01f), hide);
            Timber(body, new(-.127f, .99f, .114f), new(.112f, .138f, .092f), "814833").RotateY(-.45f);
        }
        if (Worn(10)) Oval(body, new(0, 1.32f, .208f), new(.064f, .087f, .031f), gold);
        for (int s = -1; s <= 1; s += 2)
        {
            V ankle = new(s * .166f, .075f, .078f * s), knee = new(s * .148f, .508f, .052f + .073f * s);
            string boot = Worn(9) ? "87472e" : "342326";
            Taper(body, knee - V.Up * .017f, new(s * .081f, .91f, 0), .079f, .098f, "283342", 9);
            Taper(body, ankle, knee + V.Up * .019f, .056f, .084f, "222839", 9);
            V toe = ankle + new V(s * .04f, -.019f, .078f);
            Taper(body, toe - V.Up * .056f, toe - V.Up * .036f, .085f, .085f, "191820", 8).Scale = new(1, 1, 1.79f);
            Taper(body, toe - V.Up * .048f, toe + V.Up * .035f, .082f, .065f, boot, 8).Scale = new(1, 1, 1.79f);
            Taper(body, ankle - V.Up * .036f, ankle.Lerp(knee, .8f), .065f, .092f, boot, 8);
            for (int i = 1; i <= 4; i++)
            {
                V point = ankle.Lerp(knee, i * .19f);
                float radius = .072f + .007f * i;
                Taper(body, point, point + new V(.015f * s, .026f, 0), radius, radius, i == 4 && Worn(9) ? gold : "684336", 8);
            }

            V shoulder = new(s * chest, 1.439f, 0), elbow = new(s * .305f, 1.174f, .039f);
            V hand = s < 0 ? hilt : new(.339f, .927f, .164f);
            Taper(body, shoulder - V.Up * .018f, elbow - V.Up * .046f, .085f, .069f, cloth, 9);
            Taper(body, shoulder.Lerp(elbow, .36f), shoulder + V.Up * .058f, .113f, .072f, Worn(0) ? coat : "373540", 8);
            Taper(body, shoulder, shoulder + new V(-s * .055f, .065f, 0), .094f, .059f, Worn(0) ? coat : "373540", 8);
            Taper(body, shoulder.Lerp(elbow, .38f), shoulder.Lerp(elbow, .31f), .116f, .115f, gold, 8);
            Taper(body, elbow + V.Up * .035f, hand, .078f, .046f, Worn(1) ? iron : "233444", 9);
            foreach (float t in new[] { .18f, .72f })
                Taper(body, elbow.Lerp(hand, t), elbow.Lerp(hand, t + .094f), .09f - .032f * t, .086f - .032f * t, Worn(1) ? gold : hide);
            string glove = Worn(6) ? hide : skin;
            Taper(body, hand - V.Up * .056f, hand + V.Up * .06f, .05f, .058f, glove, 7);
            for (int i = 0; i < 4; i++)
                Timber(body, hand + new V(0, .033f - i * .024f, .036f), new(.078f, .021f, .04f), i == 2 && Worn(s < 0 ? 3 : 8) ? gold : glove);
            Taper(body, hand + new V(-s * .047f, .041f, 0), hand + new V(-s * .024f, .019f, .069f), .023f, .016f, glove);
            if (Worn(10)) Taper(body, new(s * .1f, 1.53f, .122f), new(0, 1.33f, .204f), .006f, .006f, gold);
        }
        Oval(body, new(.128f, 1.46f, .186f), new(.091f, .091f, .036f), gold);
        Oval(body, new(.128f, 1.46f, .206f), new(.06f, .06f, .026f), "246777");
        PortraitHead(body, female, Worn(12));
        if (Worn(5)) RoundShield(body, new(.36f, 1.04f, .228f));
        if (gear[2] is { } item) PortraitWeapon(body, hilt, item.Variant);
    }

    static void PortraitHead(Node3D body, bool female, bool helmet)
    {
        const string skin = "dc956c", hair = "52271c", copper = "9c4726", iron = "43576a";
        var head = new Node3D { Position = new(0, 1.73f, .012f), Rotation = new(-.04f, -.105f, 0) };
        body.AddChild(head);
        Taper(head, new(0, -.122f, .041f), new(0, -.009f, 0), .052f, .106f, skin, 8);
        Taper(head, new(0, -.009f, 0), new(0, .104f, 0), .106f, .099f, skin, 8);
        Taper(head, new(0, -.055f, .132f), new(0, .015f, .097f), .019f, .011f, skin, 5);
        Timber(head, new(0, -.081f, .105f), new(.047f, .008f, .009f), "763635");
        Taper(head, new(0, .067f, 0), new(0, .142f, -.02f), .123f, .057f, helmet ? iron : hair, 9);
        if (helmet)
            Taper(head, new(0, .04f, 0), new(0, .075f, 0), .129f, .128f, "cb934a");
        for (int s = -1; s <= 1; s += 2)
        {
            Taper(head, new(s * .013f, .007f, .108f), new(s * .08f, .024f, .072f), .012f, .006f, hair);
            Oval(head, new(s * .043f, -.01f, .091f), new(.047f, .014f, .012f), "321b21").RotateY(.4f * s);
            Oval(head, new(s * .041f, -.01f, .097f), V.One * .009f, "92b3b7");
            Taper(head, new(s * .104f, -.063f, .017f), new(s * .092f, .081f, .012f), .02f, .045f, helmet ? iron : hair, 6);
            if (!helmet)
                Curve(head, new(-.022f, .108f, .052f), new(.109f * s, .088f, .126f), new(.112f * s, -.036f, .03f), .041f, copper);
            if (!female)
            {
                Curve(head, new(.075f * s, -.067f, .063f), new(.061f * s, -.139f, .126f), new(.026f * s, -.194f, .117f), .048f, hair);
                Curve(head, new(0, -.068f, .114f), new(.053f * s, -.071f, .149f), new(.079f * s, -.104f, .113f), .017f, copper);
            }
        }
        if (!female)
            Taper(head, new(0, -.21f, .119f), new(0, -.091f, .095f), .013f, .066f, hair, 7);
        else
        {
            Curve(head, new(.066f, .041f, -.032f), new(.16f, -.135f, -.05f), new(.182f, -.31f, -.145f), .068f, hair);
            for (int i = 0; i < 9; i++)
            {
                V p = new(-.122f, -.023f - .043f * i, Mathf.Min(.19f, .01f + i * .042f));
                Taper(head, p, p + new V(i % 2 == 0 ? -.018f : .018f, -.079f, .036f), .043f - .002f * i, .019f, i % 2 == 0 ? copper : hair, 6);
            }
        }
    }

    static void PortraitWeapon(Node3D body, V hilt, int weapon)
    {
        V dir = new(-.394f, .91f, .119f);
        if (weapon is 1 or 3 or 4 or 5 or 6 or 8 or 9 or 10 or 11 or 13 or 15)
        {
            bool pole = weapon is 5 or 6;
            var head = hilt + dir * (pole ? .73f : .52f);
            Taper(body, hilt - dir * (pole ? .85f : .26f), head, .032f, .027f, "754630");
            var across = new V(.9f, .39f, 0);
            if (weapon == 6) Taper(body, head, head + dir * .21f, .072f, 0, "bcd8e3", 4);
            else if (weapon is 3 or 11)
            {
                Taper(body, head - across * .153f, head + across * .153f, .09f, .09f, "657e90", 8);
                Taper(body, head - dir * .136f, head + dir * .096f, .059f, .055f, "bc8744", 8);
                foreach (int s in new[] { -1, 1 })
                    Taper(body, head + across * (.114f * s), head + across * (.174f * s), .08f, .11f, "abbccc", 8);
            }
            else if (weapon is 4 or 10 or 13)
                Taper(body, head, head - across * .19f, .055f, .18f, "b1c6d7", 6).Scale = new(1, 1, .24f);
            else if (!pole) Oval(body, head, V.One * .21f, weapon == 1 ? "754630" : "899eb2");
            return;
        }
        float length = weapon switch { 2 => .36f, 7 => .65f, _ => .89f };
        V guard = hilt + dir * .092f, tip = hilt + dir * length;
        V cross = new V(dir.Y, -dir.X, 0) * (weapon == 2 ? .083f : .122f);
        Taper(body, hilt - dir * .143f, guard, .022f, .017f, "633729");
        Taper(body, hilt - dir * .155f, hilt - dir * .12f, .029f, .034f, "ce9246", 8);
        Taper(body, guard - cross, guard + cross, .019f, .019f, "edbc70", 8);
        Taper(body, guard, tip - dir * .1f, .043f, .031f, "b6ccdd", 4).Scale = new(1, 1, .35f);
        Taper(body, tip - dir * .1f, tip, .031f, 0, "d8e9ff", 4).Scale = new(1, 1, .35f);
    }
}
