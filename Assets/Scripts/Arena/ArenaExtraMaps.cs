using UnityEngine;

namespace LowFiArena
{
    /// <summary>
    /// Builds maps 5..19 using clean reusable arena building blocks and environment presets.
    /// </summary>
    public static class ArenaExtraMaps
    {
        public static void BuildExtraMap(ArenaMapBuilder b, ArenaMapId mapId)
        {
            switch (mapId)
            {
                case ArenaMapId.NeonPyramid: BuildNeonPyramid(b); break;
                case ArenaMapId.LavaFoundry: BuildLavaFoundry(b); break;
                case ArenaMapId.ZeroGOrbital: BuildZeroGOrbital(b); break;
                case ArenaMapId.HyperSpeedway: BuildHyperSpeedway(b); break;
                case ArenaMapId.TwinFortress: BuildTwinFortress(b); break;
                case ArenaMapId.LaserGrid: BuildLaserGrid(b); break;
                case ArenaMapId.VoidRings: BuildVoidRings(b); break;
                case ArenaMapId.Clockwork: BuildClockwork(b); break;
                case ArenaMapId.IceChasm: BuildIceChasm(b); break;
                case ArenaMapId.Colosseum: BuildColosseum(b); break;
                case ArenaMapId.BunkerPit: BuildBunkerPit(b); break;
                case ArenaMapId.BounceHouse: BuildBounceHouse(b); break;
                case ArenaMapId.RailCorridor: BuildRailCorridor(b); break;
                case ArenaMapId.PendulumBay: BuildPendulumBay(b); break;
                case ArenaMapId.ShatteredDeck: BuildShatteredDeck(b); break;
            }
        }

        internal static void BuildWalledEnclosure(ArenaMapBuilder b, float width, float length, float wallH, Color fog, Color floorTint, Color accentTint, Color rampGlow)
        {
            b.ConfigureAtmosphere(fog, 34f, 125f);
            b.CreateMaterials(floorTint, accentTint, rampGlow);
            b.CreateBox("Floor", new Vector3(0f, -0.5f, 0f), new Vector3(width, 1f, length), b._floorMat, new Vector2(width * 0.25f, length * 0.25f));
            b.CreateBox("Wall_N", new Vector3(0f, wallH * 0.5f, length * 0.5f + 0.5f), new Vector3(width + 2f, wallH, 1f), b._wallMat, new Vector2(14f, 4f));
            b.CreateBox("Wall_S", new Vector3(0f, wallH * 0.5f, -length * 0.5f - 0.5f), new Vector3(width + 2f, wallH, 1f), b._wallMat, new Vector2(14f, 4f));
            b.CreateBox("Wall_E", new Vector3(width * 0.5f + 0.5f, wallH * 0.5f, 0f), new Vector3(1f, wallH, length + 2f), b._wallMat, new Vector2(14f, 4f));
            b.CreateBox("Wall_W", new Vector3(-width * 0.5f - 0.5f, wallH * 0.5f, 0f), new Vector3(1f, wallH, length + 2f), b._wallMat, new Vector2(14f, 4f));
        }

        internal static void AddStandardArenaPickups(ArenaMapBuilder b, Vector3 railPos, float spreadX, float spreadZ, float yBase, MeleeType melee)
        {
            b.CreatePickup("P_Rail", railPos, PickupType.Weapon, WeaponSlot.Railgun);
            b.CreatePickup("P_Rocket_W", new Vector3(-spreadX, yBase, 0f), PickupType.Weapon, WeaponSlot.RocketLauncher);
            b.CreatePickup("P_Rocket_E", new Vector3(spreadX, yBase, 0f), PickupType.Weapon, WeaponSlot.RocketLauncher);
            b.CreatePickup("P_Shot_S", new Vector3(-spreadX * 0.55f, yBase, -spreadZ * 0.6f), PickupType.Weapon, WeaponSlot.Shotgun);
            b.CreatePickup("P_Shot_N", new Vector3(spreadX * 0.55f, yBase, spreadZ * 0.6f), PickupType.Weapon, WeaponSlot.Shotgun);
            b.CreatePickup("P_SMG_NW", new Vector3(-spreadX * 0.55f, yBase, spreadZ * 0.6f), PickupType.Weapon, WeaponSlot.SMG);
            b.CreatePickup("P_SMG_SE", new Vector3(spreadX * 0.55f, yBase, -spreadZ * 0.6f), PickupType.Weapon, WeaponSlot.SMG);
            b.CreateMeleePickup("P_Melee", new Vector3(0f, yBase, 0f), melee);
            b.CreatePickup("P_Light_C", new Vector3(0f, yBase, -spreadZ * 0.22f), PickupType.Weapon, WeaponSlot.LightningGun);
            b.CreatePickup("P_Gren_S", new Vector3(0f, yBase, -spreadZ * 0.45f), PickupType.Grenade, WeaponSlot.Pistol, 2);
            b.CreatePickup("P_Gren_N", new Vector3(0f, yBase, spreadZ * 0.45f), PickupType.Grenade, WeaponSlot.Pistol, 2);
            b.CreatePickup("P_Imp_W", new Vector3(-spreadX * 0.72f, yBase, -spreadZ * 0.25f), PickupType.ConcussionGrenade, WeaponSlot.Pistol, 1);
            b.CreatePickup("P_Mine_E", new Vector3(spreadX * 0.72f, yBase, spreadZ * 0.25f), PickupType.Tripmine, WeaponSlot.Pistol, 1);
            b.CreatePickup("P_Ammo_W", new Vector3(-spreadX * 0.4f, yBase, 0f), PickupType.Ammo, WeaponSlot.Pistol, 1);
            b.CreatePickup("P_Ammo_E", new Vector3(spreadX * 0.4f, yBase, 0f), PickupType.Ammo, WeaponSlot.Pistol, 1);
            b.CreatePickup("P_HP_S", new Vector3(0f, yBase, -spreadZ * 0.85f), PickupType.Health, WeaponSlot.Pistol, 25);
            b.CreatePickup("P_HP_N", new Vector3(0f, yBase, spreadZ * 0.85f), PickupType.Health, WeaponSlot.Pistol, 25);
            b.CreatePickup("P_Disc_N", new Vector3(0f, yBase, spreadZ * 0.22f), PickupType.Weapon, WeaponSlot.DiscLauncher);
            b.CreatePickup("P_Quad_E", new Vector3(spreadX * 0.65f, yBase, -spreadZ * 0.12f), PickupType.QuadDamage, WeaponSlot.Pistol, 1);
            b.CreatePickup("P_Mega_W", new Vector3(-spreadX * 0.65f, yBase, spreadZ * 0.12f), PickupType.MegaArmor, WeaponSlot.Pistol, 100);
            b.CreatePickup("P_Vortex_S", new Vector3(-spreadX * 0.35f, yBase, -spreadZ * 0.45f), PickupType.VortexGrenade, WeaponSlot.Pistol, 1);
        }

        internal static void AddHazardPlane(ArenaMapBuilder b, float y, float size, Color? visualColor, string hazardName, string cause)
        {
            GameObject hz = new GameObject("HazardPlane");
            hz.transform.SetParent(b.transform, false);
            hz.transform.position = new Vector3(0f, y, 0f);
            BoxCollider bc = hz.AddComponent<BoxCollider>();
            bc.isTrigger = true;
            bc.size = new Vector3(size, 2.2f, size);
            VoidHazard vh = hz.AddComponent<VoidHazard>();
            vh.hazardName = hazardName;
            vh.causeText = cause;

            if (visualColor.HasValue)
            {
                Material mat = ProceduralTextures.CreateRetroMaterial(
                    visualColor.Value, ProceduralTextures.SolidWhite, Vector2.one, visualColor.Value * 0.85f, 0f);
                b.CreateBoxChild(hz.transform, "Visual", Vector3.zero, new Vector3(size, 0.2f, size), mat);
            }
        }

