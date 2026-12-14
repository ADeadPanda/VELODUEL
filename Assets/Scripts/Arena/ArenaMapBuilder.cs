using UnityEngine;

namespace LowFiArena
{
    public enum ArenaMapId
    {
        CyberArena = 0,
        SkyTowers = 1,
        SurfCanyon = 2,
        IceGlacier = 3,
        MovingRig = 4,
        NeonPyramid = 5,
        LavaFoundry = 6,
        ZeroGOrbital = 7,
        HyperSpeedway = 8,
        TwinFortress = 9,
        LaserGrid = 10,
        VoidRings = 11,
        Clockwork = 12,
        IceChasm = 13,
        Colosseum = 14,
        BunkerPit = 15,
        BounceHouse = 16,
        RailCorridor = 17,
        PendulumBay = 18,
        ShatteredDeck = 19,
        SkyRailStation = 20,
        AcidVat = 21,
        GlassHouse = 22,
        WindTunnel = 23,
        BambooDojo = 24,
        LaserVault = 25,
        OrbitalRings = 26,
        FrostFort = 27,
        MagmaCore = 28,
        SynthPlaza = 29,
        QuakeCrypt = 30,
        PortalMaze = 31,
        TurbineShaft = 32,
        SkateBowl = 33,
        NeonBridge = 34,
        MirrorHall = 35,
        SubZeroDam = 36,
        CargoYard = 37,
        RooftopRun = 38,
        GravWell = 39,
        TrainTrack = 40,
        TrenchWar = 41,
        HexArena = 42,
        ObsidianSpire = 43,
        ArcadeGrid = 44,
        VerticalSilo = 45,
        BridgeTooFar = 46,
        FactoryFloor = 47,
        SolarTower = 48,
        FinalDestination = 49
    }

    public struct ArenaMapInfo
    {
        public ArenaMapId id;
        public string name;
        public string subtitle;
    }

    /// <summary>
    /// Procedurally constructs 20 symmetrical 1v1 movement arenas with map-specific environment physics.
    /// </summary>
    public class ArenaMapBuilder : MonoBehaviour
    {
        public static readonly ArenaMapInfo[] AllMaps = new ArenaMapInfo[]
        {
            new ArenaMapInfo { id = ArenaMapId.CyberArena, name = "CYBER DUEL", subtitle = "Classic Bridge, Surf Lanes & 4 Jump Pads" },
            new ArenaMapInfo { id = ArenaMapId.SkyTowers, name = "SKY TOWERS", subtitle = "Low-Grav Floating Islands & Lethal Void" },
            new ArenaMapInfo { id = ArenaMapId.SurfCanyon, name = "SURF CANYON", subtitle = "54m Dual Mega-Surf Ramps & High Catwalk" },
            new ArenaMapInfo { id = ArenaMapId.IceGlacier, name = "FROST GLACIER", subtitle = "Slick Low-Friction Ice Rink & Crystal Ramps" },
            new ArenaMapInfo { id = ArenaMapId.MovingRig, name = "KINETIC RIG", subtitle = "Moving Shuttle Decks, Ferries & Rotating Cover" },
            new ArenaMapInfo { id = ArenaMapId.NeonPyramid, name = "NEON PYRAMID", subtitle = "Stepped Central Ziggurat & Corner Launchers" },
            new ArenaMapInfo { id = ArenaMapId.LavaFoundry, name = "MAGMA FOUNDRY", subtitle = "Molten Lava Pit & Elevated Steel Catwalks" },
            new ArenaMapInfo { id = ArenaMapId.ZeroGOrbital, name = "ORBITAL LAB", subtitle = "Extra-Low Gravity (0.58x) & Multi-Tier Pods" },
            new ArenaMapInfo { id = ArenaMapId.HyperSpeedway, name = "HYPER TRACK", subtitle = "High-Accel (1.35x) Oval Surf & Boost Pads" },
            new ArenaMapInfo { id = ArenaMapId.TwinFortress, name = "TWIN CITADELS", subtitle = "Two 2-Story Castles & Sniper Bridge" },
            new ArenaMapInfo { id = ArenaMapId.LaserGrid, name = "MATRIX MAZE", subtitle = "Dense CQC Cover Pillars & Rooftop Jumps" },
            new ArenaMapInfo { id = ArenaMapId.VoidRings, name = "VOID RINGS", subtitle = "Floating Concentric Islands Over Abyss" },
            new ArenaMapInfo { id = ArenaMapId.Clockwork, name = "CLOCKWORK", subtitle = "3 Synchronized Rotating Turntable Decks" },
            new ArenaMapInfo { id = ArenaMapId.IceChasm, name = "ICE CHASM", subtitle = "Slick Ice (0.16x) Bridges Over Lethal Void" },
            new ArenaMapInfo { id = ArenaMapId.Colosseum, name = "COLOSSEUM", subtitle = "Tiered Bowl Arena with Banked Surf Walls" },
            new ArenaMapInfo { id = ArenaMapId.BunkerPit, name = "BUNKER PIT", subtitle = "Deep Center Combat Pit & Firing Decks" },
            new ArenaMapInfo { id = ArenaMapId.BounceHouse, name = "BOUNCE ARENA", subtitle = "10 High-Launch Pads for Aerial Duels" },
            new ArenaMapInfo { id = ArenaMapId.RailCorridor, name = "LONG CORRIDOR", subtitle = "96m Sniper Trench & Flank Tunnels" },
            new ArenaMapInfo { id = ArenaMapId.PendulumBay, name = "PENDULUM BAY", subtitle = "Gliding Elevators, Low-Grav & Hammer Pit" },
            new ArenaMapInfo { id = ArenaMapId.ShatteredDeck, name = "SHATTERED DECK", subtitle = "Scattered Void Islands & Surf Wedges" },
            new ArenaMapInfo { id = ArenaMapId.SkyRailStation, name = "SKY STATION", subtitle = "Cloud Monorail, Low-Grav (0.86x) & Express Shuttle" },
            new ArenaMapInfo { id = ArenaMapId.AcidVat, name = "ACID REACTOR", subtitle = "Toxic Vat Catwalks, Glass Crossings & Steam Vents" },
            new ArenaMapInfo { id = ArenaMapId.GlassHouse, name = "SHATTER PALACE", subtitle = "Multi-Tier Destructible Glass Cathedral" },
            new ArenaMapInfo { id = ArenaMapId.WindTunnel, name = "AERO TURBINE", subtitle = "Central Updraft Chimney & Twin Surf Ducts" },
            new ArenaMapInfo { id = ArenaMapId.BambooDojo, name = "BAMBOO DOJO", subtitle = "Emerald Pagoda Courtyard, Wall-Kick & Katana" },
            new ArenaMapInfo { id = ArenaMapId.LaserVault, name = "LASER VAULT", subtitle = "Switch-Gated Treasury & Flanking Stealth Lanes" },
            new ArenaMapInfo { id = ArenaMapId.OrbitalRings, name = "HALO ORBIT", subtitle = "Low-Grav (0.68x) Tilted Ramps & Portal Loop" },
            new ArenaMapInfo { id = ArenaMapId.FrostFort, name = "FROST CITADEL", subtitle = "Slick Ice (0.18x) Twin Keep & Frozen Drawbridge" },
            new ArenaMapInfo { id = ArenaMapId.MagmaCore, name = "MAGMA CORE", subtitle = "Volcano Caldera Rim & Rising Lava Elevator" },
            new ArenaMapInfo { id = ArenaMapId.SynthPlaza, name = "SYNTH PLAZA", subtitle = "Vaporwave Atrium, Escalators & Wide Surf Walls" },
            new ArenaMapInfo { id = ArenaMapId.QuakeCrypt, name = "GOTHIC CRYPT", subtitle = "Tight Stone Vaults, Acid Pit & Rail Catwalk" },
            new ArenaMapInfo { id = ArenaMapId.PortalMaze, name = "PORTAL NEXUS", subtitle = "3 Linked Teleporter Loops & CQC Chambers" },
            new ArenaMapInfo { id = ArenaMapId.TurbineShaft, name = "REACTOR SHAFT", subtitle = "4-Tier Vertical Chimney & Updraft Elevators" },
            new ArenaMapInfo { id = ArenaMapId.SkateBowl, name = "CYBER BOWL", subtitle = "4-Sided Surf Skatepark & Hyper Accel (1.22x)" },
            new ArenaMapInfo { id = ArenaMapId.NeonBridge, name = "GOLDEN SPAN", subtitle = "84m High-Altitude Suspension Bridge Over Void" },
            new ArenaMapInfo { id = ArenaMapId.MirrorHall, name = "PRISM HALL", subtitle = "Crystal Pillars, Sniper Slits & Glass Overpass" },
            new ArenaMapInfo { id = ArenaMapId.SubZeroDam, name = "SUBZERO DAM", subtitle = "Slick Ice (0.18x) Spillway & Powerhouse Tiers" },
            new ArenaMapInfo { id = ArenaMapId.CargoYard, name = "CARGO DOCKS", subtitle = "Container Stacks, Moving Overhead Crane & Alleys" },
            new ArenaMapInfo { id = ArenaMapId.RooftopRun, name = "NIGHT ROOFS", subtitle = "Twin Skyscraper Roofs & Glass Abyss Crossings" },
            new ArenaMapInfo { id = ArenaMapId.GravWell, name = "SINGULARITY", subtitle = "Ultra Low-Grav (0.52x) Moon Rings & Launchers" },
            new ArenaMapInfo { id = ArenaMapId.TrainTrack, name = "MAGLEV EXPRESS", subtitle = "Twin High-Speed Moving Shuttles & Portal Bypass" },
            new ArenaMapInfo { id = ArenaMapId.TrenchWar, name = "CYBER TRENCH", subtitle = "Zigzag Trenches, Bunkers & No-Man's-Land Ridge" },
            new ArenaMapInfo { id = ArenaMapId.HexArena, name = "HEX DOME", subtitle = "Six-Pillar Honeycomb Pit & Perimeter Surf Balconies" },
            new ArenaMapInfo { id = ArenaMapId.ObsidianSpire, name = "OBSIDIAN SPIRE", subtitle = "Stepped Volcanic Monolith & Abyss Launchers" },
            new ArenaMapInfo { id = ArenaMapId.ArcadeGrid, name = "TRON GRID", subtitle = "Neon Speedway (1.30x Accel) & Laser L-Covers" },
            new ArenaMapInfo { id = ArenaMapId.VerticalSilo, name = "MISSILE SILO", subtitle = "Helical Climbing Platforms & Quad Crown Peak" },
            new ArenaMapInfo { id = ArenaMapId.BridgeTooFar, name = "TWIN BRIDGES", subtitle = "Dual Viaducts Flanking Destructible Skybridge" },
            new ArenaMapInfo { id = ArenaMapId.FactoryFloor, name = "MECH FOUNDRY", subtitle = "Moving Shuttle Presses, Gantries & Wall-Kick" },
            new ArenaMapInfo { id = ArenaMapId.SolarTower, name = "SOLAR ARRAY", subtitle = "Tilted Solar Surf Mirrors & Low-Grav (0.80x)" },
            new ArenaMapInfo { id = ArenaMapId.FinalDestination, name = "FINAL STAGE", subtitle = "Competitive Open Space Platform & Pure Aim Duel" }
        };

