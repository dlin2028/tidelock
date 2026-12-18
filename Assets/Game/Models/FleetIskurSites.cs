using UnityEngine;

namespace Tide
{
    public sealed partial class Fleet
    {
        private static void IskurSite(Forge b, Spec d, int tier, Finish f)
        {
            if (d.Role == Role.Factory)
            {
                IskurHangar(b, d.Factory, tier, d.HQ, f);
                return;
            }

            // Split cooling cages: each tier changes the footprint and the orientation
            // of the baffles. The rotating plant and service hatch stay clear at center.
            void Cage(int count, float radius, float height, float twist, float width, bool rim = false)
            {
                for (int i = 0; i < count; i++)
                {
                    var turn = Quaternion.Euler(0, (i + .5f) * 360 / count, 0);
                    Vector3 tip = turn * V(twist, height, radius);
                    Vector3 root = turn * V(0, .094f, .79f), heel = turn * V(.21f, .193f, .641f);
                    IskurSpar(b, f, root, tip, width * .68f, width * .392f, .057f, turn * Vector3.forward);
                    IskurSpar(b, f, heel, tip, width * .256f, width * .157f, .032f, turn * Vector3.forward);
                    if (height > .78f)
                    {
                        // Thin cross ties make the air gap between the two
                        // tapered members readable on tall cooling cages.
                        for (int n = 0; n < 3; n++)
                            b.Tube(Vector3.Lerp(root, tip, .143f + n * .167f),
                                Vector3.Lerp(heel, tip, .246f + n * .167f), .009f, .009f, f.Edge, 4);
                    }
                    if (rim)
                    {
                        Vector3 next = Quaternion.Euler(0, 360f / count, 0) * tip;
                        IskurSpar(b, f, tip, next, width * .352f, width * .219f, .038f);
                    }
                }
            }
            switch (d.Role)
            {
                case Role.Generator:
                    if (tier == 1) Cage(3, .89f, .957f, -.41f, .178f);
                    else if (tier == 2) Cage(4, .993f, 1.461f, .34f, .238f);
                    else Cage(6, .718f, 1.831f, -.346f, .19f, true);
                    return;
                case Role.Extractor:
                    if (tier == 1) Cage(3, 1.133f, .484f, .281f, .216f);
                    else if (tier == 2) Cage(3, 1.018f, 1.387f, .369f, .263f, true);
                    else
                    {
                        // Two inclined transfer chutes feed a shared unloading head.
                        for (int s = -1; s <= 1; s += 2)
                        {
                            Vector3 head = V(.36f * s, 1.674f, -.727f);
                            IskurFork(b, f, V(.792f * s, .168f, .283f), head,
                                V(.451f * s, .143f, -.662f), .241f, Vector3.right * s);
                            IskurSpar(b, f, head, V(.143f * s, 1.855f, -.178f), .175f, .131f, .126f);
                        }
                        b.Hull(Pierced, 0, -.184f, .351f, .244f, 1.807f, 1.926f, Joint, f.Plate);
                        b.Panel(0, -.153f, .146f, .091f, 1.938f, f);
                    }
                    return;
                case Role.EnergyStorage:
                    if (tier == 2) Cage(4, 1.179f, .656f, .111f, .262f);
                    else Cage(3, .798f, 1.299f, .434f, .215f, true);
                    return;
                case Role.Turret:
                    if (tier == 1) Cage(3, 1.148f, .303f, .163f, .227f);
                    else Cage(4, 1.12f, .571f, -.352f, .233f);
                    return;
                case Role.AA:
                    if (tier == 1) Cage(3, .89f, .533f, .541f, .164f);
                    else if (tier == 2) Cage(5, 1.136f, .627f, -.141f, .161f);
                    else Cage(6, 1.058f, .617f, .463f, .185f);
                    return;
                case Role.Supergun:
                    Cage(6, 1.234f, .589f, -.453f, .247f, true);
                    return;
                case Role.Jammer:
                    Cage(3, .942f, 1.647f, -.543f, .224f);
                    return;
                case Role.Radar when tier == 4:
                    // Triangulated optical baseline supported by the three outer pylons.
                    for (int i = 0; i < 3; i++)
                    {
                        Quaternion turn = Quaternion.Euler(0, 120 * i, 0);
                        Vector3 joint = turn * V(0, 2.042f, 1.018f);
                        IskurFork(b, f, turn * V(0, 1.428f, .792f), joint, turn * V(0, 2.45f, .194f),
                            .178f, turn * Vector3.forward);
                        IskurSpar(b, f, joint, Quaternion.Euler(0, 120, 0) * joint, .118f, .108f, .061f);
                        IskurOptics(b, f, joint, turn * V(0, .292f, .956f), .178f);
                    }
                    return;
                case Role.Omni:
                    Cage(4, .938f, 1.43f, .547f, .197f);
                    return;
                case Role.Shield when tier == 3:
                    Cage(5, .957f, 1.821f, .514f, .186f, true);
                    return;
            }

            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 At(float x, float y, float z) => V(x * s, y, z);
                Vector3 side = Vector3.right * s;
                switch (d.Role)
                {
                    case Role.Hydro:
                        IskurFork(b, f, At(.414f, .214f, -.549f), At(1.153f, .786f, -.033f),
                            At(.44f, .192f, .643f), .199f);
                        IskurSpar(b, f, At(1.141f, .762f, -.027f), At(.796f, 1.112f, -.714f), .131f, .073f, .06f);
                        break;
                    case Role.Fabricator:
                        float height = tier == 2 ? 1.395f : 1.857f;
                        Vector3 press = At(tier == 2 ? .942f : .527f, height, -.105f);
                        IskurFork(b, f, At(.712f, .167f, .442f), press, At(.741f, .199f, -.528f), .208f, side);
                        if (tier == 3) IskurSpar(b, f, press, At(0, height + .121f, -.119f), .117f, .098f, .071f);
                        break;
                    case Role.MassStorage:
                        IskurFork(b, f, At(.5f, .096f, .564f), At(.973f, .784f, .041f),
                            At(.577f, .153f, -.628f), .163f, side);
                        IskurSpar(b, f, At(.928f, .75f, .032f), At(.573f, .763f, .636f), .132f, .088f, .071f);
                        break;
                    case Role.Radar:
                        Vector3 apex = tier == 1 ? At(.648f, .743f, -.749f) : At(.946f, 1.439f, -.37f);
                        IskurFork(b, f, At(.627f, .134f, .297f), apex, At(.337f, .142f, -.677f), .132f, side);
                        IskurSpar(b, f, apex, At(.146f, tier == 1 ? 1.41f : 1.736f, -.105f), .091f, .047f, .043f);
                        break;
                    case Role.Sonar:
                        IskurFork(b, f, At(.776f, .177f, -.476f),
                            tier == 1 ? At(1.227f, .212f, .224f) : At(1.143f, .696f, -.489f),
                            At(.737f, .186f, .511f), .159f);
                        if (tier == 2)
                            IskurSpar(b, f, At(.764f, .241f, -.04f), At(.594f, .116f, 1.177f), .132f, .047f, .101f);
                        break;
                    case Role.Stealth:
                        IskurFork(b, f, At(.633f, .127f, .281f), At(1.039f, 2.127f, -.641f),
                            At(.522f, .178f, -.602f), .191f, side);
                        break;
                    case Role.Shield:
                        IskurFork(b, f, At(.631f, .179f, .568f), At(.923f, 1.29f, .048f),
                            At(.608f, .174f, -.647f), .173f, side);
                        break;
                    case Role.Station:
                        IskurFork(b, f, At(.675f, .139f, -.257f),
                            tier == 2 ? At(.986f, .969f, -.601f) : At(.76f, 1.649f, -.722f),
                            At(.306f, .113f, -.751f), .176f);
                        if (tier == 3)
                            IskurSpar(b, f, At(.76f, 1.634f, -.722f), At(0, 1.433f, -.889f), .159f, .091f, .067f);
                        break;
                    case Role.Staging:
                        if (tier == 1)
                            IskurSpar(b, f, At(.719f, .17f, -.191f), At(.97f, .659f, -.792f), .211f, .1f, .096f);
                        else
                            IskurFork(b, f, At(.735f, .211f, -.643f), At(1.33f, .589f, .183f),
                                At(.79f, .181f, .779f), .18f);
                        break;
                    case Role.Wall:
                        IskurSpar(b, f, At(.836f, .214f, .283f), At(.193f, 1.187f, .21f), .203f, .101f, .129f, Vector3.forward);
                        IskurFork(b, f, At(.819f, .173f, -.265f), At(.809f, 1.068f, .027f),
                            At(.138f, .851f, -.05f), .18f, Vector3.forward);
                        break;
                    case Role.Torpedo:
                        IskurFork(b, f, At(.743f, .142f, .462f),
                            tier == 1 ? At(1.086f, .306f, -.902f) : At(1.226f, .314f, .66f),
                            At(.732f, .09f, -.544f), .199f);
                        break;
                    case Role.Artillery:
                        IskurFork(b, f, At(.667f, .213f, .401f), At(1.263f, .377f, -.691f),
                            At(.56f, .142f, -.584f), .198f);
                        IskurSpar(b, f, At(.703f, .227f, -.13f), At(.987f, .191f, .918f), .198f, .114f, .091f);
                        break;
                    case Role.Interceptor:
                        // Route both braces below the turning table, then rise
                        // alongside the fixed scanner mast behind its sweep.
                        Vector3 brace = At(.513f, .393f, -1.045f);
                        IskurSpar(b, f, At(.575f, .167f, .377f), brace, .176f, .116f, .072f);
                        IskurSpar(b, f, brace, At(.102f, 1.11f, -1.1f), .116f, .066f, .052f, Vector3.forward);
                        break;
                    case Role.Missile:
                        IskurFork(b, f, At(.589f, .346f, -.53f), At(1.127f, .492f, .226f),
                            At(.633f, .199f, .617f), .162f);
                        break;
                    case Role.AntiNuke:
                        IskurFork(b, f, At(.604f, .454f, -.477f), At(1.026f, 1.166f, .308f),
                            At(.701f, .231f, .553f), .188f, side);
                        break;
                    case Role.Silo:
                        if (tier == 3)
                            IskurSpar(b, f, At(.657f, .591f, -.339f), At(.461f, 1.361f, -.843f), .193f, .089f, .098f);
                        else
                            IskurFork(b, f, At(.729f, .474f, .333f), At(1.055f, 1.777f, -.056f),
                                At(.708f, .412f, -.566f), .211f, side);
                        break;
                }
            }
        }