        private static void BuildNeonPyramid(ArenaMapBuilder b)
        {
            BuildWalledEnclosure(b, 64f, 64f, 18f, new Color(0.07f, 0.04f, 0.12f), new Color(0.84f, 0.80f, 0.96f), new Color(0.45f, 0.22f, 0.65f), new Color(0.18f, 0.05f, 0.25f));
            b.CreateBox("Zig_Tier1", new Vector3(0f, 0.9f, 0f), new Vector3(26f, 1.8f, 26f), b._accentMat, new Vector2(6f, 6f));
            b.CreateBox("Zig_Tier2", new Vector3(0f, 2.7f, 0f), new Vector3(16f, 1.8f, 16f), b._wallMat, new Vector2(4f, 4f));
            b.CreateBox("Zig_Peak", new Vector3(0f, 4.5f, 0f), new Vector3(7f, 1.8f, 7f), b._accentMat, new Vector2(2f, 2f));
            b.CreateWedge("Zig_RampS", new Vector3(0f, 0f, -15.5f), new Vector3(6f, 1.8f, 5f), 0f, b._rampMat);
            b.CreateWedge("Zig_RampN", new Vector3(0f, 0f, 15.5f), new Vector3(6f, 1.8f, 5f), 180f, b._rampMat);
            b.CreateJumpPad("PyrPad_SW", new Vector3(-20f, 0.1f, -20f), new Vector3(6f, 18f, 6f));
            b.CreateJumpPad("PyrPad_NE", new Vector3(20f, 0.1f, 20f), new Vector3(-6f, 18f, -6f));
            b.CreateJumpPad("PyrPad_NW", new Vector3(-20f, 0.1f, 20f), new Vector3(6f, 18f, -6f));
            b.CreateJumpPad("PyrPad_SE", new Vector3(20f, 0.1f, -20f), new Vector3(-6f, 18f, 6f));
            AddStandardArenaPickups(b, new Vector3(0f, 6.4f, 0f), 22f, 22f, 1.0f, MeleeType.Katana);
            b.spawnA = b.CreateSpawnPoint("Spawn_A", new Vector3(0f, 0.1f, -27f), 0f);
            b.spawnB = b.CreateSpawnPoint("Spawn_B", new Vector3(0f, 0.1f, 27f), 180f);
        }

        private static void BuildLavaFoundry(ArenaMapBuilder b)
        {
            b.environmentTag = "MOLTEN LAVA PIT";
            b.ConfigureAtmosphere(new Color(0.14f, 0.05f, 0.03f), 32f, 120f);
            b.CreateMaterials(new Color(0.82f, 0.78f, 0.76f), new Color(0.45f, 0.24f, 0.18f), new Color(0.35f, 0.08f, 0.02f));
            AddHazardPlane(b, -1.2f, 95f, new Color(1f, 0.34f, 0.05f), "MOLTEN LAVA", "LAVA PIT");

            // Elevated steel docks & crossing catwalks over lava
            b.CreateBox("Deck_S", new Vector3(0f, 0f, -22f), new Vector3(22f, 1f, 12f), b._floorMat, new Vector2(6f, 3f));
            b.CreateBox("Deck_N", new Vector3(0f, 0f, 22f), new Vector3(22f, 1f, 12f), b._floorMat, new Vector2(6f, 3f));
            b.CreateBox("Deck_Center", new Vector3(0f, 1.4f, 0f), new Vector3(14f, 1f, 14f), b._accentMat, new Vector2(4f, 4f));
            b.CreateBox("Catwalk_CenterS", new Vector3(0f, 0.7f, -11.5f), new Vector3(5f, 0.8f, 10f), b._wallMat, new Vector2(2f, 3f));
            b.CreateBox("Catwalk_CenterN", new Vector3(0f, 0.7f, 11.5f), new Vector3(5f, 0.8f, 10f), b._wallMat, new Vector2(2f, 3f));
            b.CreateBox("CrossWalk_S", new Vector3(0f, 1.2f, -10f), new Vector3(32f, 0.8f, 4.5f), b._wallMat, new Vector2(8f, 2f));
            b.CreateBox("CrossWalk_N", new Vector3(0f, 1.2f, 10f), new Vector3(32f, 0.8f, 4.5f), b._wallMat, new Vector2(8f, 2f));
            b.CreateBox("SideBridge_W", new Vector3(-16f, 1.8f, 0f), new Vector3(6f, 0.8f, 34f), b._accentMat, new Vector2(2f, 8f));
            b.CreateBox("SideBridge_E", new Vector3(16f, 1.8f, 0f), new Vector3(6f, 0.8f, 34f), b._accentMat, new Vector2(2f, 8f));
            b.CreateDestructibleBridge("LavaGlass_W", new Vector3(-10f, 1.4f, 0f), new Vector3(6f, 0.45f, 4.5f));
            b.CreateDestructibleBridge("LavaGlass_E", new Vector3(10f, 1.4f, 0f), new Vector3(6f, 0.45f, 4.5f));
            b.CreateWedge("LavaRamp_SW", new Vector3(-16f, 0.5f, -19.5f), new Vector3(4.5f, 1.3f, 5f), 0f, b._rampMat);
            b.CreateWedge("LavaRamp_NE", new Vector3(16f, 0.5f, 19.5f), new Vector3(4.5f, 1.3f, 5f), 180f, b._rampMat);
            b.CreateJumpPad("LavaPad_SW", new Vector3(-8f, 0.6f, -20f), new Vector3(-5f, 16f, 11f));
            b.CreateJumpPad("LavaPad_NE", new Vector3(8f, 0.6f, 20f), new Vector3(5f, 16f, -11f));
            b.CreateTeleporterPair("LavaPortal", new Vector3(-16f, 2.2f, -14f), 0f, new Vector3(16f, 2.2f, 14f), 180f, new Color(1f, 0.45f, 0.1f));

            // Grounded pickups cleanly seated on solid decks/catwalks (zero hovering over lava)
            b.CreatePickup("P_Rail", new Vector3(0f, 3.0f, 0f), PickupType.Weapon, WeaponSlot.Railgun);
            b.CreateMeleePickup("P_Melee", new Vector3(0f, 3.0f, -3.5f), MeleeType.Hammer);
            b.CreatePickup("P_Disc_N", new Vector3(0f, 3.0f, 3.5f), PickupType.Weapon, WeaponSlot.DiscLauncher);
            b.CreatePickup("P_Light_C", new Vector3(3.8f, 3.0f, 0f), PickupType.Weapon, WeaponSlot.LightningGun);
            b.CreatePickup("P_Rocket_W", new Vector3(-16f, 3.1f, 0f), PickupType.Weapon, WeaponSlot.RocketLauncher);
            b.CreatePickup("P_Rocket_E", new Vector3(16f, 3.1f, 0f), PickupType.Weapon, WeaponSlot.RocketLauncher);
            b.CreatePickup("P_Shot_S", new Vector3(-8f, 2.5f, -10f), PickupType.Weapon, WeaponSlot.Shotgun);
            b.CreatePickup("P_Shot_N", new Vector3(8f, 2.5f, 10f), PickupType.Weapon, WeaponSlot.Shotgun);
            b.CreatePickup("P_SMG_NW", new Vector3(-8f, 2.5f, 10f), PickupType.Weapon, WeaponSlot.SMG);
            b.CreatePickup("P_SMG_SE", new Vector3(8f, 2.5f, -10f), PickupType.Weapon, WeaponSlot.SMG);
            b.CreatePickup("P_Quad_E", new Vector3(16f, 3.1f, -9f), PickupType.QuadDamage, WeaponSlot.Pistol, 1);
            b.CreatePickup("P_Mega_W", new Vector3(-16f, 3.1f, 9f), PickupType.MegaArmor, WeaponSlot.Pistol, 100);
            b.CreatePickup("P_Ammo_W", new Vector3(-4.5f, 3.0f, 0f), PickupType.Ammo, WeaponSlot.Pistol, 1);
            b.CreatePickup("P_Ammo_E", new Vector3(0f, 2.5f, -10f), PickupType.Ammo, WeaponSlot.Pistol, 1);
            b.CreatePickup("P_HP_S", new Vector3(0f, 1.5f, -18f), PickupType.Health, WeaponSlot.Pistol, 25);
            b.CreatePickup("P_HP_N", new Vector3(0f, 1.5f, 18f), PickupType.Health, WeaponSlot.Pistol, 25);
            b.CreatePickup("P_Gren_S", new Vector3(-16f, 3.1f, 5f), PickupType.Grenade, WeaponSlot.Pistol, 2);
            b.CreatePickup("P_Vortex_N", new Vector3(16f, 3.1f, -5f), PickupType.VortexGrenade, WeaponSlot.Pistol, 1);
            b.CreatePickup("P_Imp_W", new Vector3(-12f, 2.5f, -10f), PickupType.ConcussionGrenade, WeaponSlot.Pistol, 1);
            b.CreatePickup("P_Mine_E", new Vector3(12f, 2.5f, 10f), PickupType.Tripmine, WeaponSlot.Pistol, 1);

            b.spawnA = b.CreateSpawnPoint("Spawn_A", new Vector3(0f, 0.6f, -25f), 0f);
            b.spawnB = b.CreateSpawnPoint("Spawn_B", new Vector3(0f, 0.6f, 25f), 180f);
        }