        public ArenaMapId currentMap = ArenaMapId.CyberArena;
        public float groundFrictionScale = 1f;
        public float groundAccelScale = 1f;
        public float gravityScale = 1f;
        public string environmentTag = "";

        public Transform spawnA;
        public Transform spawnB;

        internal Material _floorMat;
        internal Material _wallMat;
        internal Material _accentMat;
        internal Material _rampMat;
        internal Material _padMat;

        public void BuildArena()
        {
            BuildArena(currentMap);
        }

        public void BuildArena(ArenaMapId mapId)
        {
            currentMap = mapId;
            groundFrictionScale = 1f;
            groundAccelScale = 1f;
            gravityScale = 1f;
            environmentTag = "";
            ClearChildren();

            switch (mapId)
            {
                case ArenaMapId.CyberArena:
                    BuildCyberArena();
                    break;
                case ArenaMapId.SkyTowers:
                    BuildSkyTowers();
                    break;
                case ArenaMapId.SurfCanyon:
                    BuildSurfCanyon();
                    break;
                case ArenaMapId.IceGlacier:
                    BuildIceGlacier();
                    break;
                case ArenaMapId.MovingRig:
                    BuildMovingRig();
                    break;
                default:
                    if ((int)mapId < 20)
                        ArenaExtraMaps.BuildExtraMap(this, mapId);
                    else
                        ArenaMoreMaps.BuildMoreMap(this, mapId);
                    break;
            }
        }