        private static void IskurHangar(Forge b, Branch branch, int tier, bool hq, Finish f)
        {
            // Leave the central lane and the deck equipment clear all the way out.
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 At(float x, float y, float z) => V(x * s, y, z);
                Vector3 side = Vector3.right * s;
                switch (branch)
                {
                    case Branch.Land:
                        Vector3 shoulder = At(.877f, .593f + tier * .185f, .158f);
                        IskurFork(b, f, At(.72f, .193f, .864f), shoulder, At(.849f, .262f, -.405f), .124f, side);
                        IskurSpar(b, f, shoulder, At(0, shoulder.y + .18f, .108f), .101f, .062f, .042f);
                        if (tier == 3)
                            IskurSpar(b, f, At(.73f, .237f, .678f), At(1.112f, .98f, .811f), .155f, .083f, .107f, side);
                        break;
                    case Branch.Air:
                        Vector3 wing = tier == 1 ? At(1.32f, .466f, -.224f) :
                            tier == 2 ? At(1.316f, .623f, .613f) : At(1.347f, .923f, -.746f);
                        IskurFork(b, f, At(.796f, .34f, -.495f), wing, At(.757f, .185f, .749f), .139f);
                        if (tier == 3)
                            IskurSpar(b, f, At(.927f, .25f, .211f), At(1.191f, .418f, .932f), .201f, .084f, .08f);
                        // Opposite the main control room on the runway side.
                        if (s < 0)
                        {
                            float h = .679f + tier * .31f;
                            IskurSpar(b, f, At(.669f, .39f, -.511f), At(.811f, h, -.421f), .098f, .054f, .068f, side);
                            b.Hull(Pierced, -.811f, -.421f, .151f, .214f, h - .067f, h, Joint, f.Plate, .122f);
                            b.Hull(Pierced, -.811f, -.421f, .139f, .195f, h - .006f, h + .024f, Glass, f.Edge, .035f);
                            b.Hull(Pierced, -.811f, -.421f, .162f, .224f, h + .023f, h + .042f, f.Edge, f.Plate, .073f);
                            b.Post(-.847f, -.529f, h + .031f, h + .29f, .008f, Steel);
                            b.Post(-.847f, -.529f, h + .283f, h + .302f, .012f, Lamp);
                        }
                        break;
                    case Branch.Naval:
                        Vector3 davit = tier == 1 ? At(1.08f, .78f, -.194f) :
                            tier == 2 ? At(1.132f, 1.123f, .458f) : At(1.086f, 1.446f, .338f);
                        IskurFork(b, f, At(.912f, .136f, .794f), davit, At(.875f, .193f, -.487f), .11f, side);
                        IskurSpar(b, f, davit, At(.883f, davit.y + .154f, .832f), .091f, .037f, .052f);
                        if (tier == 3)
                            IskurSpar(b, f, At(.871f, .402f, -.66f), davit, .195f, .059f, .093f);
                        break;
                }
                if (hq)
                {
                    // Command buildings have outboard, elevated optical baselines.
                    Vector3 tip = tier == 3 ? At(.785f, 1.867f, -1.124f) : At(1.193f, 1.325f, -.953f);
                    IskurSpar(b, f, At(.809f, .611f, -.792f), tip, .164f, .076f, .081f, side);
                    IskurSpar(b, f, At(.402f, .431f, -.897f), tip, .122f, .061f, .067f, Vector3.back);
                    if (tier == 3)
                        IskurSpar(b, f, tip, At(.441f, 1.486f, -.243f), .098f, .046f, .057f);
                }
                else if (tier >= 2)
                    for (int i = 0; i < tier - 1; i++)
                    {
                        float z = -.191f - i * .281f;
                        IskurSpar(b, f, At(.795f, .211f, z), At(1.162f, .85f + i * .223f, z - .21f),
                            .158f, .104f, .109f, side);
                    }
            }
        }
    }
}