        private static void BuildZeroGOrbital(ArenaMapBuilder b)
        {
            b.gravityScale = 0.58f;
            b.environmentTag = "LOW GRAVITY (0.58x)";
            BuildWalledEnclosure(b, 66f, 60f, 24f, new Color(0.03f, 0.05f, 0.10f), new Color(0.84f, 0.90f, 0.98f), new Color(0.24f, 0.38f, 0.56f), new Color(0.05f, 0.16f, 0.25f));
            b.CreateBox("OrbPod_Center", new Vector3(0f, 7.5f, 0f), new Vector3(14f, 0.8f, 14f), b._accentMat, new Vector2(3f, 3f));
            b.CreateBox("OrbPod_W", new Vector3(-19f, 4.5f, 0f), new Vector3(10f, 0.8f, 14f), b._accentMat, new Vector2(2f, 3f));
            b.CreateBox("OrbPod_E", new Vector3(19f, 4.5f, 0f), new Vector3(10f, 0.8f, 14f), b._accentMat, new Vector2(2f, 3f));
            b.CreateJumpPad("OrbPad_S", new Vector3(0f, 0.1f, -16f), new Vector3(0f, 15.5f, 6f));
            b.CreateJumpPad("OrbPad_N", new Vector3(0f, 0.1f, 16f), new Vector3(0f, 15.5f, -6f));
            b.CreateJumpPad("OrbPad_W", new Vector3(-19f, 0.1f, -18f), new Vector3(0f, 14f, 8f));
            b.CreateJumpPad("OrbPad_E", new Vector3(19f, 0.1f, 18f), new Vector3(0f, 14f, -8f));
            b.CreateUpdraftVent("OrbVent_W", new Vector3(-10f, 5.5f, 0f), 3.2f, 11f);
            b.CreateUpdraftVent("OrbVent_E", new Vector3(10f, 5.5f, 0f), 3.2f, 11f);
            b.CreateMeleePickup("Orb_Shield", new Vector3(0f, 1.1f, 0f), MeleeType.Shield);
            AddStandardArenaPickups(b, new Vector3(0f, 8.9f, 0f), 19f, 18f, 1.1f, MeleeType.Katana);
            b.spawnA = b.CreateSpawnPoint("Spawn_A", new Vector3(0f, 0.1f, -25f), 0f);
            b.spawnB = b.CreateSpawnPoint("Spawn_B", new Vector3(0f, 0.1f, 25f), 180f);
        }

        private static void BuildHyperSpeedway(ArenaMapBuilder b)
        {
            b.groundAccelScale = 1.35f;
            b.groundFrictionScale = 0.72f;
            b.environmentTag = "HYPER SPEED (1.35x ACCEL)";
            BuildWalledEnclosure(b, 76f, 60f, 16f, new Color(0.06f, 0.08f, 0.06f), new Color(0.86f, 0.96f, 0.86f), new Color(0.22f, 0.48f, 0.28f), new Color(0.06f, 0.24f, 0.10f));
            b.CreateBox("Track_InnerWall", new Vector3(0f, 2.2f, 0f), new Vector3(20f, 4.4f, 14f), b._wallMat, new Vector2(5f, 4f));
            b.CreateWedge("Track_RampS", new Vector3(0f, 0f, -10.5f), new Vector3(6f, 4.4f, 7f), 0f, b._rampMat);
            b.CreateWedge("Track_RampN", new Vector3(0f, 0f, 10.5f), new Vector3(6f, 4.4f, 7f), 180f, b._rampMat);
            b.CreateSurfRamp("Track_BankW", new Vector3(-31f, 0f, 0f), 8f, 6.2f, 44f, true);
            b.CreateSurfRamp("Track_BankE", new Vector3(31f, 0f, 0f), 8f, 6.2f, 44f, false);
            b.CreateJumpPad("TrackBoost_SW", new Vector3(-20f, 0.1f, -20f), new Vector3(0f, 11f, 22f));
            b.CreateJumpPad("TrackBoost_NE", new Vector3(20f, 0.1f, 20f), new Vector3(0f, 11f, -22f));

            b.CreatePickup("P_Rail", new Vector3(0f, 5.4f, 0f), PickupType.Weapon, WeaponSlot.Railgun);
            b.CreateMeleePickup("P_Melee", new Vector3(-5f, 5.4f, 0f), MeleeType.Katana);
            b.CreatePickup("P_Quad_E", new Vector3(5f, 5.4f, 0f), PickupType.QuadDamage, WeaponSlot.Pistol, 1);
            b.CreatePickup("P_Mega_W", new Vector3(0f, 5.4f, -4f), PickupType.MegaArmor, WeaponSlot.Pistol, 100);
            b.CreatePickup("P_Rocket_W", new Vector3(-18f, 1.0f, 0f), PickupType.Weapon, WeaponSlot.RocketLauncher);
            b.CreatePickup("P_Rocket_E", new Vector3(18f, 1.0f, 0f), PickupType.Weapon, WeaponSlot.RocketLauncher);
            b.CreatePickup("P_Shot_S", new Vector3(-14f, 1.0f, -16f), PickupType.Weapon, WeaponSlot.Shotgun);
            b.CreatePickup("P_Shot_N", new Vector3(14f, 1.0f, 16f), PickupType.Weapon, WeaponSlot.Shotgun);
            b.CreatePickup("P_SMG_NW", new Vector3(-14f, 1.0f, 16f), PickupType.Weapon, WeaponSlot.SMG);
            b.CreatePickup("P_SMG_SE", new Vector3(14f, 1.0f, -16f), PickupType.Weapon, WeaponSlot.SMG);
            b.CreatePickup("P_Light_C", new Vector3(-15f, 1.0f, 6f), PickupType.Weapon, WeaponSlot.LightningGun);
            b.CreatePickup("P_Disc_N", new Vector3(15f, 1.0f, -6f), PickupType.Weapon, WeaponSlot.DiscLauncher);
            b.CreatePickup("P_Ammo_W", new Vector3(-15f, 1.0f, -6f), PickupType.Ammo, WeaponSlot.Pistol, 1);
            b.CreatePickup("P_Ammo_E", new Vector3(15f, 1.0f, 6f), PickupType.Ammo, WeaponSlot.Pistol, 1);
            b.CreatePickup("P_HP_S", new Vector3(0f, 1.0f, -18f), PickupType.Health, WeaponSlot.Pistol, 25);
            b.CreatePickup("P_HP_N", new Vector3(0f, 1.0f, 18f), PickupType.Health, WeaponSlot.Pistol, 25);
            b.CreatePickup("P_Gren_S", new Vector3(-6f, 1.0f, -16f), PickupType.Grenade, WeaponSlot.Pistol, 2);
            b.CreatePickup("P_Vortex_N", new Vector3(6f, 1.0f, 16f), PickupType.VortexGrenade, WeaponSlot.Pistol, 1);
            b.spawnA = b.CreateSpawnPoint("Spawn_A", new Vector3(0f, 0.1f, -24f), 0f);
            b.spawnB = b.CreateSpawnPoint("Spawn_B", new Vector3(0f, 0.1f, 24f), 180f);
        }