        private void BuildCyberArena()
        {
            ConfigureAtmosphere(new Color(0.06f, 0.08f, 0.12f), 34f, 115f);
            CreateMaterials(new Color(0.88f, 0.92f, 1f), new Color(0.32f, 0.40f, 0.56f), new Color(0.04f, 0.14f, 0.18f));

            // Arena dimensions: 64m wide (X: -32..32), 52m long (Z: -26..26)
            CreateBox("Floor", new Vector3(0f, -0.5f, 0f), new Vector3(64f, 1f, 52f), _floorMat, new Vector2(16f, 13f));

            // Outer boundary walls (height 16m)
            CreateBox("Wall_North", new Vector3(0f, 8f, 26.5f), new Vector3(66f, 16f, 1f), _wallMat, new Vector2(16f, 4f));
            CreateBox("Wall_South", new Vector3(0f, 8f, -26.5f), new Vector3(66f, 16f, 1f), _wallMat, new Vector2(16f, 4f));
            CreateBox("Wall_East", new Vector3(32.5f, 8f, 0f), new Vector3(1f, 16f, 54f), _wallMat, new Vector2(13f, 4f));
            CreateBox("Wall_West", new Vector3(-32.5f, 8f, 0f), new Vector3(1f, 16f, 54f), _wallMat, new Vector2(13f, 4f));

            // Center High Bridge (great for Railgun control)
            CreateBox("CenterBridge", new Vector3(0f, 3.6f, 0f), new Vector3(14f, 0.8f, 10f), _accentMat, new Vector2(3f, 2f));
            Material trimMat = ProceduralTextures.CreateRetroMaterial(
                new Color(0.15f, 0.85f, 1f), ProceduralTextures.SolidWhite, Vector2.one, new Color(0.08f, 0.55f, 0.7f), 0f);
            CreateBox("BridgeTrim_E", new Vector3(7.05f, 3.6f, 0f), new Vector3(0.12f, 0.18f, 10.1f), trimMat, Vector2.one);
            CreateBox("BridgeTrim_W", new Vector3(-7.05f, 3.6f, 0f), new Vector3(0.12f, 0.18f, 10.1f), trimMat, Vector2.one);
            CreateBox("BridgePillar_E", new Vector3(5.5f, 1.6f, 0f), new Vector3(1.8f, 3.2f, 2.2f), _wallMat, Vector2.one);
            CreateBox("BridgePillar_W", new Vector3(-5.5f, 1.6f, 0f), new Vector3(1.8f, 3.2f, 2.2f), _wallMat, Vector2.one);

            // Walkable ramps up to the Center Bridge from North & South
            CreateWedge("BridgeRamp_S", new Vector3(0f, 0f, -8.5f), new Vector3(5.5f, 3.6f, 7f), 0f, _wallMat);
            CreateWedge("BridgeRamp_N", new Vector3(0f, 0f, 8.5f), new Vector3(5.5f, 3.6f, 7f), 180f, _wallMat);

            // Two long 42-degree Surf / Speed Ramps on the East & West lanes
            CreateSurfRamp("SurfRamp_West", new Vector3(-23f, 0f, 0f), 6.2f, 5.4f, 30f, true);
            CreateSurfRamp("SurfRamp_East", new Vector3(23f, 0f, 0f), 6.2f, 5.4f, 30f, false);

            // Elevated flank platforms at corners
            CreateBox("HighPlat_NW", new Vector3(-22f, 4.5f, 19f), new Vector3(10f, 0.8f, 8f), _accentMat, new Vector2(2f, 2f));
            CreateBox("HighPlat_SE", new Vector3(22f, 4.5f, -19f), new Vector3(10f, 0.8f, 8f), _accentMat, new Vector2(2f, 2f));
            CreateBox("HighPlat_NE", new Vector3(22f, 4.5f, 19f), new Vector3(10f, 0.8f, 8f), _accentMat, new Vector2(2f, 2f));
            CreateBox("HighPlat_SW", new Vector3(-22f, 4.5f, -19f), new Vector3(10f, 0.8f, 8f), _accentMat, new Vector2(2f, 2f));

            // Spawn cover blocks & rocket-jump pillars
            CreateBox("Cover_S1", new Vector3(-7f, 1.5f, -16f), new Vector3(3.2f, 3f, 1.6f), _wallMat, Vector2.one);
            CreateBox("Cover_S2", new Vector3(7f, 1.5f, -16f), new Vector3(3.2f, 3f, 1.6f), _wallMat, Vector2.one);
            CreateBox("Cover_N1", new Vector3(-7f, 1.5f, 16f), new Vector3(3.2f, 3f, 1.6f), _wallMat, Vector2.one);
            CreateBox("Cover_N2", new Vector3(7f, 1.5f, 16f), new Vector3(3.2f, 3f, 1.6f), _wallMat, Vector2.one);

            CreateBox("MidPillar_W", new Vector3(-13f, 2.5f, 0f), new Vector3(2.2f, 5f, 2.2f), _wallMat, Vector2.one);
            CreateBox("MidPillar_E", new Vector3(13f, 2.5f, 0f), new Vector3(2.2f, 5f, 2.2f), _wallMat, Vector2.one);

            // 4 Jump Pads
            CreateJumpPad("JumpPad_SW", new Vector3(-14f, 0.1f, -18f), new Vector3(-3f, 18.5f, 2f));
            CreateJumpPad("JumpPad_NE", new Vector3(14f, 0.1f, 18f), new Vector3(3f, 18.5f, -2f));
            CreateJumpPad("JumpPad_NW", new Vector3(-14f, 0.1f, 18f), new Vector3(-3f, 18.5f, -2f));
            CreateJumpPad("JumpPad_SE", new Vector3(14f, 0.1f, -18f), new Vector3(3f, 18.5f, 2f));

            // Pickups
            CreatePickup("Pickup_Railgun_Center", new Vector3(0f, 4.85f, 0f), PickupType.Weapon, WeaponSlot.Railgun);
            CreatePickup("Pickup_Rocket_W", new Vector3(-18.5f, 1.1f, 0f), PickupType.Weapon, WeaponSlot.RocketLauncher);
            CreatePickup("Pickup_Rocket_E", new Vector3(18.5f, 1.1f, 0f), PickupType.Weapon, WeaponSlot.RocketLauncher);
            CreatePickup("Pickup_Shotgun_SW", new Vector3(-10.5f, 1.0f, -9.5f), PickupType.Weapon, WeaponSlot.Shotgun);
            CreatePickup("Pickup_Shotgun_NE", new Vector3(10.5f, 1.0f, 9.5f), PickupType.Weapon, WeaponSlot.Shotgun);
            CreatePickup("Pickup_SMG_NW", new Vector3(-22f, 5.7f, 19f), PickupType.Weapon, WeaponSlot.SMG);
            CreatePickup("Pickup_SMG_SE", new Vector3(22f, 5.7f, -19f), PickupType.Weapon, WeaponSlot.SMG);
            CreatePickup("Pickup_Grenade_NE", new Vector3(22f, 5.7f, 19f), PickupType.Grenade, WeaponSlot.Pistol, 2);
            CreatePickup("Pickup_Grenade_SW", new Vector3(-22f, 5.7f, -19f), PickupType.Grenade, WeaponSlot.Pistol, 2);
            CreatePickup("Pickup_Health_S", new Vector3(0f, 1.0f, -13.5f), PickupType.Health, WeaponSlot.Pistol, 25);
            CreatePickup("Pickup_Health_N", new Vector3(0f, 1.0f, 13.5f), PickupType.Health, WeaponSlot.Pistol, 25);
            CreatePickup("Pickup_Armor_W", new Vector3(-13.5f, 1.0f, 4.5f), PickupType.Armor, WeaponSlot.Pistol, 25);
            CreatePickup("Pickup_Armor_E", new Vector3(13.5f, 1.0f, -4.5f), PickupType.Armor, WeaponSlot.Pistol, 25);
            CreatePickup("Pickup_Ammo_W", new Vector3(-13.5f, 1.0f, -4.5f), PickupType.Ammo, WeaponSlot.Pistol, 1);
            CreatePickup("Pickup_Ammo_E", new Vector3(13.5f, 1.0f, 4.5f), PickupType.Ammo, WeaponSlot.Pistol, 1);
            CreatePickup("Pickup_Impulse_S", new Vector3(-20f, 1.0f, -11f), PickupType.ConcussionGrenade, WeaponSlot.Pistol, 1);
            CreatePickup("Pickup_Tripmine_N", new Vector3(20f, 1.0f, 11f), PickupType.Tripmine, WeaponSlot.Pistol, 1);
            CreatePickup("Pickup_Lightning_N", new Vector3(0f, 1.0f, 9f), PickupType.Weapon, WeaponSlot.LightningGun);
            CreatePickup("Pickup_Disc_S", new Vector3(0f, 1.0f, -5.5f), PickupType.Weapon, WeaponSlot.DiscLauncher);
            CreatePickup("Pickup_Quad_N", new Vector3(0f, 1.1f, 4.5f), PickupType.QuadDamage, WeaponSlot.Pistol, 1);
            CreatePickup("Pickup_Mega_SW", new Vector3(-9.5f, 1.1f, 9.5f), PickupType.MegaArmor, WeaponSlot.Pistol, 100);
            CreatePickup("Pickup_Vortex_SE", new Vector3(20f, 1.0f, -11f), PickupType.VortexGrenade, WeaponSlot.Pistol, 1);
            CreateMeleePickup("Pickup_Katana_UnderBridge", new Vector3(0f, 1.0f, 0f), MeleeType.Katana);

            // Paired corner Teleporters & flanking Wall-Kick Strips
            CreateTeleporterPair("CyberPortal", new Vector3(-28f, 0f, -20f), 45f, new Vector3(28f, 0f, 20f), -135f, new Color(0.2f, 0.92f, 1f));
            CreateWallKickStrip("WallKick_W", new Vector3(-31.8f, 4.2f, 0f), new Vector3(0.4f, 6.5f, 18f));
            CreateWallKickStrip("WallKick_E", new Vector3(31.8f, 4.2f, 0f), new Vector3(0.4f, 6.5f, 18f));

            spawnA = CreateSpawnPoint("Spawn_A", new Vector3(0f, 0.1f, -22.5f), 0f);
            spawnB = CreateSpawnPoint("Spawn_B", new Vector3(0f, 0.1f, 22.5f), 180f);
        }

        private void BuildSkyTowers()
        {
            gravityScale = 0.84f;
            environmentTag = "LOW GRAVITY (0.84x)";
            ConfigureAtmosphere(new Color(0.08f, 0.05f, 0.14f), 36f, 125f);
            CreateMaterials(new Color(0.84f, 0.86f, 1f), new Color(0.38f, 0.28f, 0.58f), new Color(0.14f, 0.04f, 0.20f));

            Material neonTrim = ProceduralTextures.CreateRetroMaterial(
                new Color(1f, 0.30f, 0.85f), ProceduralTextures.SolidWhite, Vector2.one, new Color(0.75f, 0.15f, 0.55f), 0f);

            // Spawn Islands (South & North)
            CreateBox("Island_South", new Vector3(0f, -0.5f, -24f), new Vector3(18f, 1f, 14f), _floorMat, new Vector2(5f, 4f));
            CreateBox("Island_North", new Vector3(0f, -0.5f, 24f), new Vector3(18f, 1f, 14f), _floorMat, new Vector2(5f, 4f));
            CreateBox("Cover_S", new Vector3(0f, 1.4f, -19.5f), new Vector3(4.2f, 2.8f, 1.4f), _wallMat, Vector2.one);
            CreateBox("Cover_N", new Vector3(0f, 1.4f, 19.5f), new Vector3(4.2f, 2.8f, 1.4f), _wallMat, Vector2.one);

            // Central Multi-Tier Spire + Connecting Skywalk
            CreateBox("CenterDeck_Low", new Vector3(0f, 0f, 0f), new Vector3(16f, 1f, 16f), _floorMat, new Vector2(4f, 4f));
            CreateBox("CenterDeck_TrimS", new Vector3(0f, 0.5f, -8.05f), new Vector3(16.1f, 0.2f, 0.15f), neonTrim, Vector2.one);
            CreateBox("CenterDeck_TrimN", new Vector3(0f, 0.5f, 8.05f), new Vector3(16.1f, 0.2f, 0.15f), neonTrim, Vector2.one);
            CreateBox("CenterSpire_Top", new Vector3(0f, 5.2f, 0f), new Vector3(8.5f, 0.8f, 8.5f), _accentMat, new Vector2(2f, 2f));
            CreateBox("CenterSpire_Core", new Vector3(0f, 2.6f, 0f), new Vector3(2.4f, 4.4f, 2.4f), _wallMat, Vector2.one);

            // Narrow High-Speed Skybridges connecting Spawn Islands to Center Deck
            CreateBox("SkyBridge_S", new Vector3(0f, -0.35f, -12.5f), new Vector3(4.4f, 0.7f, 9.5f), _accentMat, new Vector2(1f, 3f));
            CreateBox("SkyBridge_N", new Vector3(0f, -0.35f, 12.5f), new Vector3(4.4f, 0.7f, 9.5f), _accentMat, new Vector2(1f, 3f));

            // Flanking Floating Towers (East & West)
            CreateBox("Tower_West", new Vector3(-20f, 2.8f, 0f), new Vector3(11f, 1f, 16f), _accentMat, new Vector2(3f, 4f));
            CreateBox("Tower_East", new Vector3(20f, 2.8f, 0f), new Vector3(11f, 1f, 16f), _accentMat, new Vector2(3f, 4f));
            CreateBox("TowerPillar_W", new Vector3(-20f, 5.0f, 0f), new Vector3(2.2f, 3.4f, 2.2f), _wallMat, Vector2.one);
            CreateBox("TowerPillar_E", new Vector3(20f, 5.0f, 0f), new Vector3(2.2f, 3.4f, 2.2f), _wallMat, Vector2.one);

            // Two Angled Surf Ramps on the Outer Flanks of the Towers
            CreateSurfRamp("SkySurf_W", new Vector3(-26.5f, 2.8f, 0f), 5.5f, 4.2f, 18f, true);
            CreateSurfRamp("SkySurf_E", new Vector3(26.5f, 2.8f, 0f), 5.5f, 4.2f, 18f, false);

            // Cross-Gap Jump Pads (Spawn -> Towers, Towers -> Center Spire)
            CreateJumpPad("Pad_S_To_W", new Vector3(-6.5f, 0.1f, -20.5f), new Vector3(-9.5f, 16.5f, 12.5f));
            CreateJumpPad("Pad_S_To_E", new Vector3(6.5f, 0.1f, -20.5f), new Vector3(9.5f, 16.5f, 12.5f));
            CreateJumpPad("Pad_N_To_W", new Vector3(-6.5f, 0.1f, 20.5f), new Vector3(-9.5f, 16.5f, -12.5f));
            CreateJumpPad("Pad_N_To_E", new Vector3(6.5f, 0.1f, 20.5f), new Vector3(9.5f, 16.5f, -12.5f));

            CreateJumpPad("Pad_Center_To_Top_S", new Vector3(0f, 0.6f, -5.8f), new Vector3(0f, 16.5f, 4.5f));
            CreateJumpPad("Pad_Center_To_Top_N", new Vector3(0f, 0.6f, 5.8f), new Vector3(0f, 16.5f, -4.5f));

            // Pickups
            CreatePickup("Sky_Railgun_Top", new Vector3(0f, 6.45f, 0f), PickupType.Weapon, WeaponSlot.Railgun);
            CreatePickup("Sky_Rocket_W", new Vector3(-16.5f, 4.1f, 0f), PickupType.Weapon, WeaponSlot.RocketLauncher);
            CreatePickup("Sky_Rocket_E", new Vector3(16.5f, 4.1f, 0f), PickupType.Weapon, WeaponSlot.RocketLauncher);
            CreatePickup("Sky_Shotgun_S", new Vector3(-4.5f, 1.2f, -4.5f), PickupType.Weapon, WeaponSlot.Shotgun);
            CreatePickup("Sky_Shotgun_N", new Vector3(4.5f, 1.2f, 4.5f), PickupType.Weapon, WeaponSlot.Shotgun);
            CreatePickup("Sky_SMG_W", new Vector3(-20f, 4.1f, 5.5f), PickupType.Weapon, WeaponSlot.SMG);
            CreatePickup("Sky_SMG_E", new Vector3(20f, 4.1f, -5.5f), PickupType.Weapon, WeaponSlot.SMG);
            CreatePickup("Sky_Grenade_W", new Vector3(-20f, 4.1f, -5.5f), PickupType.Grenade, WeaponSlot.Pistol, 2);
            CreatePickup("Sky_Grenade_E", new Vector3(20f, 4.1f, 5.5f), PickupType.Grenade, WeaponSlot.Pistol, 2);
            CreatePickup("Sky_Health_S", new Vector3(0f, 0.9f, -12.5f), PickupType.Health, WeaponSlot.Pistol, 25);
            CreatePickup("Sky_Health_N", new Vector3(0f, 0.9f, 12.5f), PickupType.Health, WeaponSlot.Pistol, 25);
            CreatePickup("Sky_Armor_W", new Vector3(-5.5f, 1.2f, 4.5f), PickupType.Armor, WeaponSlot.Pistol, 25);
            CreatePickup("Sky_Armor_E", new Vector3(5.5f, 1.2f, -4.5f), PickupType.Armor, WeaponSlot.Pistol, 25);
            CreatePickup("Sky_Ammo_W", new Vector3(-23.0f, 4.1f, 0f), PickupType.Ammo, WeaponSlot.Pistol, 1);
            CreatePickup("Sky_Ammo_E", new Vector3(23.0f, 4.1f, 0f), PickupType.Ammo, WeaponSlot.Pistol, 1);
            CreatePickup("Sky_Disc_N", new Vector3(0f, 1.2f, 5.2f), PickupType.Weapon, WeaponSlot.DiscLauncher);
            CreatePickup("Sky_Quad_S", new Vector3(0f, 1.2f, -5.2f), PickupType.QuadDamage, WeaponSlot.Pistol, 1);
            CreatePickup("Sky_Mega_W", new Vector3(-22.8f, 4.1f, -3.5f), PickupType.MegaArmor, WeaponSlot.Pistol, 100);
            CreatePickup("Sky_Vortex_E", new Vector3(22.8f, 4.1f, 3.5f), PickupType.VortexGrenade, WeaponSlot.Pistol, 1);
            CreateMeleePickup("Sky_Hammer_Center", new Vector3(0f, 1.2f, 0f), MeleeType.Hammer);

            // Lethal Void Fall Plane
            GameObject voidGo = new GameObject("VoidHazard");
            voidGo.transform.SetParent(transform, false);
            voidGo.transform.position = new Vector3(0f, -10f, 0f);
            BoxCollider voidCol = voidGo.AddComponent<BoxCollider>();
            voidCol.isTrigger = true;
            voidCol.size = new Vector3(160f, 4f, 160f);
            voidGo.AddComponent<VoidHazard>();

            spawnA = CreateSpawnPoint("Spawn_A", new Vector3(0f, 0.1f, -26.5f), 0f);
            spawnB = CreateSpawnPoint("Spawn_B", new Vector3(0f, 0.1f, 26.5f), 180f);
        }