        private static void BuildTwinFortress(ArenaMapBuilder b)
        {
            BuildWalledEnclosure(b, 60f, 70f, 18f, new Color(0.08f, 0.07f, 0.10f), new Color(0.88f, 0.86f, 0.92f), new Color(0.42f, 0.34f, 0.48f), new Color(0.12f, 0.08f, 0.18f));
            b.CreateBox("Castle_S_Top", new Vector3(0f, 4.2f, -22f), new Vector3(22f, 0.8f, 12f), b._accentMat, new Vector2(5f, 3f));
            b.CreateBox("Castle_N_Top", new Vector3(0f, 4.2f, 22f), new Vector3(22f, 0.8f, 12f), b._accentMat, new Vector2(5f, 3f));
            b.CreateBox("Castle_SPilL", new Vector3(-9f, 2.1f, -26f), new Vector3(2.2f, 4.2f, 2.2f), b._wallMat, Vector2.one);
            b.CreateBox("Castle_SPilR", new Vector3(9f, 2.1f, -26f), new Vector3(2.2f, 4.2f, 2.2f), b._wallMat, Vector2.one);
            b.CreateBox("Castle_NPilL", new Vector3(-9f, 2.1f, 26f), new Vector3(2.2f, 4.2f, 2.2f), b._wallMat, Vector2.one);
            b.CreateBox("Castle_NPilR", new Vector3(9f, 2.1f, 26f), new Vector3(2.2f, 4.2f, 2.2f), b._wallMat, Vector2.one);
            b.CreateBox("Castle_Bridge", new Vector3(0f, 4.2f, 0f), new Vector3(6f, 0.8f, 32f), b._wallMat, new Vector2(2f, 8f));
            b.CreateWedge("Castle_RampS", new Vector3(-9f, 0f, -12.5f), new Vector3(5f, 4.2f, 7f), 180f, b._rampMat);
            b.CreateWedge("Castle_RampN", new Vector3(9f, 0f, 12.5f), new Vector3(5f, 4.2f, 7f), 0f, b._rampMat);
            b.CreateJumpPad("FortPad_S", new Vector3(11f, 0.1f, -14f), new Vector3(-2f, 16f, -6f));
            b.CreateJumpPad("FortPad_N", new Vector3(-11f, 0.1f, 14f), new Vector3(2f, 16f, 6f));
            AddStandardArenaPickups(b, new Vector3(0f, 5.6f, 0f), 18f, 22f, 1.0f, MeleeType.Hammer);
            b.spawnA = b.CreateSpawnPoint("Spawn_A", new Vector3(0f, 0.1f, -30f), 0f);
            b.spawnB = b.CreateSpawnPoint("Spawn_B", new Vector3(0f, 0.1f, 30f), 180f);
        }

        private static void BuildLaserGrid(ArenaMapBuilder b)
        {
            BuildWalledEnclosure(b, 54f, 54f, 15f, new Color(0.05f, 0.08f, 0.10f), new Color(0.84f, 0.90f, 0.94f), new Color(0.24f, 0.42f, 0.50f), new Color(0.06f, 0.18f, 0.22f));
            for (int x = -14; x <= 14; x += 14)
            {
                for (int z = -14; z <= 14; z += 14)
                {
                    if (x == 0 && z == 0) continue;
                    b.CreateBox($"Pillar_{x}_{z}", new Vector3(x, 2.5f, z), new Vector3(3.2f, 5f, 3.2f), b._wallMat, Vector2.one);
                }
            }
            b.CreateBox("MazeRoof_C", new Vector3(0f, 5.2f, 0f), new Vector3(12f, 0.7f, 12f), b._accentMat, new Vector2(3f, 3f));
            b.CreateLaserGateWithSwitches("MazeGate_C", new Vector3(0f, 2.5f, 0f), new Vector3(12f, 4.8f, 0.8f), 0f, new Vector3(-6f, 1.6f, -10f), new Vector3(6f, 1.6f, 10f));
            b.CreateMeleePickup("Maze_Shield", new Vector3(0f, 1.0f, 6.5f), MeleeType.Shield);
            b.CreateMeleePickup("Maze_Katana", new Vector3(0f, 1.0f, -6.5f), MeleeType.Katana);
            b.CreateJumpPad("MazePad_W", new Vector3(-8f, 0.1f, 0f), new Vector3(5f, 17f, 0f));
            b.CreateJumpPad("MazePad_E", new Vector3(8f, 0.1f, 0f), new Vector3(-5f, 17f, 0f));
            b.CreatePickup("P_Rail", new Vector3(0f, 6.5f, 0f), PickupType.Weapon, WeaponSlot.Railgun);
            b.CreatePickup("P_Rocket_W", new Vector3(-18f, 1.0f, 0f), PickupType.Weapon, WeaponSlot.RocketLauncher);
            b.CreatePickup("P_Rocket_E", new Vector3(18f, 1.0f, 0f), PickupType.Weapon, WeaponSlot.RocketLauncher);
            b.CreatePickup("P_Shot_S", new Vector3(-10f, 1.0f, -11f), PickupType.Weapon, WeaponSlot.Shotgun);
            b.CreatePickup("P_Shot_N", new Vector3(10f, 1.0f, 11f), PickupType.Weapon, WeaponSlot.Shotgun);
            b.CreatePickup("P_SMG_NW", new Vector3(-10f, 1.0f, 11f), PickupType.Weapon, WeaponSlot.SMG);
            b.CreatePickup("P_SMG_SE", new Vector3(10f, 1.0f, -11f), PickupType.Weapon, WeaponSlot.SMG);
            b.CreatePickup("P_Light_C", new Vector3(-3.5f, 6.5f, 0f), PickupType.Weapon, WeaponSlot.LightningGun);
            b.CreatePickup("P_Disc_N", new Vector3(3.5f, 6.5f, 0f), PickupType.Weapon, WeaponSlot.DiscLauncher);
            b.CreatePickup("P_Quad_E", new Vector3(14f, 1.0f, -4f), PickupType.QuadDamage, WeaponSlot.Pistol, 1);
            b.CreatePickup("P_Mega_W", new Vector3(-14f, 1.0f, 4f), PickupType.MegaArmor, WeaponSlot.Pistol, 100);
            b.CreatePickup("P_HP_S", new Vector3(0f, 1.0f, -15f), PickupType.Health, WeaponSlot.Pistol, 25);
            b.CreatePickup("P_HP_N", new Vector3(0f, 1.0f, 15f), PickupType.Health, WeaponSlot.Pistol, 25);
            b.CreatePickup("P_Ammo_W", new Vector3(-18f, 1.0f, 7f), PickupType.Ammo, WeaponSlot.Pistol, 1);
            b.CreatePickup("P_Ammo_E", new Vector3(18f, 1.0f, -7f), PickupType.Ammo, WeaponSlot.Pistol, 1);
            b.spawnA = b.CreateSpawnPoint("Spawn_A", new Vector3(0f, 0.1f, -22f), 0f);
            b.spawnB = b.CreateSpawnPoint("Spawn_B", new Vector3(0f, 0.1f, 22f), 180f);
        }