        private void BuildSurfCanyon()
        {
            ConfigureAtmosphere(new Color(0.09f, 0.07f, 0.06f), 38f, 130f);
            CreateMaterials(new Color(0.92f, 0.88f, 0.82f), new Color(0.46f, 0.36f, 0.28f), new Color(0.18f, 0.10f, 0.03f));

            Material amberTrim = ProceduralTextures.CreateRetroMaterial(
                new Color(1f, 0.72f, 0.15f), ProceduralTextures.SolidWhite, Vector2.one, new Color(0.75f, 0.45f, 0.05f), 0f);

            // Long 56m x 82m Canyon Floor
            CreateBox("CanyonFloor", new Vector3(0f, -0.5f, 0f), new Vector3(56f, 1f, 82f), _floorMat, new Vector2(14f, 20f));
            CreateBox("Wall_North", new Vector3(0f, 9f, 41.5f), new Vector3(58f, 18f, 1f), _wallMat, new Vector2(14f, 4f));
            CreateBox("Wall_South", new Vector3(0f, 9f, -41.5f), new Vector3(58f, 18f, 1f), _wallMat, new Vector2(14f, 4f));
            CreateBox("Wall_East", new Vector3(28.5f, 9f, 0f), new Vector3(1f, 18f, 84f), _wallMat, new Vector2(20f, 4f));
            CreateBox("Wall_West", new Vector3(-28.5f, 9f, 0f), new Vector3(1f, 18f, 84f), _wallMat, new Vector2(20f, 4f));

            // Dual 54m Mega Surf Ramps along East & West walls
            CreateSurfRamp("MegaSurf_West", new Vector3(-21f, 0f, 0f), 10f, 8.2f, 54f, true);
            CreateSurfRamp("MegaSurf_East", new Vector3(21f, 0f, 0f), 10f, 8.2f, 54f, false);

            // High Overhead Sniper Catwalk running East-West across center
            CreateBox("Catwalk_Center", new Vector3(0f, 5.4f, 0f), new Vector3(24f, 0.75f, 6.5f), _accentMat, new Vector2(6f, 2f));
            CreateBox("Catwalk_TrimN", new Vector3(0f, 5.4f, 3.3f), new Vector3(24.1f, 0.16f, 0.14f), amberTrim, Vector2.one);
            CreateBox("Catwalk_TrimS", new Vector3(0f, 5.4f, -3.3f), new Vector3(24.1f, 0.16f, 0.14f), amberTrim, Vector2.one);
            CreateBox("Catwalk_PillarW", new Vector3(-9.5f, 2.5f, 0f), new Vector3(2.0f, 5.0f, 2.0f), _wallMat, Vector2.one);
            CreateBox("Catwalk_PillarE", new Vector3(9.5f, 2.5f, 0f), new Vector3(2.0f, 5.0f, 2.0f), _wallMat, Vector2.one);

            // Spawn Bunkers + Ramp Launchers toward the Mega Surf Lanes
            CreateBox("Bunker_S", new Vector3(0f, 1.5f, -29f), new Vector3(8f, 3f, 2f), _wallMat, new Vector2(2f, 1f));
            CreateBox("Bunker_N", new Vector3(0f, 1.5f, 29f), new Vector3(8f, 3f, 2f), _wallMat, new Vector2(2f, 1f));
            CreateBox("MidBox_NW", new Vector3(-7f, 1.2f, 14f), new Vector3(3.2f, 2.4f, 3.2f), _wallMat, Vector2.one);
            CreateBox("MidBox_SE", new Vector3(7f, 1.2f, -14f), new Vector3(3.2f, 2.4f, 3.2f), _wallMat, Vector2.one);
            CreateBox("MidBox_NE", new Vector3(7f, 1.2f, 14f), new Vector3(3.2f, 2.4f, 3.2f), _wallMat, Vector2.one);
            CreateBox("MidBox_SW", new Vector3(-7f, 1.2f, -14f), new Vector3(3.2f, 2.4f, 3.2f), _wallMat, Vector2.one);

            // Speed-Launch Jump Pads onto Mega Surf Ramps & Center Catwalk
            CreateJumpPad("CanyonPad_SW", new Vector3(-13f, 0.1f, -31f), new Vector3(-5f, 16f, 14f));
            CreateJumpPad("CanyonPad_SE", new Vector3(13f, 0.1f, -31f), new Vector3(5f, 16f, 14f));
            CreateJumpPad("CanyonPad_NW", new Vector3(-13f, 0.1f, 31f), new Vector3(-5f, 16f, -14f));
            CreateJumpPad("CanyonPad_NE", new Vector3(13f, 0.1f, 31f), new Vector3(5f, 16f, -14f));

            CreateJumpPad("CanyonPad_CatS", new Vector3(0f, 0.1f, -8.5f), new Vector3(0f, 17f, 3f));
            CreateJumpPad("CanyonPad_CatN", new Vector3(0f, 0.1f, 8.5f), new Vector3(0f, 17f, -3f));

            // Pickups
            CreatePickup("Canyon_Railgun", new Vector3(0f, 6.6f, 0f), PickupType.Weapon, WeaponSlot.Railgun);
            CreatePickup("Canyon_Rocket_W", new Vector3(-10f, 6.6f, 0f), PickupType.Weapon, WeaponSlot.RocketLauncher);
            CreatePickup("Canyon_Rocket_E", new Vector3(10f, 6.6f, 0f), PickupType.Weapon, WeaponSlot.RocketLauncher);
            CreatePickup("Canyon_Shotgun_S", new Vector3(0f, 1.0f, -18f), PickupType.Weapon, WeaponSlot.Shotgun);
            CreatePickup("Canyon_Shotgun_N", new Vector3(0f, 1.0f, 18f), PickupType.Weapon, WeaponSlot.Shotgun);
            CreatePickup("Canyon_SMG_SW", new Vector3(-12f, 1.0f, -14f), PickupType.Weapon, WeaponSlot.SMG);
            CreatePickup("Canyon_SMG_NE", new Vector3(12f, 1.0f, 14f), PickupType.Weapon, WeaponSlot.SMG);
            CreatePickup("Canyon_Grenade_SE", new Vector3(12f, 1.0f, -14f), PickupType.Grenade, WeaponSlot.Pistol, 2);
            CreatePickup("Canyon_Grenade_NW", new Vector3(-12f, 1.0f, 14f), PickupType.Grenade, WeaponSlot.Pistol, 2);
            CreatePickup("Canyon_Health_S", new Vector3(0f, 1.0f, -24f), PickupType.Health, WeaponSlot.Pistol, 25);
            CreatePickup("Canyon_Health_N", new Vector3(0f, 1.0f, 24f), PickupType.Health, WeaponSlot.Pistol, 25);
            CreatePickup("Canyon_Armor_W", new Vector3(-4f, 1.0f, 0f), PickupType.Armor, WeaponSlot.Pistol, 25);
            CreatePickup("Canyon_Armor_E", new Vector3(4f, 1.0f, 0f), PickupType.Armor, WeaponSlot.Pistol, 25);
            CreatePickup("Canyon_Ammo_W", new Vector3(-7f, 1.0f, 0f), PickupType.Ammo, WeaponSlot.Pistol, 1);
            CreatePickup("Canyon_Ammo_E", new Vector3(7f, 1.0f, 0f), PickupType.Ammo, WeaponSlot.Pistol, 1);
            CreatePickup("Canyon_Disc_S", new Vector3(0f, 1.0f, -10f), PickupType.Weapon, WeaponSlot.DiscLauncher);
            CreatePickup("Canyon_Quad_N", new Vector3(0f, 1.1f, 10f), PickupType.QuadDamage, WeaponSlot.Pistol, 1);
            CreatePickup("Canyon_Mega_CatW", new Vector3(-5.2f, 6.6f, 0f), PickupType.MegaArmor, WeaponSlot.Pistol, 100);
            CreatePickup("Canyon_Vortex_CatE", new Vector3(5.2f, 6.6f, 0f), PickupType.VortexGrenade, WeaponSlot.Pistol, 1);
            CreateMeleePickup("Canyon_Katana_Mid", new Vector3(0f, 1.0f, 0f), MeleeType.Katana);

            spawnA = CreateSpawnPoint("Spawn_A", new Vector3(0f, 0.1f, -35.5f), 0f);
            spawnB = CreateSpawnPoint("Spawn_B", new Vector3(0f, 0.1f, 35.5f), 180f);
        }

        private void BuildIceGlacier()
        {
            groundFrictionScale = 0.14f;
            groundAccelScale = 0.65f;
            environmentTag = "SLICK ICE (LOW FRICTION)";
            ConfigureAtmosphere(new Color(0.08f, 0.14f, 0.22f), 32f, 118f);
            CreateMaterials(new Color(0.75f, 0.94f, 1f), new Color(0.45f, 0.78f, 0.96f), new Color(0.06f, 0.22f, 0.34f));

            Material iceCrystal = ProceduralTextures.CreateRetroMaterial(
                new Color(0.55f, 0.92f, 1f), ProceduralTextures.SolidWhite, Vector2.one, new Color(0.14f, 0.45f, 0.65f), 0f);

            // Wide Frozen Lake Rink (68m x 56m)
            CreateBox("IceFloor", new Vector3(0f, -0.5f, 0f), new Vector3(68f, 1f, 56f), _floorMat, new Vector2(18f, 14f));
            CreateBox("IceWall_N", new Vector3(0f, 8f, 28.5f), new Vector3(70f, 16f, 1f), _wallMat, new Vector2(16f, 4f));
            CreateBox("IceWall_S", new Vector3(0f, 8f, -28.5f), new Vector3(70f, 16f, 1f), _wallMat, new Vector2(16f, 4f));
            CreateBox("IceWall_E", new Vector3(34.5f, 8f, 0f), new Vector3(1f, 16f, 58f), _wallMat, new Vector2(14f, 4f));
            CreateBox("IceWall_W", new Vector3(-34.5f, 8f, 0f), new Vector3(1f, 16f, 58f), _wallMat, new Vector2(14f, 4f));

            // Curved-feeling Ice Ramps & Elevated Frozen Ridge
            CreateBox("GlacierRidge_Center", new Vector3(0f, 3.2f, 0f), new Vector3(12f, 0.8f, 12f), _accentMat, new Vector2(3f, 3f));
            CreateWedge("IceRamp_W", new Vector3(-9.5f, 0f, 0f), new Vector3(7f, 3.2f, 6f), 90f, _rampMat);
            CreateWedge("IceRamp_E", new Vector3(9.5f, 0f, 0f), new Vector3(7f, 3.2f, 6f), -90f, _rampMat);

            // Crystal Spires & Ice Bowl Banked Surf Ramps
            CreateSurfRamp("IceBank_W", new Vector3(-26f, 0f, 0f), 7f, 5.8f, 36f, true);
            CreateSurfRamp("IceBank_E", new Vector3(26f, 0f, 0f), 7f, 5.8f, 36f, false);

            CreateBox("Crystal_NW", new Vector3(-14f, 2.5f, 14f), new Vector3(2.8f, 5f, 2.8f), iceCrystal, Vector2.one);
            CreateBox("Crystal_NE", new Vector3(14f, 2.5f, 14f), new Vector3(2.8f, 5f, 2.8f), iceCrystal, Vector2.one);
            CreateBox("Crystal_SW", new Vector3(-14f, 2.5f, -14f), new Vector3(2.8f, 5f, 2.8f), iceCrystal, Vector2.one);
            CreateBox("Crystal_SE", new Vector3(14f, 2.5f, -14f), new Vector3(2.8f, 5f, 2.8f), iceCrystal, Vector2.one);

            // Jump Pads
            CreateJumpPad("IcePad_S", new Vector3(0f, 0.1f, -14f), new Vector3(0f, 17.5f, 7.5f));
            CreateJumpPad("IcePad_N", new Vector3(0f, 0.1f, 14f), new Vector3(0f, 17.5f, -7.5f));
            CreateJumpPad("IcePad_W", new Vector3(-20f, 0.1f, -19f), new Vector3(2f, 18f, 8f));
            CreateJumpPad("IcePad_E", new Vector3(20f, 0.1f, 19f), new Vector3(-2f, 18f, -8f));

            // Pickups
            CreatePickup("Ice_Railgun", new Vector3(0f, 4.4f, 0f), PickupType.Weapon, WeaponSlot.Railgun);
            CreatePickup("Ice_Rocket_W", new Vector3(-18.5f, 1.0f, 0f), PickupType.Weapon, WeaponSlot.RocketLauncher);
            CreatePickup("Ice_Rocket_E", new Vector3(18.5f, 1.0f, 0f), PickupType.Weapon, WeaponSlot.RocketLauncher);
            CreatePickup("Ice_Shotgun_S", new Vector3(-8f, 1.0f, -17f), PickupType.Weapon, WeaponSlot.Shotgun);
            CreatePickup("Ice_Shotgun_N", new Vector3(8f, 1.0f, 17f), PickupType.Weapon, WeaponSlot.Shotgun);
            CreatePickup("Ice_SMG_SE", new Vector3(8f, 1.0f, -17f), PickupType.Weapon, WeaponSlot.SMG);
            CreatePickup("Ice_SMG_NW", new Vector3(-8f, 1.0f, 17f), PickupType.Weapon, WeaponSlot.SMG);
            CreateMeleePickup("Ice_Katana_W", new Vector3(-14f, 1.0f, 7f), MeleeType.Katana);
            CreateMeleePickup("Ice_Katana_E", new Vector3(14f, 1.0f, -7f), MeleeType.Katana);
            CreatePickup("Ice_Grenade_W", new Vector3(-14f, 1.0f, -7f), PickupType.Grenade, WeaponSlot.Pistol, 2);
            CreatePickup("Ice_Grenade_E", new Vector3(14f, 1.0f, 7f), PickupType.Grenade, WeaponSlot.Pistol, 2);
            CreatePickup("Ice_Ammo_S", new Vector3(0f, 1.0f, -9f), PickupType.Ammo, WeaponSlot.Pistol, 1);
            CreatePickup("Ice_Ammo_N", new Vector3(0f, 1.0f, 9f), PickupType.Ammo, WeaponSlot.Pistol, 1);
            CreatePickup("Ice_Health_W", new Vector3(-20f, 1.0f, 12f), PickupType.Health, WeaponSlot.Pistol, 25);
            CreatePickup("Ice_Health_E", new Vector3(20f, 1.0f, -12f), PickupType.Health, WeaponSlot.Pistol, 25);
            CreatePickup("Ice_Disc_N", new Vector3(0f, 1.1f, 5.5f), PickupType.Weapon, WeaponSlot.DiscLauncher);
            CreatePickup("Ice_Quad_S", new Vector3(0f, 1.1f, -5.5f), PickupType.QuadDamage, WeaponSlot.Pistol, 1);
            CreatePickup("Ice_Mega_Top", new Vector3(0f, 4.4f, -3.5f), PickupType.MegaArmor, WeaponSlot.Pistol, 100);
            CreatePickup("Ice_Vortex_Top", new Vector3(0f, 4.4f, 3.5f), PickupType.VortexGrenade, WeaponSlot.Pistol, 1);

            spawnA = CreateSpawnPoint("Spawn_A", new Vector3(0f, 0.1f, -24f), 0f);
            spawnB = CreateSpawnPoint("Spawn_B", new Vector3(0f, 0.1f, 24f), 180f);
        }