        private static void BuildVoidRings(ArenaMapBuilder b)
        {
            b.gravityScale = 0.88f;
            b.environmentTag = "VOID ISLANDS (0.88x GRAV)";
            b.ConfigureAtmosphere(new Color(0.04f, 0.04f, 0.10f), 34f, 130f);
            b.CreateMaterials(new Color(0.85f, 0.88f, 1f), new Color(0.30f, 0.34f, 0.62f), new Color(0.10f, 0.12f, 0.28f));
            AddHazardPlane(b, -10f, 160f, null, "THE VOID", "VOID FALL");

            b.CreateBox("Ring_S", new Vector3(0f, -0.5f, -24f), new Vector3(16f, 1f, 12f), b._floorMat, new Vector2(4f, 3f));
            b.CreateBox("Ring_N", new Vector3(0f, -0.5f, 24f), new Vector3(16f, 1f, 12f), b._floorMat, new Vector2(4f, 3f));
            b.CreateBox("Ring_W", new Vector3(-18f, 1.2f, 0f), new Vector3(12f, 1f, 16f), b._accentMat, new Vector2(3f, 4f));
            b.CreateBox("Ring_E", new Vector3(18f, 1.2f, 0f), new Vector3(12f, 1f, 16f), b._accentMat, new Vector2(3f, 4f));
            b.CreateBox("Ring_Center", new Vector3(0f, 2.4f, 0f), new Vector3(12f, 1f, 12f), b._floorMat, new Vector2(3f, 3f));
            b.CreateBox("Ring_CrossW", new Vector3(-9f, 1.8f, 0f), new Vector3(8f, 0.7f, 4.5f), b._wallMat, new Vector2(2f, 1f));
            b.CreateBox("Ring_CrossE", new Vector3(9f, 1.8f, 0f), new Vector3(8f, 0.7f, 4.5f), b._wallMat, new Vector2(2f, 1f));
            b.CreateDestructibleBridge("VR_GlassS", new Vector3(0f, 0.8f, -12f), new Vector3(5f, 0.45f, 10f));
            b.CreateDestructibleBridge("VR_GlassN", new Vector3(0f, 0.8f, 12f), new Vector3(5f, 0.45f, 10f));
            b.CreateTeleporterPair("VR_Portal", new Vector3(-18f, 1.7f, 9f), 90f, new Vector3(18f, 1.7f, -9f), -90f, new Color(0.85f, 0.35f, 1f));
            b.CreateJumpPad("VR_Pad_S", new Vector3(0f, 0.1f, -19.5f), new Vector3(0f, 15.5f, 12f));
            b.CreateJumpPad("VR_Pad_N", new Vector3(0f, 0.1f, 19.5f), new Vector3(0f, 15.5f, -12f));
            b.CreateJumpPad("VR_Pad_W", new Vector3(-14f, 1.8f, 0f), new Vector3(10f, 14f, 0f));
            b.CreateJumpPad("VR_Pad_E", new Vector3(14f, 1.8f, 0f), new Vector3(-10f, 14f, 0f));
            b.CreatePickup("VR_Rail", new Vector3(0f, 3.8f, 0f), PickupType.Weapon, WeaponSlot.Railgun);
            b.CreatePickup("VR_RockW", new Vector3(-18f, 2.6f, 0f), PickupType.Weapon, WeaponSlot.RocketLauncher);
            b.CreatePickup("VR_RockE", new Vector3(18f, 2.6f, 0f), PickupType.Weapon, WeaponSlot.RocketLauncher);
            b.CreatePickup("VR_ShotW", new Vector3(-18f, 2.6f, -5.5f), PickupType.Weapon, WeaponSlot.Shotgun);
            b.CreatePickup("VR_ShotE", new Vector3(18f, 2.6f, 5.5f), PickupType.Weapon, WeaponSlot.Shotgun);
            b.CreatePickup("VR_SmgW", new Vector3(-18f, 2.6f, 5.5f), PickupType.Weapon, WeaponSlot.SMG);
            b.CreatePickup("VR_SmgE", new Vector3(18f, 2.6f, -5.5f), PickupType.Weapon, WeaponSlot.SMG);
            b.CreateMeleePickup("VR_Katana", new Vector3(0f, 3.8f, -3.5f), MeleeType.Katana);
            b.CreatePickup("VR_AmmoS", new Vector3(0f, 1.0f, -22f), PickupType.Ammo, WeaponSlot.Pistol, 1);
            b.CreatePickup("VR_AmmoN", new Vector3(0f, 1.0f, 22f), PickupType.Ammo, WeaponSlot.Pistol, 1);
            b.CreatePickup("VR_Disc", new Vector3(0f, 3.8f, 3.5f), PickupType.Weapon, WeaponSlot.DiscLauncher);
            b.CreatePickup("VR_Quad", new Vector3(-18f, 2.6f, 8.5f), PickupType.QuadDamage, WeaponSlot.Pistol, 1);
            b.CreatePickup("VR_Mega", new Vector3(18f, 2.6f, -8.5f), PickupType.MegaArmor, WeaponSlot.Pistol, 100);
            b.CreatePickup("VR_Vortex", new Vector3(0f, 1.0f, -18f), PickupType.VortexGrenade, WeaponSlot.Pistol, 1);
            b.spawnA = b.CreateSpawnPoint("Spawn_A", new Vector3(0f, 0.1f, -26f), 0f);
            b.spawnB = b.CreateSpawnPoint("Spawn_B", new Vector3(0f, 0.1f, 26f), 180f);
        }

        private static void BuildClockwork(ArenaMapBuilder b)
        {
            b.environmentTag = "ROTATING TURNTABLES";
            BuildWalledEnclosure(b, 68f, 60f, 16f, new Color(0.08f, 0.06f, 0.05f), new Color(0.90f, 0.86f, 0.80f), new Color(0.52f, 0.40f, 0.24f), new Color(0.22f, 0.14f, 0.04f));
            GameObject gearC = b.CreateBox("Gear_Center", new Vector3(0f, 1.4f, 0f), new Vector3(16f, 0.8f, 16f), b._accentMat, new Vector2(4f, 4f));
            gearC.AddComponent<MovingPlatform>().rotateSpeedY = 26f;
            GameObject gearW = b.CreateBox("Gear_W", new Vector3(-18f, 2.2f, 0f), new Vector3(12f, 0.8f, 12f), b._accentMat, new Vector2(3f, 3f));
            gearW.AddComponent<MovingPlatform>().rotateSpeedY = -36f;
            GameObject gearE = b.CreateBox("Gear_E", new Vector3(18f, 2.2f, 0f), new Vector3(12f, 0.8f, 12f), b._accentMat, new Vector2(3f, 3f));
            gearE.AddComponent<MovingPlatform>().rotateSpeedY = -36f;

            b.CreateJumpPad("CW_Pad_S", new Vector3(0f, 0.1f, -15f), new Vector3(0f, 15f, 8f));
            b.CreateJumpPad("CW_Pad_N", new Vector3(0f, 0.1f, 15f), new Vector3(0f, 15f, -8f));
            b.CreatePickup("P_Rail", new Vector3(0f, 1.25f, 0f), PickupType.Weapon, WeaponSlot.Railgun, 1, gearC.transform);
            b.CreatePickup("P_Rocket_W", new Vector3(0f, 1.25f, 0f), PickupType.Weapon, WeaponSlot.RocketLauncher, 1, gearW.transform);
            b.CreatePickup("P_Rocket_E", new Vector3(0f, 1.25f, 0f), PickupType.Weapon, WeaponSlot.RocketLauncher, 1, gearE.transform);
            b.CreateMeleePickup("P_Melee", new Vector3(0f, 2.7f, -4f), MeleeType.Hammer);
            b.CreatePickup("P_Shot_S", new Vector3(-11f, 1.0f, -15f), PickupType.Weapon, WeaponSlot.Shotgun);
            b.CreatePickup("P_Shot_N", new Vector3(11f, 1.0f, 15f), PickupType.Weapon, WeaponSlot.Shotgun);
            b.CreatePickup("P_SMG_NW", new Vector3(-11f, 1.0f, 15f), PickupType.Weapon, WeaponSlot.SMG);
            b.CreatePickup("P_SMG_SE", new Vector3(11f, 1.0f, -15f), PickupType.Weapon, WeaponSlot.SMG);
            b.CreatePickup("P_Light_C", new Vector3(-26f, 1.0f, 0f), PickupType.Weapon, WeaponSlot.LightningGun);
            b.CreatePickup("P_Disc_N", new Vector3(26f, 1.0f, 0f), PickupType.Weapon, WeaponSlot.DiscLauncher);
            b.CreatePickup("P_Quad_E", new Vector3(0f, 2.7f, 4f), PickupType.QuadDamage, WeaponSlot.Pistol, 1);
            b.CreatePickup("P_Mega_W", new Vector3(-26f, 1.0f, -12f), PickupType.MegaArmor, WeaponSlot.Pistol, 100);
            b.CreatePickup("P_HP_S", new Vector3(0f, 1.0f, -20f), PickupType.Health, WeaponSlot.Pistol, 25);
            b.CreatePickup("P_HP_N", new Vector3(0f, 1.0f, 20f), PickupType.Health, WeaponSlot.Pistol, 25);
            b.spawnA = b.CreateSpawnPoint("Spawn_A", new Vector3(0f, 0.1f, -25f), 0f);
            b.spawnB = b.CreateSpawnPoint("Spawn_B", new Vector3(0f, 0.1f, 25f), 180f);
        }