        private void BuildMovingRig()
        {
            environmentTag = "KINETIC MOVING PLATFORMS";
            ConfigureAtmosphere(new Color(0.05f, 0.08f, 0.09f), 36f, 125f);
            CreateMaterials(new Color(0.84f, 0.90f, 0.88f), new Color(0.24f, 0.48f, 0.44f), new Color(0.04f, 0.16f, 0.12f));

            Material kineticTrim = ProceduralTextures.CreateRetroMaterial(
                new Color(0.25f, 1f, 0.55f), ProceduralTextures.SolidWhite, Vector2.one, new Color(0.10f, 0.65f, 0.30f), 0f);

            // Base Arena Floor + Walls
            CreateBox("RigFloor", new Vector3(0f, -0.5f, 0f), new Vector3(66f, 1f, 56f), _floorMat, new Vector2(16f, 14f));
            CreateBox("RigWall_N", new Vector3(0f, 9f, 28.5f), new Vector3(68f, 18f, 1f), _wallMat, new Vector2(16f, 4f));
            CreateBox("RigWall_S", new Vector3(0f, 9f, -28.5f), new Vector3(68f, 18f, 1f), _wallMat, new Vector2(16f, 4f));
            CreateBox("RigWall_E", new Vector3(33.5f, 9f, 0f), new Vector3(1f, 18f, 58f), _wallMat, new Vector2(14f, 4f));
            CreateBox("RigWall_W", new Vector3(-33.5f, 9f, 0f), new Vector3(1f, 18f, 58f), _wallMat, new Vector2(14f, 4f));

            // Stationary High Docks at North & South
            CreateBox("Dock_S", new Vector3(0f, 2.2f, -20f), new Vector3(16f, 0.8f, 10f), _accentMat, new Vector2(4f, 2f));
            CreateBox("Dock_N", new Vector3(0f, 2.2f, 20f), new Vector3(16f, 0.8f, 10f), _accentMat, new Vector2(4f, 2f));
            CreateWedge("DockRamp_S", new Vector3(0f, 0f, -12.5f), new Vector3(6f, 2.2f, 5f), 180f, _wallMat);
            CreateWedge("DockRamp_N", new Vector3(0f, 0f, 12.5f), new Vector3(6f, 2.2f, 5f), 0f, _wallMat);

            // 1) Central Oscillating Elevator / Shuttle Deck (moves vertically + North-South)
            GameObject shuttle = CreateBox("MovingShuttle_Center", new Vector3(0f, 2.8f, -6f), new Vector3(10f, 0.9f, 10f), _accentMat, new Vector2(3f, 3f));
            CreateBoxChild(shuttle.transform, "Trim", new Vector3(0f, 0f, 0f), new Vector3(1.03f, 0.35f, 1.03f), kineticTrim);
            MovingPlatform shuttleMover = shuttle.AddComponent<MovingPlatform>();
            shuttleMover.moveOffset = new Vector3(0f, 2.8f, 12f);
            shuttleMover.cycleSpeed = 0.16f;
            CreatePickup("Rig_Railgun_Shuttle", new Vector3(0f, 1.15f, 0f), PickupType.Weapon, WeaponSlot.Railgun, 1, shuttle.transform);

            // 2) Two East/West Sweeping Ferries gliding across the side lanes
            GameObject ferryW = CreateBox("MovingFerry_W", new Vector3(-22f, 3.4f, -11f), new Vector3(8f, 0.8f, 8f), _accentMat, new Vector2(2f, 2f));
            MovingPlatform ferryWMover = ferryW.AddComponent<MovingPlatform>();
            ferryWMover.moveOffset = new Vector3(0f, 0f, 22f);
            ferryWMover.cycleSpeed = 0.20f;
            CreatePickup("Rig_Rocket_W", new Vector3(0f, 1.15f, 0f), PickupType.Weapon, WeaponSlot.RocketLauncher, 1, ferryW.transform);

            GameObject ferryE = CreateBox("MovingFerry_E", new Vector3(22f, 3.4f, 11f), new Vector3(8f, 0.8f, 8f), _accentMat, new Vector2(2f, 2f));
            MovingPlatform ferryEMover = ferryE.AddComponent<MovingPlatform>();
            ferryEMover.moveOffset = new Vector3(0f, 0f, -22f);
            ferryEMover.cycleSpeed = 0.20f;
            CreatePickup("Rig_Rocket_E", new Vector3(0f, 1.15f, 0f), PickupType.Weapon, WeaponSlot.RocketLauncher, 1, ferryE.transform);

            // 3) Rotating Turntable Cover Pillars in the Pit
            GameObject rotorW = CreateBox("RotatingCover_W", new Vector3(-11f, 1.6f, 0f), new Vector3(6.5f, 3.2f, 1.4f), _wallMat, new Vector2(2f, 1f));
            rotorW.AddComponent<MovingPlatform>().rotateSpeedY = 38f;
            GameObject rotorE = CreateBox("RotatingCover_E", new Vector3(11f, 1.6f, 0f), new Vector3(6.5f, 3.2f, 1.4f), _wallMat, new Vector2(2f, 1f));
            rotorE.AddComponent<MovingPlatform>().rotateSpeedY = -38f;

            // Jump Pads onto Docks & Shuttles
            CreateJumpPad("RigPad_SW", new Vector3(-15f, 0.1f, -18f), new Vector3(-2f, 18.5f, 5f));
            CreateJumpPad("RigPad_NE", new Vector3(15f, 0.1f, 18f), new Vector3(2f, 18.5f, -5f));
            CreateJumpPad("RigPad_NW", new Vector3(-15f, 0.1f, 18f), new Vector3(-2f, 18.5f, -5f));
            CreateJumpPad("RigPad_SE", new Vector3(15f, 0.1f, -18f), new Vector3(2f, 18.5f, 5f));

            // Stationary Pit Pickups (Hammer + Shotgun + SMG + Grenades + Ammo + Health)
            CreateMeleePickup("Rig_Hammer_CenterPit", new Vector3(0f, 1.0f, 0f), MeleeType.Hammer);
            CreatePickup("Rig_Shotgun_S", new Vector3(-6f, 3.4f, -20f), PickupType.Weapon, WeaponSlot.Shotgun);
            CreatePickup("Rig_Shotgun_N", new Vector3(6f, 3.4f, 20f), PickupType.Weapon, WeaponSlot.Shotgun);
            CreatePickup("Rig_SMG_S", new Vector3(6f, 3.4f, -20f), PickupType.Weapon, WeaponSlot.SMG);
            CreatePickup("Rig_SMG_N", new Vector3(-6f, 3.4f, 20f), PickupType.Weapon, WeaponSlot.SMG);
            CreatePickup("Rig_Grenade_W", new Vector3(-18f, 1.0f, 0f), PickupType.Grenade, WeaponSlot.Pistol, 2);
            CreatePickup("Rig_Grenade_E", new Vector3(18f, 1.0f, 0f), PickupType.Grenade, WeaponSlot.Pistol, 2);
            CreatePickup("Rig_Ammo_S", new Vector3(0f, 1.0f, -7f), PickupType.Ammo, WeaponSlot.Pistol, 1);
            CreatePickup("Rig_Ammo_N", new Vector3(0f, 1.0f, 7f), PickupType.Ammo, WeaponSlot.Pistol, 1);
            CreatePickup("Rig_Health_W", new Vector3(-27f, 1.0f, 0f), PickupType.Health, WeaponSlot.Pistol, 25);
            CreatePickup("Rig_Health_E", new Vector3(27f, 1.0f, 0f), PickupType.Health, WeaponSlot.Pistol, 25);
            CreatePickup("Rig_Disc_N", new Vector3(0f, 1.0f, 3.8f), PickupType.Weapon, WeaponSlot.DiscLauncher);
            CreatePickup("Rig_Quad_S", new Vector3(0f, 1.1f, -3.8f), PickupType.QuadDamage, WeaponSlot.Pistol, 1);
            CreatePickup("Rig_Mega_S", new Vector3(0f, 3.4f, -20f), PickupType.MegaArmor, WeaponSlot.Pistol, 100);
            CreatePickup("Rig_Vortex_N", new Vector3(0f, 3.4f, 20f), PickupType.VortexGrenade, WeaponSlot.Pistol, 1);

            spawnA = CreateSpawnPoint("Spawn_A", new Vector3(0f, 2.7f, -23.5f), 0f);
            spawnB = CreateSpawnPoint("Spawn_B", new Vector3(0f, 2.7f, 23.5f), 180f);
        }

        public void ResetAllPickups()
        {
            foreach (var item in GetComponentsInChildren<PickupItem>(true))
                item.ResetPickup();
            foreach (var mp in GetComponentsInChildren<MovingPlatform>(true))
                mp.ResetCycle();
            foreach (var db in GetComponentsInChildren<DestructibleBridge>(true))
                db.ResetBridge();
            foreach (var gate in GetComponentsInChildren<SwitchableLaserGate>(true))
                gate.ResetGate();
        }

        private void ClearChildren()
        {
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                if (Application.isPlaying)
                    Destroy(transform.GetChild(i).gameObject);
                else
                    DestroyImmediate(transform.GetChild(i).gameObject);
            }
        }

        internal void ConfigureAtmosphere(Color fogColor, float fogStart, float fogEnd)
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = fogStart;
            RenderSettings.fogEndDistance = fogEnd;
            RenderSettings.fogColor = fogColor;

            Camera cam = Camera.main;
            if (cam != null)
            {
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = RenderSettings.fogColor;
            }