        private static void BuildIceChasm(ArenaMapBuilder b)
        {
            b.groundFrictionScale = 0.16f;
            b.groundAccelScale = 0.70f;
            b.environmentTag = "SLICK ICE + VOID CHASM";
            b.ConfigureAtmosphere(new Color(0.06f, 0.12f, 0.20f), 32f, 125f);
            b.CreateMaterials(new Color(0.76f, 0.94f, 1f), new Color(0.40f, 0.76f, 0.96f), new Color(0.08f, 0.25f, 0.36f));
            AddHazardPlane(b, -10f, 160f, null, "FROZEN ABYSS", "CHASM FALL");

            b.CreateBox("IceDeck_S", new Vector3(0f, -0.5f, -23f), new Vector3(20f, 1f, 14f), b._floorMat, new Vector2(5f, 4f));
            b.CreateBox("IceDeck_N", new Vector3(0f, -0.5f, 23f), new Vector3(20f, 1f, 14f), b._floorMat, new Vector2(5f, 4f));
            b.CreateBox("IceBridge_C", new Vector3(0f, -0.3f, 0f), new Vector3(8f, 0.8f, 32f), b._accentMat, new Vector2(2f, 8f));
            b.CreateBox("IceBridge_W", new Vector3(-14f, 1.0f, 0f), new Vector3(6f, 0.8f, 28f), b._accentMat, new Vector2(2f, 7f));
            b.CreateBox("IceBridge_E", new Vector3(14f, 1.0f, 0f), new Vector3(6f, 0.8f, 28f), b._accentMat, new Vector2(2f, 7f));
            b.CreateBox("IceCross_C", new Vector3(0f, 0.4f, 0f), new Vector3(28f, 0.8f, 5.5f), b._wallMat, new Vector2(7f, 1f));
            b.CreateBox("IceCross_S", new Vector3(0f, 0.4f, -11f), new Vector3(28f, 0.8f, 4.5f), b._wallMat, new Vector2(7f, 1f));
            b.CreateBox("IceCross_N", new Vector3(0f, 0.4f, 11f), new Vector3(28f, 0.8f, 4.5f), b._wallMat, new Vector2(7f, 1f));
            b.CreateJumpPad("IC_Pad_SW", new Vector3(-7f, 0.1f, -18f), new Vector3(-5f, 14f, 10f));
            b.CreateJumpPad("IC_Pad_NE", new Vector3(7f, 0.1f, 18f), new Vector3(5f, 14f, -10f));

            b.CreatePickup("P_Rail", new Vector3(0f, 1.8f, 0f), PickupType.Weapon, WeaponSlot.Railgun);
            b.CreateMeleePickup("P_Melee", new Vector3(0f, 1.8f, -4f), MeleeType.Katana);
            b.CreatePickup("P_Rocket_W", new Vector3(-14f, 2.4f, 0f), PickupType.Weapon, WeaponSlot.RocketLauncher);
            b.CreatePickup("P_Rocket_E", new Vector3(14f, 2.4f, 0f), PickupType.Weapon, WeaponSlot.RocketLauncher);
            b.CreatePickup("P_Shot_S", new Vector3(-7f, 1.8f, -11f), PickupType.Weapon, WeaponSlot.Shotgun);
            b.CreatePickup("P_Shot_N", new Vector3(7f, 1.8f, 11f), PickupType.Weapon, WeaponSlot.Shotgun);
            b.CreatePickup("P_SMG_NW", new Vector3(-7f, 1.8f, 11f), PickupType.Weapon, WeaponSlot.SMG);
            b.CreatePickup("P_SMG_SE", new Vector3(7f, 1.8f, -11f), PickupType.Weapon, WeaponSlot.SMG);
            b.CreatePickup("P_Quad_E", new Vector3(14f, 2.4f, -7f), PickupType.QuadDamage, WeaponSlot.Pistol, 1);
            b.CreatePickup("P_Mega_W", new Vector3(-14f, 2.4f, 7f), PickupType.MegaArmor, WeaponSlot.Pistol, 100);
            b.CreatePickup("P_HP_S", new Vector3(0f, 1.0f, -19f), PickupType.Health, WeaponSlot.Pistol, 25);
            b.CreatePickup("P_HP_N", new Vector3(0f, 1.0f, 19f), PickupType.Health, WeaponSlot.Pistol, 25);
            b.CreatePickup("P_Disc_N", new Vector3(0f, 1.8f, 4f), PickupType.Weapon, WeaponSlot.DiscLauncher);
            b.spawnA = b.CreateSpawnPoint("Spawn_A", new Vector3(0f, 0.1f, -26f), 0f);
            b.spawnB = b.CreateSpawnPoint("Spawn_B", new Vector3(0f, 0.1f, 26f), 180f);
        }

        private static void BuildColosseum(ArenaMapBuilder b)
        {
            BuildWalledEnclosure(b, 68f, 68f, 18f, new Color(0.10f, 0.08f, 0.06f), new Color(0.92f, 0.86f, 0.78f), new Color(0.56f, 0.42f, 0.28f), new Color(0.16f, 0.10f, 0.04f));
            b.CreateSurfRamp("Col_BankW", new Vector3(-28f, 0f, 0f), 8f, 6.5f, 52f, true);
            b.CreateSurfRamp("Col_BankE", new Vector3(28f, 0f, 0f), 8f, 6.5f, 52f, false);
            b.CreateBox("Col_Stage", new Vector3(0f, 0.8f, 0f), new Vector3(16f, 1.6f, 16f), b._accentMat, new Vector2(4f, 4f));
            b.CreateWallKickStrip("Col_N", new Vector3(0f, 4.5f, 33.8f), new Vector3(24f, 6.5f, 0.4f));
            b.CreateWallKickStrip("Col_S", new Vector3(0f, 4.5f, -33.8f), new Vector3(24f, 6.5f, 0.4f));
            b.CreateMeleePickup("Col_Shield", new Vector3(0f, 1.2f, -11f), MeleeType.Shield);
            b.CreateJumpPad("Col_Pad_SW", new Vector3(-16f, 0.1f, -16f), new Vector3(5f, 17f, 5f));
            b.CreateJumpPad("Col_Pad_NE", new Vector3(16f, 0.1f, 16f), new Vector3(-5f, 17f, -5f));
            b.CreateJumpPad("Col_Pad_NW", new Vector3(-16f, 0.1f, 16f), new Vector3(5f, 17f, -5f));
            b.CreateJumpPad("Col_Pad_SE", new Vector3(16f, 0.1f, -16f), new Vector3(-5f, 17f, 5f));
            AddStandardArenaPickups(b, new Vector3(0f, 2.8f, 0f), 20f, 20f, 1.0f, MeleeType.Hammer);
            b.spawnA = b.CreateSpawnPoint("Spawn_A", new Vector3(0f, 0.1f, -27f), 0f);
            b.spawnB = b.CreateSpawnPoint("Spawn_B", new Vector3(0f, 0.1f, 27f), 180f);
        }

        private static void BuildBunkerPit(ArenaMapBuilder b)
        {
            BuildWalledEnclosure(b, 62f, 62f, 16f, new Color(0.06f, 0.07f, 0.07f), new Color(0.84f, 0.88f, 0.86f), new Color(0.32f, 0.38f, 0.36f), new Color(0.06f, 0.15f, 0.12f));
            b.CreateBox("Rim_S", new Vector3(0f, 1.8f, -22f), new Vector3(60f, 3.6f, 14f), b._accentMat, new Vector2(12f, 3f));
            b.CreateBox("Rim_N", new Vector3(0f, 1.8f, 22f), new Vector3(60f, 3.6f, 14f), b._accentMat, new Vector2(12f, 3f));
            b.CreateBox("Rim_W", new Vector3(-23f, 1.8f, 0f), new Vector3(14f, 3.6f, 30f), b._accentMat, new Vector2(3f, 6f));
            b.CreateBox("Rim_E", new Vector3(23f, 1.8f, 0f), new Vector3(14f, 3.6f, 30f), b._accentMat, new Vector2(3f, 6f));
            b.CreateBox("PitPedestal", new Vector3(0f, 0.8f, 0f), new Vector3(6f, 1.6f, 6f), b._wallMat, new Vector2(2f, 2f));
            b.CreateWedge("PitRamp_SW", new Vector3(-11.5f, 0f, -11.5f), new Vector3(5f, 3.6f, 7f), 180f, b._rampMat);
            b.CreateWedge("PitRamp_NE", new Vector3(11.5f, 0f, 11.5f), new Vector3(5f, 3.6f, 7f), 0f, b._rampMat);
            b.CreateJumpPad("PitPad_S", new Vector3(0f, 0.1f, -11f), new Vector3(0f, 17.5f, -7f));
            b.CreateJumpPad("PitPad_N", new Vector3(0f, 0.1f, 11f), new Vector3(0f, 17.5f, 7f));

            // Pit center + upper rim pickups
            b.CreatePickup("P_Rail", new Vector3(0f, 2.7f, 0f), PickupType.Weapon, WeaponSlot.Railgun);
            b.CreateMeleePickup("P_Melee", new Vector3(0f, 1.0f, -5.5f), MeleeType.Hammer);
            b.CreatePickup("P_Disc_N", new Vector3(0f, 1.0f, 5.5f), PickupType.Weapon, WeaponSlot.DiscLauncher);
            b.CreatePickup("P_Light_C", new Vector3(-7.5f, 1.0f, 0f), PickupType.Weapon, WeaponSlot.LightningGun);
            b.CreatePickup("P_Quad_E", new Vector3(7.5f, 1.0f, 0f), PickupType.QuadDamage, WeaponSlot.Pistol, 1);
            b.CreatePickup("P_Rocket_W", new Vector3(-22f, 4.6f, 0f), PickupType.Weapon, WeaponSlot.RocketLauncher);
            b.CreatePickup("P_Rocket_E", new Vector3(22f, 4.6f, 0f), PickupType.Weapon, WeaponSlot.RocketLauncher);
            b.CreatePickup("P_Shot_S", new Vector3(-12f, 4.6f, -20f), PickupType.Weapon, WeaponSlot.Shotgun);
            b.CreatePickup("P_Shot_N", new Vector3(12f, 4.6f, 20f), PickupType.Weapon, WeaponSlot.Shotgun);
            b.CreatePickup("P_SMG_NW", new Vector3(-12f, 4.6f, 20f), PickupType.Weapon, WeaponSlot.SMG);
            b.CreatePickup("P_SMG_SE", new Vector3(12f, 4.6f, -20f), PickupType.Weapon, WeaponSlot.SMG);
            b.CreatePickup("P_HP_S", new Vector3(0f, 4.6f, -20f), PickupType.Health, WeaponSlot.Pistol, 25);
            b.CreatePickup("P_HP_N", new Vector3(0f, 4.6f, 20f), PickupType.Health, WeaponSlot.Pistol, 25);
            b.CreatePickup("P_Mega_W", new Vector3(-22f, 4.6f, 10f), PickupType.MegaArmor, WeaponSlot.Pistol, 100);
            b.CreatePickup("P_Ammo_E", new Vector3(22f, 4.6f, -10f), PickupType.Ammo, WeaponSlot.Pistol, 1);

            b.spawnA = b.CreateSpawnPoint("Spawn_A", new Vector3(0f, 3.8f, -25f), 0f);
            b.spawnB = b.CreateSpawnPoint("Spawn_B", new Vector3(0f, 3.8f, 25f), 180f);
        }

        private static void BuildBounceHouse(ArenaMapBuilder b)
        {
            b.environmentTag = "10X AERIAL BOUNCE PADS";
            BuildWalledEnclosure(b, 64f, 64f, 26f, new Color(0.08f, 0.05f, 0.10f), new Color(0.90f, 0.84f, 0.98f), new Color(0.55f, 0.25f, 0.50f), new Color(0.22f, 0.06f, 0.20f));
            for (int x = -18; x <= 18; x += 18)
            {
                for (int z = -18; z <= 18; z += 18)
                {
                    if (x == 0 && z == 0) continue;
                    b.CreateJumpPad($"BPad_{x}_{z}", new Vector3(x, 0.1f, z), new Vector3(-x * 0.25f, 21f, -z * 0.25f));
                }
            }
            b.CreateJumpPad("BPad_CS", new Vector3(0f, 0.1f, -7f), new Vector3(0f, 22f, 5f));
            b.CreateJumpPad("BPad_CN", new Vector3(0f, 0.1f, 7f), new Vector3(0f, 22f, -5f));
            b.CreateBox("AirPerch_C", new Vector3(0f, 8.5f, 0f), new Vector3(11f, 0.8f, 11f), b._accentMat, new Vector2(3f, 3f));
            AddStandardArenaPickups(b, new Vector3(0f, 9.8f, 0f), 22f, 23f, 1.0f, MeleeType.Katana);
            b.spawnA = b.CreateSpawnPoint("Spawn_A", new Vector3(0f, 0.1f, -27f), 0f);
            b.spawnB = b.CreateSpawnPoint("Spawn_B", new Vector3(0f, 0.1f, 27f), 180f);
        }

        private static void BuildRailCorridor(ArenaMapBuilder b)
        {
            BuildWalledEnclosure(b, 38f, 96f, 16f, new Color(0.05f, 0.07f, 0.11f), new Color(0.84f, 0.88f, 0.96f), new Color(0.26f, 0.36f, 0.54f), new Color(0.05f, 0.14f, 0.24f));
            for (int z = -28; z <= 28; z += 14)
            {
                b.CreateBox($"Corr_CoverL_{z}", new Vector3(-7f, 1.5f, z), new Vector3(3.5f, 3f, 2f), b._wallMat, Vector2.one);
                b.CreateBox($"Corr_CoverR_{z}", new Vector3(7f, 1.5f, z), new Vector3(3.5f, 3f, 2f), b._wallMat, Vector2.one);
            }
            b.CreateBox("Corr_BridgeC", new Vector3(0f, 4.2f, 0f), new Vector3(16f, 0.8f, 8f), b._accentMat, new Vector2(4f, 2f));
            b.CreateTeleporterPair("Corr_Portal", new Vector3(-13f, 0f, -36f), 0f, new Vector3(13f, 0f, 36f), 180f, new Color(0.25f, 0.9f, 1f));
            b.CreateUpdraftVent("Corr_VentC", new Vector3(0f, 4.5f, 0f), 3.4f, 9f);
            b.CreateWallKickStrip("Corr_W", new Vector3(-18.8f, 4.2f, 0f), new Vector3(0.4f, 6.5f, 30f));
            b.CreateWallKickStrip("Corr_E", new Vector3(18.8f, 4.2f, 0f), new Vector3(0.4f, 6.5f, 30f));
            b.CreateJumpPad("CorrPad_S", new Vector3(0f, 0.1f, -12f), new Vector3(0f, 17f, 6f));
            b.CreateJumpPad("CorrPad_N", new Vector3(0f, 0.1f, 12f), new Vector3(0f, 17f, -6f));
            AddStandardArenaPickups(b, new Vector3(0f, 5.6f, 0f), 13f, 32f, 1.0f, MeleeType.Katana);
            b.spawnA = b.CreateSpawnPoint("Spawn_A", new Vector3(0f, 0.1f, -42f), 0f);
            b.spawnB = b.CreateSpawnPoint("Spawn_B", new Vector3(0f, 0.1f, 42f), 180f);
        }