            if (FindObjectOfType<Light>() == null)
            {
                GameObject lightGo = new GameObject("ArenaSun");
                lightGo.transform.SetParent(transform, false);
                lightGo.transform.rotation = Quaternion.Euler(48f, -32f, 0f);
                Light l = lightGo.AddComponent<Light>();
                l.type = LightType.Directional;
                l.intensity = 1.1f;
                l.color = new Color(0.95f, 0.96f, 1f);
            }
        }

        internal void CreateMaterials(Color floorTint, Color accentTint, Color rampEmission)
        {
            _floorMat = ProceduralTextures.CreateRetroMaterial(
                floorTint,
                ProceduralTextures.GridFloor,
                Vector2.one,
                null,
                0f);

            _wallMat = ProceduralTextures.CreateRetroMaterial(
                new Color(0.84f, 0.86f, 0.92f),
                ProceduralTextures.GridWall,
                Vector2.one,
                null,
                0f);

            _accentMat = ProceduralTextures.CreateRetroMaterial(
                accentTint,
                ProceduralTextures.GridFloor,
                Vector2.one,
                accentTint * 0.14f,
                0f);

            _rampMat = ProceduralTextures.CreateRetroMaterial(
                Color.white,
                ProceduralTextures.RampStripe,
                new Vector2(6f, 2f),
                rampEmission,
                0f);

            _padMat = ProceduralTextures.CreateRetroMaterial(
                Color.white,
                ProceduralTextures.HazardStripe,
                new Vector2(2f, 2f),
                new Color(0.35f, 0.22f, 0.02f),
                0f);
        }

        internal GameObject CreateBox(string name, Vector3 pos, Vector3 scale, Material baseMat, Vector2 tiling)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(transform, false);
            go.transform.position = pos;
            go.transform.localScale = scale;

            Renderer r = go.GetComponent<Renderer>();
            if (r != null)
            {
                Material m = new Material(baseMat);
                m.mainTextureScale = tiling;
                r.material = m;
            }
            return go;
        }

        internal GameObject CreateWedge(string name, Vector3 basePos, Vector3 size, float yRot, Material mat)
        {
            // Wedge sloping upward toward +Z
            Mesh mesh = new Mesh();
            float hx = size.x * 0.5f;
            float hz = size.z * 0.5f;
            float h = size.y;

            Vector3[] verts = new Vector3[]
            {
                // Bottom (4)
                new Vector3(-hx, 0f, -hz), new Vector3(hx, 0f, -hz),
                new Vector3(hx, 0f, hz),   new Vector3(-hx, 0f, hz),
                // Top ridge at +Z (2)
                new Vector3(-hx, h, hz),   new Vector3(hx, h, hz)
            };

            int[] tris = new int[]
            {
                // Slope (front -Z to top +Z)
                0, 4, 5, 0, 5, 1,
                // Back (+Z)
                3, 2, 5, 3, 5, 4,
                // Left (-X)
                0, 3, 4,
                // Right (+X)
                1, 5, 2,
                // Bottom
                0, 1, 2, 0, 2, 3
            };

            Vector2[] uvs = new Vector2[]
            {
                new Vector2(0, 0), new Vector2(1, 0),
                new Vector2(1, 1), new Vector2(0, 1),
                new Vector2(0, 1), new Vector2(1, 1)
            };

            mesh.vertices = verts;
            mesh.triangles = tris;
            mesh.uv = uvs;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            GameObject go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.position = basePos;
            go.transform.rotation = Quaternion.Euler(0f, yRot, 0f);

            MeshFilter mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            MeshRenderer mr = go.AddComponent<MeshRenderer>();
            mr.material = new Material(mat);
            MeshCollider mc = go.AddComponent<MeshCollider>();
            mc.sharedMesh = mesh;
            return go;
        }

        internal void CreateSurfRamp(string name, Vector3 centerBase, float width, float height, float length, bool slopeFacesInwardRight)
        {
            // Creates a triangular prism along Z so players can surf along its sloped face
            float yRot = slopeFacesInwardRight ? 90f : -90f;
            CreateWedge(name, centerBase, new Vector3(length, height, width), yRot, _rampMat);
        }

        public void CreateJumpPad(string name, Vector3 pos, Vector3 launchVel)
        {
            GameObject go = CreateBox(name, pos, new Vector3(2.8f, 0.25f, 2.8f), _padMat, new Vector2(2f, 2f));
            BoxCollider trig = go.AddComponent<BoxCollider>();
            trig.isTrigger = true;
            // Compensate for localScale.y = 0.25 so the trigger covers ~1.6m above the pad
            trig.center = new Vector3(0f, 3.2f, 0f);
            trig.size = new Vector3(1.05f, 6.4f, 1.05f);

            JumpPad pad = go.AddComponent<JumpPad>();
            pad.launchVelocity = launchVel;
        }

        internal GameObject CreateBoxChild(Transform parent, string name, Vector3 localPos, Vector3 localScale, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            Collider c = go.GetComponent<Collider>();
            if (c != null)
            {
                if (Application.isPlaying) Destroy(c);
                else DestroyImmediate(c);
            }
            Renderer r = go.GetComponent<Renderer>();
            if (r != null) r.material = mat;
            return go;
        }

        public void CreatePickup(string name, Vector3 pos, PickupType type, WeaponSlot weapon = WeaponSlot.Railgun, int amount = 25, Transform customParent = null)
        {
            PickupItem item = CreatePickupBase(name, pos, customParent);
            item.Initialize(type, weapon, amount);
        }

        public void CreateMeleePickup(string name, Vector3 pos, MeleeType melee, Transform customParent = null)
        {
            PickupItem item = CreatePickupBase(name, pos, customParent);
            item.InitializeMelee(melee);
        }

        private PickupItem CreatePickupBase(string name, Vector3 pos, Transform customParent)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.position = pos;

            SphereCollider sc = go.AddComponent<SphereCollider>();
            sc.radius = 1.1f;
            sc.isTrigger = true;

            PickupItem item = go.AddComponent<PickupItem>();
            if (customParent != null)
            {
                float sy = Mathf.Max(0.1f, Mathf.Abs(customParent.lossyScale.y));
                // Keep pickup GameObject unscaled under ArenaMapBuilder while ensuring the pad clears the deck top.
                float minLocalY = 0.5f + (0.86f / sy);
                item.AttachToPlatform(customParent, new Vector3(pos.x, Mathf.Max(pos.y, minLocalY), pos.z));
            }
            return item;
        }

        internal Transform CreateSpawnPoint(string name, Vector3 pos, float yaw)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            return go.transform;
        }

        internal void CreateTeleporterPair(string namePrefix, Vector3 posA, float yawA, Vector3 posB, float yawB, Color color)
        {
            ArenaTeleporter pA = BuildOnePortal($"{namePrefix}_A", posA, yawA, color);
            ArenaTeleporter pB = BuildOnePortal($"{namePrefix}_B", posB, yawB, color);
            pA.destination = pB;
            pB.destination = pA;
        }

        private ArenaTeleporter BuildOnePortal(string name, Vector3 pos, float yaw, Color color)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            BoxCollider bc = go.AddComponent<BoxCollider>();
            bc.isTrigger = true;
            bc.center = new Vector3(0f, 1.35f, 0f);
            bc.size = new Vector3(2.1f, 2.7f, 1.2f);
            ArenaTeleporter tp = go.AddComponent<ArenaTeleporter>();
            tp.InitializeVisuals(color);
            return tp;
        }

        internal GameObject CreateDestructibleBridge(string name, Vector3 pos, Vector3 scale)
        {
            Material glassMat = ProceduralTextures.CreateRetroMaterial(
                new Color(0.35f, 0.88f, 1f),
                ProceduralTextures.GridFloor,
                new Vector2(Mathf.Max(1f, scale.x * 0.5f), Mathf.Max(1f, scale.z * 0.5f)),
                new Color(0.15f, 0.55f, 0.72f),
                0f);
            GameObject go = CreateBox(name, pos, scale, glassMat, new Vector2(Mathf.Max(1f, scale.x * 0.4f), Mathf.Max(1f, scale.z * 0.4f)));
            go.AddComponent<DestructibleBridge>();
            return go;
        }

        internal void CreateUpdraftVent(string name, Vector3 centerPos, float width, float height)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.position = centerPos;
            BoxCollider bc = go.AddComponent<BoxCollider>();
            bc.isTrigger = true;
            bc.size = new Vector3(width, height, width);
            UpdraftVent vent = go.AddComponent<UpdraftVent>();
            vent.InitializeVisuals(height, width);
        }

        internal void CreateLaserGateWithSwitches(string namePrefix, Vector3 gatePos, Vector3 gateSize, float gateYaw, Vector3 switchPosA, Vector3 switchPosB)
        {
            GameObject gateGo = new GameObject($"{namePrefix}_Gate");
            gateGo.transform.SetParent(transform, false);
            gateGo.transform.position = gatePos;
            gateGo.transform.rotation = Quaternion.Euler(0f, gateYaw, 0f);
            BoxCollider bc = gateGo.AddComponent<BoxCollider>();
            bc.isTrigger = true;
            bc.size = gateSize;

            Material laserMat = ProceduralTextures.CreateRetroMaterial(
                new Color(1f, 0.20f, 0.25f), ProceduralTextures.SolidWhite, Vector2.one, new Color(1f, 0.15f, 0.20f) * 0.9f, 0f);
            for (int b = -1; b <= 1; b++)
                CreateBoxChild(gateGo.transform, $"LaserBeam_{b}", new Vector3(0f, b * (gateSize.y * 0.26f), 0f), new Vector3(gateSize.x, 0.16f, 0.16f), laserMat);

            SwitchableLaserGate gate = gateGo.AddComponent<SwitchableLaserGate>();
            gate.Setup(true);

            SpawnSwitchCrystal($"{namePrefix}_SwitchA", switchPosA, gate);
            SpawnSwitchCrystal($"{namePrefix}_SwitchB", switchPosB, gate);
        }

        private void SpawnSwitchCrystal(string name, Vector3 pos, SwitchableLaserGate gate)
        {
            GameObject swGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            swGo.name = name;
            swGo.transform.SetParent(transform, false);
            swGo.transform.position = pos;
            swGo.transform.localScale = Vector3.one * 0.85f;
            swGo.transform.rotation = Quaternion.Euler(45f, 45f, 0f);
            BoxCollider solid = swGo.GetComponent<BoxCollider>();
            if (solid != null) solid.size = Vector3.one * 1.4f;
            SphereCollider touchTrig = swGo.AddComponent<SphereCollider>();
            touchTrig.isTrigger = true;
            touchTrig.radius = 1.5f;

            Renderer r = swGo.GetComponent<Renderer>();
            if (r != null)
            {
                r.material = ProceduralTextures.CreateRetroMaterial(
                    new Color(1f, 0.25f, 0.28f), ProceduralTextures.SolidWhite, Vector2.one, new Color(0.8f, 0.15f, 0.2f), 0f);
            }

            ArenaSwitch sw = swGo.AddComponent<ArenaSwitch>();
            sw.Initialize(gate);
        }

        internal void CreateWallKickStrip(string name, Vector3 pos, Vector3 scale)
        {
            Material stripMat = ProceduralTextures.CreateRetroMaterial(
                new Color(0.25f, 1f, 0.72f),
                ProceduralTextures.RampStripe,
                new Vector2(2f, 2f),
                new Color(0.10f, 0.65f, 0.45f),
                0f);
            CreateBox($"WallKick_{name}", pos, scale, stripMat, new Vector2(2f, 2f));
        }
    }
}