        private static void BuildPendulumBay(ArenaMapBuilder b)
        {
            b.gravityScale = 0.78f;
            b.environmentTag = "GLIDING ELEVATORS (0.78x GRAV)";
            BuildWalledEnclosure(b, 64f, 60f, 20f, new Color(0.06f, 0.08f, 0.10f), new Color(0.84f, 0.90f, 0.92f), new Color(0.28f, 0.44f, 0.48f), new Color(0.06f, 0.18f, 0.22f));
            GameObject p1 = b.CreateBox("Pendulum_W", new Vector3(-14f, 2.0f, 0f), new Vector3(10f, 0.8f, 10f), b._accentMat, new Vector2(3f, 3f));
            p1.AddComponent<MovingPlatform>().moveOffset = new Vector3(0f, 6f, 0f);
            b.CreatePickup("P_Rocket_W", new Vector3(0f, 1.25f, 0f), PickupType.Weapon, WeaponSlot.RocketLauncher, 1, p1.transform);
            GameObject p2 = b.CreateBox("Pendulum_E", new Vector3(14f, 8.0f, 0f), new Vector3(10f, 0.8f, 10f), b._accentMat, new Vector2(3f, 3f));
            p2.AddComponent<MovingPlatform>().moveOffset = new Vector3(0f, -6f, 0f);
            b.CreatePickup("P_Rocket_E", new Vector3(0f, 1.25f, 0f), PickupType.Weapon, WeaponSlot.RocketLauncher, 1, p2.transform);

            b.CreateJumpPad("PenPad_S", new Vector3(0f, 0.1f, -16f), new Vector3(0f, 17f, 8f));
            b.CreateJumpPad("PenPad_N", new Vector3(0f, 0.1f, 16f), new Vector3(0f, 17f, -8f));
            b.CreatePickup("P_Rail", new Vector3(0f, 1.1f, 0f), PickupType.Weapon, WeaponSlot.Railgun);
            b.CreateMeleePickup("P_Melee", new Vector3(0f, 1.1f, -4f), MeleeType.Hammer);
            b.CreatePickup("P_Disc_N", new Vector3(0f, 1.1f, 4f), PickupType.Weapon, WeaponSlot.DiscLauncher);
            b.CreatePickup("P_Shot_S", new Vector3(-24f, 1.0f, -12f), PickupType.Weapon, WeaponSlot.Shotgun);
            b.CreatePickup("P_Shot_N", new Vector3(24f, 1.0f, 12f), PickupType.Weapon, WeaponSlot.Shotgun);
            b.CreatePickup("P_SMG_NW", new Vector3(-24f, 1.0f, 12f), PickupType.Weapon, WeaponSlot.SMG);
            b.CreatePickup("P_SMG_SE", new Vector3(24f, 1.0f, -12f), PickupType.Weapon, WeaponSlot.SMG);
            b.CreatePickup("P_HP_S", new Vector3(0f, 1.0f, -21f), PickupType.Health, WeaponSlot.Pistol, 25);
            b.CreatePickup("P_HP_N", new Vector3(0f, 1.0f, 21f), PickupType.Health, WeaponSlot.Pistol, 25);
            b.CreatePickup("P_Quad_E", new Vector3(24f, 1.0f, 0f), PickupType.QuadDamage, WeaponSlot.Pistol, 1);
            b.CreatePickup("P_Mega_W", new Vector3(-24f, 1.0f, 0f), PickupType.MegaArmor, WeaponSlot.Pistol, 100);
            b.spawnA = b.CreateSpawnPoint("Spawn_A", new Vector3(0f, 0.1f, -25f), 0f);
            b.spawnB = b.CreateSpawnPoint("Spawn_B", new Vector3(0f, 0.1f, 25f), 180f);
        }

        private static void BuildShatteredDeck(ArenaMapBuilder b)
        {
            b.environmentTag = "SHATTERED VOID DECK";
            b.ConfigureAtmosphere(new Color(0.05f, 0.05f, 0.09f), 34f, 128f);
            b.CreateMaterials(new Color(0.85f, 0.86f, 0.94f), new Color(0.34f, 0.36f, 0.50f), new Color(0.10f, 0.12f, 0.24f));
            AddHazardPlane(b, -10f, 160f, null, "THE VOID", "VOID FALL");

            b.CreateBox("SD_SpawnS", new Vector3(0f, -0.5f, -24f), new Vector3(16f, 1f, 12f), b._floorMat, new Vector2(4f, 3f));
            b.CreateBox("SD_SpawnN", new Vector3(0f, -0.5f, 24f), new Vector3(16f, 1f, 12f), b._floorMat, new Vector2(4f, 3f));
            b.CreateBox("SD_MidS", new Vector3(-7f, 0.2f, -10f), new Vector3(10f, 1f, 10f), b._accentMat, new Vector2(3f, 3f));
            b.CreateBox("SD_MidN", new Vector3(7f, 0.2f, 10f), new Vector3(10f, 1f, 10f), b._accentMat, new Vector2(3f, 3f));
            b.CreateBox("SD_MidE", new Vector3(11f, 1.0f, -8f), new Vector3(9f, 1f, 9f), b._accentMat, new Vector2(3f, 3f));
            b.CreateBox("SD_MidW", new Vector3(-11f, 1.0f, 8f), new Vector3(9f, 1f, 9f), b._accentMat, new Vector2(3f, 3f));
            b.CreateBox("SD_Core", new Vector3(0f, 2.0f, 0f), new Vector3(10f, 1f, 10f), b._floorMat, new Vector2(3f, 3f));
            b.CreateDestructibleBridge("SD_GlassS", new Vector3(-3.5f, 0.0f, -15f), new Vector3(5f, 0.4f, 7f));
            b.CreateDestructibleBridge("SD_GlassN", new Vector3(3.5f, 0.0f, 15f), new Vector3(5f, 0.4f, 7f));
            b.CreateTeleporterPair("SD_Portal", new Vector3(-11f, 1.5f, 8f), 135f, new Vector3(11f, 1.5f, -8f), -45f, new Color(0.55f, 0.85f, 1f));
            b.CreateJumpPad("SD_Pad_S", new Vector3(0f, 0.1f, -19f), new Vector3(0f, 16f, 11f));
            b.CreateJumpPad("SD_Pad_N", new Vector3(0f, 0.1f, 19f), new Vector3(0f, 16f, -11f));

            b.CreatePickup("P_Rail", new Vector3(0f, 3.3f, 0f), PickupType.Weapon, WeaponSlot.Railgun);
            b.CreateMeleePickup("P_Melee", new Vector3(0f, 3.3f, -3.2f), MeleeType.Katana);
            b.CreatePickup("P_Disc_N", new Vector3(0f, 3.3f, 3.2f), PickupType.Weapon, WeaponSlot.DiscLauncher);
            b.CreatePickup("P_Rocket_W", new Vector3(-11f, 2.4f, 8f), PickupType.Weapon, WeaponSlot.RocketLauncher);
            b.CreatePickup("P_Rocket_E", new Vector3(11f, 2.4f, -8f), PickupType.Weapon, WeaponSlot.RocketLauncher);
            b.CreatePickup("P_Shot_S", new Vector3(-7f, 1.5f, -10f), PickupType.Weapon, WeaponSlot.Shotgun);
            b.CreatePickup("P_Shot_N", new Vector3(7f, 1.5f, 10f), PickupType.Weapon, WeaponSlot.Shotgun);
            b.CreatePickup("P_HP_S", new Vector3(0f, 1.0f, -22f), PickupType.Health, WeaponSlot.Pistol, 25);
            b.CreatePickup("P_HP_N", new Vector3(0f, 1.0f, 22f), PickupType.Health, WeaponSlot.Pistol, 25);
            b.CreatePickup("P_Quad_E", new Vector3(11f, 2.4f, -4.5f), PickupType.QuadDamage, WeaponSlot.Pistol, 1);
            b.CreatePickup("P_Mega_W", new Vector3(-11f, 2.4f, 4.5f), PickupType.MegaArmor, WeaponSlot.Pistol, 100);

            b.spawnA = b.CreateSpawnPoint("Spawn_A", new Vector3(0f, 0.1f, -26f), 0f);
            b.spawnB = b.CreateSpawnPoint("Spawn_B", new Vector3(0f, 0.1f, 26f), 180f);
        }
    }
}
