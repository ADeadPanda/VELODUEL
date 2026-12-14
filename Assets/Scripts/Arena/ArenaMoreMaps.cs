using UnityEngine;

namespace LowFiArena
{
    /// <summary>
    /// Builds maps 20..49 (expanding the arena roster to 50 unique battlegrounds)
    /// while reusing core geometry & pickup helpers cleanly.
    /// </summary>
    public static class ArenaMoreMaps
    {
        public static void BuildMoreMap(ArenaMapBuilder b, ArenaMapId mapId)
        {
            switch (mapId)
            {
                case ArenaMapId.SkyRailStation: BuildSkyRailStation(b); break;
                case ArenaMapId.AcidVat: BuildAcidVat(b); break;
                case ArenaMapId.GlassHouse: BuildGlassHouse(b); break;
                case ArenaMapId.WindTunnel: BuildWindTunnel(b); break;
                case ArenaMapId.BambooDojo: BuildBambooDojo(b); break;
                case ArenaMapId.LaserVault: BuildLaserVault(b); break;
                case ArenaMapId.OrbitalRings: BuildOrbitalRings(b); break;
                case ArenaMapId.FrostFort: BuildFrostFort(b); break;
                case ArenaMapId.MagmaCore: BuildMagmaCore(b); break;
                case ArenaMapId.SynthPlaza: BuildSynthPlaza(b); break;
                case ArenaMapId.QuakeCrypt: BuildQuakeCrypt(b); break;
                case ArenaMapId.PortalMaze: BuildPortalMaze(b); break;
                case ArenaMapId.TurbineShaft: BuildTurbineShaft(b); break;
                case ArenaMapId.SkateBowl: BuildSkateBowl(b); break;
                case ArenaMapId.NeonBridge: BuildNeonBridge(b); break;
                case ArenaMapId.MirrorHall: BuildMirrorHall(b); break;
                case ArenaMapId.SubZeroDam: BuildSubZeroDam(b); break;
                case ArenaMapId.CargoYard: BuildCargoYard(b); break;
                case ArenaMapId.RooftopRun: BuildRooftopRun(b); break;
                case ArenaMapId.GravWell: BuildGravWell(b); break;
                case ArenaMapId.TrainTrack: BuildTrainTrack(b); break;
                case ArenaMapId.TrenchWar: BuildTrenchWar(b); break;
                case ArenaMapId.HexArena: BuildHexArena(b); break;
                case ArenaMapId.ObsidianSpire: BuildObsidianSpire(b); break;
                case ArenaMapId.ArcadeGrid: BuildArcadeGrid(b); break;
                case ArenaMapId.VerticalSilo: BuildVerticalSilo(b); break;
                case ArenaMapId.BridgeTooFar: BuildBridgeTooFar(b); break;
                case ArenaMapId.FactoryFloor: BuildFactoryFloor(b); break;
                case ArenaMapId.SolarTower: BuildSolarTower(b); break;
                case ArenaMapId.FinalDestination: BuildFinalDestination(b); break;
            }
        }

        private static void BuildSkyRailStation(ArenaMapBuilder b)
        {
            b.gravityScale = 0.86f;
            b.environmentTag = "SKY MONORAIL (0.86x GRAV)";
            b.ConfigureAtmosphere(new Color(0.08f, 0.12f, 0.22f), 36f, 130f);
            b.CreateMaterials(new Color(0.88f, 0.92f, 1f), new Color(0.30f, 0.50f, 0.78f), new Color(0.10f, 0.22f, 0.42f));
            ArenaExtraMaps.AddHazardPlane(b, -10f, 160f, null, "CLOUD ABYSS", "SKY FALL");

            b.CreateBox("Plat_W", new Vector3(-14f, 0f, 0f), new Vector3(14f, 1f, 52f), b._floorMat, new Vector2(4f, 13f));
            b.CreateBox("Plat_E", new Vector3(14f, 0f, 0f), new Vector3(14f, 1f, 52f), b._floorMat, new Vector2(4f, 13f));
            b.CreateBox("Term_S", new Vector3(0f, 0f, -22f), new Vector3(42f, 1f, 10f), b._accentMat, new Vector2(10f, 2f));
            b.CreateBox("Term_N", new Vector3(0f, 0f, 22f), new Vector3(42f, 1f, 10f), b._accentMat, new Vector2(10f, 2f));
            b.CreateBox("Overpass_C", new Vector3(0f, 4.4f, 0f), new Vector3(36f, 0.8f, 7f), b._accentMat, new Vector2(9f, 2f));
            b.CreateWedge("Ramp_W", new Vector3(-14f, 0.5f, -7.5f), new Vector3(5f, 3.9f, 7f), 0f, b._rampMat);
            b.CreateWedge("Ramp_E", new Vector3(14f, 0.5f, 7.5f), new Vector3(5f, 3.9f, 7f), 180f, b._rampMat);

            GameObject train = b.CreateBox("ExpressCar", new Vector3(0f, 0.3f, -13f), new Vector3(6.5f, 0.9f, 10f), b._wallMat, new Vector2(2f, 3f));
            MovingPlatform mp = train.AddComponent<MovingPlatform>();
            mp.moveOffset = new Vector3(0f, 0f, 26f);
            mp.cycleSpeed = 0.26f;
            b.CreatePickup("SS_RailTrain", new Vector3(0f, 1.3f, 0f), PickupType.Weapon, WeaponSlot.Railgun, 1, train.transform);

            b.CreateJumpPad("SS_PadW", new Vector3(-14f, 0.6f, 12f), new Vector3(4f, 16f, -5f));
            b.CreateJumpPad("SS_PadE", new Vector3(14f, 0.6f, -12f), new Vector3(-4f, 16f, 5f));
            b.CreatePickup("P_Quad", new Vector3(0f, 5.7f, 0f), PickupType.QuadDamage, WeaponSlot.Pistol, 1);
            b.CreateMeleePickup("P_Katana", new Vector3(-8f, 5.7f, 0f), MeleeType.Katana);
            b.CreatePickup("P_RocketW", new Vector3(-14f, 1.3f, 0f), PickupType.Weapon, WeaponSlot.RocketLauncher);
            b.CreatePickup("P_RocketE", new Vector3(14f, 1.3f, 0f), PickupType.Weapon, WeaponSlot.RocketLauncher);
            b.CreatePickup("P_ShotS", new Vector3(-14f, 1.3f, -16f), PickupType.Weapon, WeaponSlot.Shotgun);
            b.CreatePickup("P_ShotN", new Vector3(14f, 1.3f, 16f), PickupType.Weapon, WeaponSlot.Shotgun);
            b.CreatePickup("P_HP_S", new Vector3(0f, 1.3f, -20f), PickupType.Health, WeaponSlot.Pistol, 25);
            b.CreatePickup("P_HP_N", new Vector3(0f, 1.3f, 20f), PickupType.Health, WeaponSlot.Pistol, 25);
            b.spawnA = b.CreateSpawnPoint("Spawn_A", new Vector3(0f, 0.7f, -23.5f), 0f);
            b.spawnB = b.CreateSpawnPoint("Spawn_B", new Vector3(0f, 0.7f, 23.5f), 180f);
        }

        private static void BuildAcidVat(ArenaMapBuilder b)
        {
            b.environmentTag = "TOXIC ACID VAT";
            b.ConfigureAtmosphere(new Color(0.04f, 0.12f, 0.05f), 32f, 120f);
            b.CreateMaterials(new Color(0.76f, 0.88f, 0.78f), new Color(0.24f, 0.44f, 0.28f), new Color(0.08f, 0.34f, 0.10f));
            ArenaExtraMaps.AddHazardPlane(b, -1.4f, 105f, new Color(0.28f, 1f, 0.18f), "TOXIC ACID", "ACID VAT");

            b.CreateBox("VatDeck_S", new Vector3(0f, 0f, -23f), new Vector3(24f, 1f, 12f), b._floorMat, new Vector2(6f, 3f));
            b.CreateBox("VatDeck_N", new Vector3(0f, 0f, 23f), new Vector3(24f, 1f, 12f), b._floorMat, new Vector2(6f, 3f));
            b.CreateBox("VatWalk_W", new Vector3(-15f, 1.2f, 0f), new Vector3(6f, 0.8f, 38f), b._accentMat, new Vector2(2f, 9f));
            b.CreateBox("VatWalk_E", new Vector3(15f, 1.2f, 0f), new Vector3(6f, 0.8f, 38f), b._accentMat, new Vector2(2f, 9f));
            b.CreateBox("VatCore", new Vector3(0f, 1.8f, 0f), new Vector3(10f, 1f, 10f), b._floorMat, new Vector2(3f, 3f));
            b.CreateDestructibleBridge("AcidGlass_S", new Vector3(0f, 0.9f, -11f), new Vector3(5f, 0.4f, 12f));
            b.CreateDestructibleBridge("AcidGlass_N", new Vector3(0f, 0.9f, 11f), new Vector3(5f, 0.4f, 12f));
            b.CreateUpdraftVent("SteamVent_W", new Vector3(-8f, 3f, 0f), 3.4f, 8.5f);
            b.CreateUpdraftVent("SteamVent_E", new Vector3(8f, 3f, 0f), 3.4f, 8.5f);

            b.CreatePickup("P_Rail", new Vector3(0f, 3.1f, 0f), PickupType.Weapon, WeaponSlot.Railgun);
            b.CreateMeleePickup("P_Hammer", new Vector3(0f, 3.1f, -3.5f), MeleeType.Hammer);
            b.CreatePickup("P_Disc", new Vector3(0f, 3.1f, 3.5f), PickupType.Weapon, WeaponSlot.DiscLauncher);
            b.CreatePickup("P_RocketW", new Vector3(-15f, 2.4f, 0f), PickupType.Weapon, WeaponSlot.RocketLauncher);
            b.CreatePickup("P_RocketE", new Vector3(15f, 2.4f, 0f), PickupType.Weapon, WeaponSlot.RocketLauncher);
            b.CreatePickup("P_Mega", new Vector3(-15f, 2.4f, 12f), PickupType.MegaArmor, WeaponSlot.Pistol, 100);
            b.CreatePickup("P_Quad", new Vector3(15f, 2.4f, -12f), PickupType.QuadDamage, WeaponSlot.Pistol, 1);
            b.CreatePickup("P_HP_S", new Vector3(0f, 1.3f, -20f), PickupType.Health, WeaponSlot.Pistol, 25);
            b.CreatePickup("P_HP_N", new Vector3(0f, 1.3f, 20f), PickupType.Health, WeaponSlot.Pistol, 25);
            b.spawnA = b.CreateSpawnPoint("Spawn_A", new Vector3(0f, 0.7f, -25.5f), 0f);
            b.spawnB = b.CreateSpawnPoint("Spawn_B", new Vector3(0f, 0.7f, 25.5f), 180f);
        }

        private static void BuildGlassHouse(ArenaMapBuilder b)
        {
            b.environmentTag = "DESTRUCTIBLE GLASS ARENA";
            ArenaExtraMaps.BuildWalledEnclosure(b, 58f, 58f, 18f, new Color(0.05f, 0.09f, 0.14f), new Color(0.84f, 0.94f, 1f), new Color(0.28f, 0.54f, 0.74f), new Color(0.08f, 0.25f, 0.42f));
            b.CreateBox("GlassRim_S", new Vector3(0f, 3.6f, -21f), new Vector3(24f, 0.8f, 10f), b._accentMat, new Vector2(6f, 2f));
            b.CreateBox("GlassRim_N", new Vector3(0f, 3.6f, 21f), new Vector3(24f, 0.8f, 10f), b._accentMat, new Vector2(6f, 2f));
            b.CreateBox("GlassCore_Hi", new Vector3(0f, 6.2f, 0f), new Vector3(10f, 0.8f, 10f), b._accentMat, new Vector2(3f, 3f));

            for (int x = -7; x <= 7; x += 7)
                b.CreateDestructibleBridge($"GlassSpan_S_{x}", new Vector3(x, 3.6f, -10.5f), new Vector3(5f, 0.4f, 10f));
            for (int x = -7; x <= 7; x += 7)
                b.CreateDestructibleBridge($"GlassSpan_N_{x}", new Vector3(x, 3.6f, 10.5f), new Vector3(5f, 0.4f, 10f));
            b.CreateDestructibleBridge("GlassCenter", new Vector3(0f, 3.6f, 0f), new Vector3(19f, 0.4f, 10f));

            b.CreateJumpPad("GH_Pad_SW", new Vector3(-16f, 0.1f, -21f), new Vector3(2f, 16f, 3f));
            b.CreateJumpPad("GH_Pad_NE", new Vector3(16f, 0.1f, 21f), new Vector3(-2f, 16f, -3f));
            b.CreateJumpPad("GH_Pad_MidS", new Vector3(0f, 0.1f, -4f), new Vector3(0f, 18f, 2f));
            b.CreateJumpPad("GH_Pad_MidN", new Vector3(0f, 0.1f, 4f), new Vector3(0f, 18f, -2f));
            ArenaExtraMaps.AddStandardArenaPickups(b, new Vector3(0f, 7.5f, 0f), 19f, 19f, 1.0f, MeleeType.Katana);
            b.spawnA = b.CreateSpawnPoint("Spawn_A", new Vector3(0f, 0.1f, -24f), 0f);
            b.spawnB = b.CreateSpawnPoint("Spawn_B", new Vector3(0f, 0.1f, 24f), 180f);
        }

        private static void BuildWindTunnel(ArenaMapBuilder b)
        {
            b.environmentTag = "AERO UPDRAFT TURBINES";
            ArenaExtraMaps.BuildWalledEnclosure(b, 60f, 64f, 24f, new Color(0.05f, 0.10f, 0.12f), new Color(0.84f, 0.94f, 0.96f), new Color(0.22f, 0.56f, 0.62f), new Color(0.05f, 0.24f, 0.30f));
            b.CreateUpdraftVent("MegaVent_Center", new Vector3(0f, 7.5f, 0f), 8f, 15f);
            b.CreateSurfRamp("WindSurf_W", new Vector3(-23f, 0f, 0f), 7f, 6f, 42f, true);
            b.CreateSurfRamp("WindSurf_E", new Vector3(23f, 0f, 0f), 7f, 6f, 42f, false);
            b.CreateBox("WindBalc_S", new Vector3(0f, 8.0f, -20f), new Vector3(22f, 0.8f, 10f), b._accentMat, new Vector2(5f, 2f));
            b.CreateBox("WindBalc_N", new Vector3(0f, 8.0f, 20f), new Vector3(22f, 0.8f, 10f), b._accentMat, new Vector2(5f, 2f));
            b.CreateJumpPad("WT_Pad_W", new Vector3(-13f, 0.1f, -22f), new Vector3(3f, 18f, 4f));
            b.CreateJumpPad("WT_Pad_E", new Vector3(13f, 0.1f, 22f), new Vector3(-3f, 18f, -4f));
            b.CreatePickup("P_Rail_S", new Vector3(0f, 9.2f, -20f), PickupType.Weapon, WeaponSlot.Railgun);
            b.CreatePickup("P_Rail_N", new Vector3(0f, 9.2f, 20f), PickupType.Weapon, WeaponSlot.Railgun);
            b.CreatePickup("P_Quad_Air", new Vector3(0f, 9.0f, 0f), PickupType.QuadDamage, WeaponSlot.Pistol, 1);
            b.CreatePickup("P_RocketW", new Vector3(-14f, 1.0f, 0f), PickupType.Weapon, WeaponSlot.RocketLauncher);
            b.CreatePickup("P_RocketE", new Vector3(14f, 1.0f, 0f), PickupType.Weapon, WeaponSlot.RocketLauncher);
            b.CreatePickup("P_ShotS", new Vector3(-7f, 1.0f, -15f), PickupType.Weapon, WeaponSlot.Shotgun);
            b.CreatePickup("P_ShotN", new Vector3(7f, 1.0f, 15f), PickupType.Weapon, WeaponSlot.Shotgun);
            b.CreateMeleePickup("P_Katana", new Vector3(0f, 1.0f, 0f), MeleeType.Katana);
            b.CreatePickup("P_HP_W", new Vector3(-14f, 1.0f, 12f), PickupType.Health, WeaponSlot.Pistol, 25);
            b.CreatePickup("P_HP_E", new Vector3(14f, 1.0f, -12f), PickupType.Health, WeaponSlot.Pistol, 25);
            b.spawnA = b.CreateSpawnPoint("Spawn_A", new Vector3(0f, 0.1f, -27f), 0f);
            b.spawnB = b.CreateSpawnPoint("Spawn_B", new Vector3(0f, 0.1f, 27f), 180f);
        }

        private static void BuildBambooDojo(ArenaMapBuilder b)
        {
            b.environmentTag = "EMERALD DOJO SANCTUARY";
            ArenaExtraMaps.BuildWalledEnclosure(b, 60f, 60f, 16f, new Color(0.05f, 0.10f, 0.06f), new Color(0.84f, 0.94f, 0.82f), new Color(0.24f, 0.56f, 0.28f), new Color(0.06f, 0.26f, 0.10f));
            Material jadeMat = ProceduralTextures.CreateRetroMaterial(
                new Color(0.24f, 0.82f, 0.36f), ProceduralTextures.GridWall, new Vector2(1f, 3f), new Color(0.06f, 0.28f, 0.10f), 0f);

            b.CreateBox("DojoDais", new Vector3(0f, 0.6f, 0f), new Vector3(18f, 1.2f, 18f), b._accentMat, new Vector2(4f, 4f));
            b.CreateBox("PagodaRoof", new Vector3(0f, 5.2f, 0f), new Vector3(14f, 0.8f, 14f), jadeMat, new Vector2(4f, 4f));
            for (int sx = -1; sx <= 1; sx += 2)
                for (int sz = -1; sz <= 1; sz += 2)
                    b.CreateBox($"BambooPillar_{sx}_{sz}", new Vector3(sx * 5.2f, 2.8f, sz * 5.2f), new Vector3(1.1f, 4.4f, 1.1f), jadeMat, Vector2.one);

            b.CreateWallKickStrip("Dojo_WK_W", new Vector3(-29.7f, 4f, 0f), new Vector3(0.4f, 6.5f, 22f));
            b.CreateWallKickStrip("Dojo_WK_E", new Vector3(29.7f, 4f, 0f), new Vector3(0.4f, 6.5f, 22f));
            b.CreateJumpPad("Dojo_PadS", new Vector3(0f, 0.1f, -15f), new Vector3(0f, 17f, 5f));
            b.CreateJumpPad("Dojo_PadN", new Vector3(0f, 0.1f, 15f), new Vector3(0f, 17f, -5f));
            b.CreateMeleePickup("Dojo_Katana", new Vector3(0f, 2.0f, 0f), MeleeType.Katana);
            b.CreatePickup("P_Rail_Top", new Vector3(0f, 6.5f, 0f), PickupType.Weapon, WeaponSlot.Railgun);
            b.CreatePickup("P_RocketW", new Vector3(-20f, 1.0f, 0f), PickupType.Weapon, WeaponSlot.RocketLauncher);
            b.CreatePickup("P_RocketE", new Vector3(20f, 1.0f, 0f), PickupType.Weapon, WeaponSlot.RocketLauncher);
            b.CreatePickup("P_ShotS", new Vector3(-11f, 1.0f, -14f), PickupType.Weapon, WeaponSlot.Shotgun);
            b.CreatePickup("P_ShotN", new Vector3(11f, 1.0f, 14f), PickupType.Weapon, WeaponSlot.Shotgun);
            b.CreatePickup("P_SMG_NW", new Vector3(-11f, 1.0f, 14f), PickupType.Weapon, WeaponSlot.SMG);
            b.CreatePickup("P_SMG_SE", new Vector3(11f, 1.0f, -14f), PickupType.Weapon, WeaponSlot.SMG);
            b.CreatePickup("P_Quad_E", new Vector3(18f, 1.0f, 8f), PickupType.QuadDamage, WeaponSlot.Pistol, 1);
            b.CreatePickup("P_Mega_W", new Vector3(-18f, 1.0f, -8f), PickupType.MegaArmor, WeaponSlot.Pistol, 100);
            b.spawnA = b.CreateSpawnPoint("Spawn_A", new Vector3(0f, 0.1f, -25f), 0f);
            b.spawnB = b.CreateSpawnPoint("Spawn_B", new Vector3(0f, 0.1f, 25f), 180f);
        }

        private static void BuildLaserVault(ArenaMapBuilder b)
        {
            b.environmentTag = "LASER-GATED VAULT";
            ArenaExtraMaps.BuildWalledEnclosure(b, 60f, 62f, 16f, new Color(0.08f, 0.04f, 0.06f), new Color(0.88f, 0.84f, 0.90f), new Color(0.46f, 0.18f, 0.28f), new Color(0.24f, 0.04f, 0.10f));
            b.CreateBox("VaultWall_W", new Vector3(-8f, 2.5f, 0f), new Vector3(1.4f, 5f, 16f), b._wallMat, new Vector2(4f, 2f));
            b.CreateBox("VaultWall_E", new Vector3(8f, 2.5f, 0f), new Vector3(1.4f, 5f, 16f), b._wallMat, new Vector2(4f, 2f));
            b.CreateBox("VaultRoof", new Vector3(0f, 5.2f, 0f), new Vector3(17.5f, 0.7f, 16f), b._accentMat, new Vector2(4f, 4f));
            b.CreateLaserGateWithSwitches("Vault_GateS", new Vector3(0f, 2.5f, -7.6f), new Vector3(14.5f, 4.8f, 0.8f), 0f, new Vector3(-15f, 1.6f, -12f), new Vector3(15f, 1.6f, -12f));
            b.CreateLaserGateWithSwitches("Vault_GateN", new Vector3(0f, 2.5f, 7.6f), new Vector3(14.5f, 4.8f, 0.8f), 0f, new Vector3(-15f, 1.6f, 12f), new Vector3(15f, 1.6f, 12f));
            b.CreateJumpPad("VaultPad_W", new Vector3(-16f, 0.1f, 0f), new Vector3(5f, 17f, 0f));
            b.CreateJumpPad("VaultPad_E", new Vector3(16f, 0.1f, 0f), new Vector3(-5f, 17f, 0f));

            b.CreatePickup("V_Quad", new Vector3(0f, 1.1f, 0f), PickupType.QuadDamage, WeaponSlot.Pistol, 1);
            b.CreatePickup("V_Mega", new Vector3(-3f, 1.1f, 0f), PickupType.MegaArmor, WeaponSlot.Pistol, 100);
            b.CreateMeleePickup("V_Shield", new Vector3(3f, 1.1f, 0f), MeleeType.Shield);
            b.CreatePickup("P_Rail_Top", new Vector3(0f, 6.4f, 0f), PickupType.Weapon, WeaponSlot.Railgun);
            b.CreatePickup("P_RocketW", new Vector3(-22f, 1.0f, 0f), PickupType.Weapon, WeaponSlot.RocketLauncher);
            b.CreatePickup("P_RocketE", new Vector3(22f, 1.0f, 0f), PickupType.Weapon, WeaponSlot.RocketLauncher);
            b.CreatePickup("P_ShotS", new Vector3(-12f, 1.0f, -19f), PickupType.Weapon, WeaponSlot.Shotgun);
            b.CreatePickup("P_ShotN", new Vector3(12f, 1.0f, 19f), PickupType.Weapon, WeaponSlot.Shotgun);
            b.CreatePickup("P_HP_S", new Vector3(0f, 1.0f, -20f), PickupType.Health, WeaponSlot.Pistol, 25);
            b.CreatePickup("P_HP_N", new Vector3(0f, 1.0f, 20f), PickupType.Health, WeaponSlot.Pistol, 25);
            b.spawnA = b.CreateSpawnPoint("Spawn_A", new Vector3(0f, 0.1f, -26f), 0f);
            b.spawnB = b.CreateSpawnPoint("Spawn_B", new Vector3(0f, 0.1f, 26f), 180f);
        }

        private static void BuildOrbitalRings(ArenaMapBuilder b)
        {
            b.gravityScale = 0.68f;
            b.environmentTag = "ORBITAL RINGS (0.68x GRAV)";
            b.ConfigureAtmosphere(new Color(0.03f, 0.04f, 0.11f), 36f, 135f);
            b.CreateMaterials(new Color(0.84f, 0.88f, 1f), new Color(0.28f, 0.42f, 0.72f), new Color(0.08f, 0.16f, 0.36f));
            ArenaExtraMaps.AddHazardPlane(b, -10f, 165f, null, "DEEP SPACE", "ORBIT FALL");

            b.CreateBox("Orb_S", new Vector3(0f, -0.5f, -24f), new Vector3(16f, 1f, 12f), b._floorMat, new Vector2(4f, 3f));
            b.CreateBox("Orb_N", new Vector3(0f, -0.5f, 24f), new Vector3(16f, 1f, 12f), b._floorMat, new Vector2(4f, 3f));
            b.CreateBox("Orb_W", new Vector3(-20f, 1.5f, 0f), new Vector3(10f, 1f, 24f), b._accentMat, new Vector2(3f, 6f));
            b.CreateBox("Orb_E", new Vector3(20f, 1.5f, 0f), new Vector3(10f, 1f, 24f), b._accentMat, new Vector2(3f, 6f));
            b.CreateBox("Orb_Core", new Vector3(0f, 3.0f, 0f), new Vector3(12f, 1f, 12f), b._floorMat, new Vector2(3f, 3f));
            b.CreateTeleporterPair("Orb_Loop", new Vector3(-20f, 2.0f, 9f), 90f, new Vector3(20f, 2.0f, -9f), -90f, new Color(0.32f, 0.88f, 1f));
            b.CreateJumpPad("OR_Pad_S", new Vector3(0f, 0.1f, -19.5f), new Vector3(0f, 14f, 12f));
            b.CreateJumpPad("OR_Pad_N", new Vector3(0f, 0.1f, 19.5f), new Vector3(0f, 14f, -12f));
            b.CreateJumpPad("OR_Pad_SW", new Vector3(-6f, 0.1f, -20f), new Vector3(-8f, 14f, 12f));
            b.CreateJumpPad("OR_Pad_NE", new Vector3(6f, 0.1f, 20f), new Vector3(8f, 14f, -12f));

            b.CreatePickup("P_Rail", new Vector3(0f, 4.3f, 0f), PickupType.Weapon, WeaponSlot.Railgun);
            b.CreateMeleePickup("P_Katana", new Vector3(0f, 4.3f, -3.5f), MeleeType.Katana);
            b.CreatePickup("P_RocketW", new Vector3(-20f, 2.8f, 0f), PickupType.Weapon, WeaponSlot.RocketLauncher);
            b.CreatePickup("P_RocketE", new Vector3(20f, 2.8f, 0f), PickupType.Weapon, WeaponSlot.RocketLauncher);
            b.CreatePickup("P_Quad", new Vector3(20f, 2.8f, 6f), PickupType.QuadDamage, WeaponSlot.Pistol, 1);
            b.CreatePickup("P_Mega", new Vector3(-20f, 2.8f, -6f), PickupType.MegaArmor, WeaponSlot.Pistol, 100);
            b.CreatePickup("P_HP_S", new Vector3(0f, 1.0f, -22f), PickupType.Health, WeaponSlot.Pistol, 25);
            b.CreatePickup("P_HP_N", new Vector3(0f, 1.0f, 22f), PickupType.Health, WeaponSlot.Pistol, 25);
            b.spawnA = b.CreateSpawnPoint("Spawn_A", new Vector3(0f, 0.1f, -26.5f), 0f);
            b.spawnB = b.CreateSpawnPoint("Spawn_B", new Vector3(0f, 0.1f, 26.5f), 180f);
        }

        private static void BuildFrostFort(ArenaMapBuilder b)
        {
            b.groundFrictionScale = 0.18f;
            b.groundAccelScale = 0.72f;
            b.environmentTag = "SLICK ICE FORTRESS (0.18x)";
            ArenaExtraMaps.BuildWalledEnclosure(b, 64f, 70f, 18f, new Color(0.06f, 0.12f, 0.22f), new Color(0.76f, 0.94f, 1f), new Color(0.36f, 0.72f, 0.92f), new Color(0.10f, 0.28f, 0.44f));
            b.CreateBox("Keep_S", new Vector3(0f, 3.6f, -22f), new Vector3(24f, 0.8f, 12f), b._accentMat, new Vector2(6f, 3f));
            b.CreateBox("Keep_N", new Vector3(0f, 3.6f, 22f), new Vector3(24f, 0.8f, 12f), b._accentMat, new Vector2(6f, 3f));
            b.CreateBox("DrawBridge", new Vector3(0f, 3.6f, 0f), new Vector3(7f, 0.8f, 32f), b._wallMat, new Vector2(2f, 8f));
            b.CreateWedge("Frost_RampW", new Vector3(-9f, 0f, -12.5f), new Vector3(5f, 3.6f, 7f), 180f, b._rampMat);
            b.CreateWedge("Frost_RampE", new Vector3(9f, 0f, 12.5f), new Vector3(5f, 3.6f, 7f), 0f, b._rampMat);
            b.CreateSurfRamp("FrostSurf_W", new Vector3(-26f, 0f, 0f), 6f, 5f, 40f, true);
            b.CreateSurfRamp("FrostSurf_E", new Vector3(26f, 0f, 0f), 6f, 5f, 40f, false);
            b.CreateJumpPad("FF_PadS", new Vector3(11f, 0.1f, -13f), new Vector3(-2f, 15.5f, -5f));
            b.CreateJumpPad("FF_PadN", new Vector3(-11f, 0.1f, 13f), new Vector3(2f, 15.5f, 5f));
            ArenaExtraMaps.AddStandardArenaPickups(b, new Vector3(0f, 4.9f, 0f), 19f, 22f, 1.0f, MeleeType.Katana);
            b.spawnA = b.CreateSpawnPoint("Spawn_A", new Vector3(0f, 0.1f, -30f), 0f);
            b.spawnB = b.CreateSpawnPoint("Spawn_B", new Vector3(0f, 0.1f, 30f), 180f);
        }

        private static void BuildMagmaCore(ArenaMapBuilder b)
        {
            b.environmentTag = "VOLCANO CALDERA";
            b.ConfigureAtmosphere(new Color(0.15f, 0.04f, 0.02f), 32f, 125f);
            b.CreateMaterials(new Color(0.32f, 0.24f, 0.24f), new Color(0.56f, 0.22f, 0.12f), new Color(0.45f, 0.10f, 0.02f));
            ArenaExtraMaps.AddHazardPlane(b, -1.3f, 110f, new Color(1f, 0.32f, 0.04f), "CALDERA LAVA", "MAGMA CORE");

            b.CreateBox("Cald_S", new Vector3(0f, 0f, -24f), new Vector3(44f, 1f, 10f), b._floorMat, new Vector2(10f, 3f));
            b.CreateBox("Cald_N", new Vector3(0f, 0f, 24f), new Vector3(44f, 1f, 10f), b._floorMat, new Vector2(10f, 3f));
            b.CreateBox("Cald_W", new Vector3(-20f, 0f, 0f), new Vector3(10f, 1f, 44f), b._floorMat, new Vector2(3f, 10f));
            b.CreateBox("Cald_E", new Vector3(20f, 0f, 0f), new Vector3(10f, 1f, 44f), b._floorMat, new Vector2(3f, 10f));

            GameObject spire = b.CreateBox("CoreSpire", new Vector3(0f, 0.8f, 0f), new Vector3(10f, 1f, 10f), b._accentMat, new Vector2(3f, 3f));
            MovingPlatform mp = spire.AddComponent<MovingPlatform>();
            mp.moveOffset = new Vector3(0f, 5.5f, 0f);
            mp.cycleSpeed = 0.24f;
            b.CreatePickup("MC_Rail", new Vector3(0f, 1.3f, 0f), PickupType.Weapon, WeaponSlot.Railgun, 1, spire.transform);

            b.CreateJumpPad("MC_Pad_S", new Vector3(0f, 0.6f, -19.5f), new Vector3(0f, 16f, 11f));
            b.CreateJumpPad("MC_Pad_N", new Vector3(0f, 0.6f, 19.5f), new Vector3(0f, 16f, -11f));
            b.CreatePickup("P_RocketW", new Vector3(-20f, 1.4f, 0f), PickupType.Weapon, WeaponSlot.RocketLauncher);
            b.CreatePickup("P_RocketE", new Vector3(20f, 1.4f, 0f), PickupType.Weapon, WeaponSlot.RocketLauncher);
            b.CreatePickup("P_ShotW", new Vector3(-20f, 1.4f, -12f), PickupType.Weapon, WeaponSlot.Shotgun);
            b.CreatePickup("P_ShotE", new Vector3(20f, 1.4f, 12f), PickupType.Weapon, WeaponSlot.Shotgun);
            b.CreatePickup("P_Quad", new Vector3(20f, 1.4f, -12f), PickupType.QuadDamage, WeaponSlot.Pistol, 1);
            b.CreatePickup("P_Mega", new Vector3(-20f, 1.4f, 12f), PickupType.MegaArmor, WeaponSlot.Pistol, 100);
            b.CreateMeleePickup("P_HammerS", new Vector3(-8f, 1.4f, -22f), MeleeType.Hammer);
            b.CreateMeleePickup("P_HammerN", new Vector3(8f, 1.4f, 22f), MeleeType.Hammer);
            b.spawnA = b.CreateSpawnPoint("Spawn_A", new Vector3(0f, 0.7f, -25.5f), 0f);
            b.spawnB = b.CreateSpawnPoint("Spawn_B", new Vector3(0f, 0.7f, 25.5f), 180f);
        }

        private static void BuildSynthPlaza(ArenaMapBuilder b)
        {
            b.environmentTag = "VAPORWAVE MALL ATRIUM";
            ArenaExtraMaps.BuildWalledEnclosure(b, 64f, 64f, 18f, new Color(0.11f, 0.04f, 0.14f), new Color(0.92f, 0.80f, 0.96f), new Color(0.68f, 0.20f, 0.65f), new Color(0.32f, 0.06f, 0.34f));
            b.CreateBox("FountainBase", new Vector3(0f, 0.7f, 0f), new Vector3(14f, 1.4f, 14f), b._accentMat, new Vector2(4f, 4f));
            b.CreateWedge("FountainStepS", new Vector3(0f, 0f, -9f), new Vector3(6f, 1.4f, 4f), 0f, b._rampMat);
            b.CreateWedge("FountainStepN", new Vector3(0f, 0f, 9f), new Vector3(6f, 1.4f, 4f), 180f, b._rampMat);
            b.CreateBox("MallBalc_W", new Vector3(-22f, 4.0f, 0f), new Vector3(12f, 0.8f, 46f), b._accentMat, new Vector2(3f, 11f));
            b.CreateBox("MallBalc_E", new Vector3(22f, 4.0f, 0f), new Vector3(12f, 0.8f, 46f), b._accentMat, new Vector2(3f, 11f));
            b.CreateWedge("Esc_W", new Vector3(-22f, 0f, -26.5f), new Vector3(6f, 4.0f, 7f), 0f, b._rampMat);
            b.CreateWedge("Esc_E", new Vector3(22f, 0f, 26.5f), new Vector3(6f, 4.0f, 7f), 180f, b._rampMat);
            b.CreateJumpPad("Synth_PadS", new Vector3(-11f, 0.1f, -18f), new Vector3(-6f, 16f, 5f));
            b.CreateJumpPad("Synth_PadN", new Vector3(11f, 0.1f, 18f), new Vector3(6f, 16f, -5f));

            b.CreatePickup("P_Rail", new Vector3(0f, 2.5f, 0f), PickupType.Weapon, WeaponSlot.Railgun);
            b.CreateMeleePickup("P_Katana", new Vector3(-4f, 2.5f, 0f), MeleeType.Katana);
            b.CreatePickup("P_Quad", new Vector3(4f, 2.5f, 0f), PickupType.QuadDamage, WeaponSlot.Pistol, 1);
            b.CreatePickup("P_Light", new Vector3(0f, 2.5f, -4f), PickupType.Weapon, WeaponSlot.LightningGun);
            b.CreatePickup("P_Disc", new Vector3(0f, 2.5f, 4f), PickupType.Weapon, WeaponSlot.DiscLauncher);
            b.CreatePickup("P_RocketW", new Vector3(-22f, 5.3f, 0f), PickupType.Weapon, WeaponSlot.RocketLauncher);
            b.CreatePickup("P_RocketE", new Vector3(22f, 5.3f, 0f), PickupType.Weapon, WeaponSlot.RocketLauncher);
            b.CreatePickup("P_ShotS", new Vector3(-12f, 1.0f, -14f), PickupType.Weapon, WeaponSlot.Shotgun);
            b.CreatePickup("P_ShotN", new Vector3(12f, 1.0f, 14f), PickupType.Weapon, WeaponSlot.Shotgun);
            b.CreatePickup("P_SMG_W", new Vector3(-12f, 1.0f, 14f), PickupType.Weapon, WeaponSlot.SMG);
            b.CreatePickup("P_SMG_E", new Vector3(12f, 1.0f, -14f), PickupType.Weapon, WeaponSlot.SMG);
            b.CreatePickup("P_Mega", new Vector3(-22f, 5.3f, 12f), PickupType.MegaArmor, WeaponSlot.Pistol, 100);
            b.CreatePickup("P_HP_S", new Vector3(0f, 1.0f, -20f), PickupType.Health, WeaponSlot.Pistol, 25);
            b.CreatePickup("P_HP_N", new Vector3(0f, 1.0f, 20f), PickupType.Health, WeaponSlot.Pistol, 25);
            b.spawnA = b.CreateSpawnPoint("Spawn_A", new Vector3(0f, 0.1f, -26f), 0f);
            b.spawnB = b.CreateSpawnPoint("Spawn_B", new Vector3(0f, 0.1f, 26f), 180f);
        }

        private static void BuildQuakeCrypt(ArenaMapBuilder b)
        {
            b.environmentTag = "GOTHIC STONE VAULTS";
            ArenaExtraMaps.BuildWalledEnclosure(b, 56f, 64f, 16f, new Color(0.06f, 0.04f, 0.04f), new Color(0.68f, 0.64f, 0.60f), new Color(0.38f, 0.24f, 0.20f), new Color(0.18f, 0.06f, 0.04f));
            for (int z = -16; z <= 16; z += 16)
            {
                b.CreateBox($"CryptPilL_{z}", new Vector3(-10f, 4f, z), new Vector3(2.8f, 8f, 2.8f), b._wallMat, Vector2.one);
                b.CreateBox($"CryptPilR_{z}", new Vector3(10f, 4f, z), new Vector3(2.8f, 8f, 2.8f), b._wallMat, Vector2.one);
            }
            b.CreateBox("CryptLoft_C", new Vector3(0f, 4.4f, 0f), new Vector3(22f, 0.8f, 8f), b._accentMat, new Vector2(5f, 2f));
            b.CreateWedge("CryptRamp_W", new Vector3(-14.5f, 0f, 0f), new Vector3(5f, 4.4f, 7f), 90f, b._rampMat);
            b.CreateWedge("CryptRamp_E", new Vector3(14.5f, 0f, 0f), new Vector3(5f, 4.4f, 7f), -90f, b._rampMat);
            b.CreateJumpPad("CryptPad_S", new Vector3(0f, 0.1f, -10f), new Vector3(0f, 17f, 4f));
            b.CreateJumpPad("CryptPad_N", new Vector3(0f, 0.1f, 10f), new Vector3(0f, 17f, -4f));
            ArenaExtraMaps.AddStandardArenaPickups(b, new Vector3(0f, 5.7f, 0f), 19f, 22f, 1.0f, MeleeType.Hammer);
            b.spawnA = b.CreateSpawnPoint("Spawn_A", new Vector3(0f, 0.1f, -27f), 0f);
            b.spawnB = b.CreateSpawnPoint("Spawn_B", new Vector3(0f, 0.1f, 27f), 180f);
        }

        private static void BuildPortalMaze(ArenaMapBuilder b)
        {
            b.environmentTag = "3X TELEPORTER NEXUS";
            ArenaExtraMaps.BuildWalledEnclosure(b, 62f, 62f, 16f, new Color(0.04f, 0.05f, 0.12f), new Color(0.84f, 0.86f, 0.98f), new Color(0.32f, 0.28f, 0.62f), new Color(0.14f, 0.08f, 0.34f));
            b.CreateBox("PM_Wall1", new Vector3(-12f, 3f, 0f), new Vector3(2.2f, 6f, 24f), b._wallMat, new Vector2(1f, 6f));
            b.CreateBox("PM_Wall2", new Vector3(12f, 3f, 0f), new Vector3(2.2f, 6f, 24f), b._wallMat, new Vector2(1f, 6f));
            b.CreateBox("PM_Top", new Vector3(0f, 6.2f, 0f), new Vector3(26f, 0.8f, 12f), b._accentMat, new Vector2(6f, 3f));

            b.CreateTeleporterPair("AlphaGate", new Vector3(-22f, 0f, -20f), 45f, new Vector3(22f, 0f, 20f), -135f, new Color(0.25f, 0.95f, 1f));
            b.CreateTeleporterPair("BetaGate", new Vector3(-22f, 0f, 20f), 135f, new Vector3(22f, 0f, -20f), -45f, new Color(1f, 0.35f, 0.85f));
            b.CreateTeleporterPair("TopGate", new Vector3(0f, 0f, -14f), 0f, new Vector3(0f, 6.6f, 0f), 180f, new Color(0.35f, 1f, 0.45f));

            b.CreateJumpPad("PM_PadS", new Vector3(0f, 0.1f, 14f), new Vector3(0f, 18f, -6f));
            ArenaExtraMaps.AddStandardArenaPickups(b, new Vector3(0f, 7.5f, 3.5f), 20f, 20f, 1.0f, MeleeType.Katana);
            b.spawnA = b.CreateSpawnPoint("Spawn_A", new Vector3(0f, 0.1f, -26f), 0f);
            b.spawnB = b.CreateSpawnPoint("Spawn_B", new Vector3(0f, 0.1f, 26f), 180f);
        }

        private static void BuildTurbineShaft(ArenaMapBuilder b)
        {
            b.gravityScale = 0.78f;
            b.environmentTag = "4-TIER VERTICAL CHIMNEY";
            ArenaExtraMaps.BuildWalledEnclosure(b, 48f, 48f, 28f, new Color(0.05f, 0.08f, 0.09f), new Color(0.84f, 0.90f, 0.92f), new Color(0.24f, 0.42f, 0.48f), new Color(0.06f, 0.20f, 0.24f));
            b.CreateUpdraftVent("ShaftVent", new Vector3(0f, 9f, 0f), 7f, 18f);
            b.CreateBox("Tier1_W", new Vector3(-16f, 4.0f, 0f), new Vector3(12f, 0.8f, 32f), b._accentMat, new Vector2(3f, 8f));
            b.CreateBox("Tier1_E", new Vector3(16f, 4.0f, 0f), new Vector3(12f, 0.8f, 32f), b._accentMat, new Vector2(3f, 8f));
            b.CreateBox("Tier2_S", new Vector3(0f, 8.2f, -16f), new Vector3(32f, 0.8f, 12f), b._accentMat, new Vector2(8f, 3f));
            b.CreateBox("Tier2_N", new Vector3(0f, 8.2f, 16f), new Vector3(32f, 0.8f, 12f), b._accentMat, new Vector2(8f, 3f));
            b.CreateBox("Tier3_Crown", new Vector3(0f, 12.2f, 0f), new Vector3(10f, 0.8f, 10f), b._floorMat, new Vector2(3f, 3f));
            b.CreateWallKickStrip("Shaft_WK1", new Vector3(-23.7f, 6f, 0f), new Vector3(0.4f, 10f, 18f));
            b.CreateWallKickStrip("Shaft_WK2", new Vector3(23.7f, 6f, 0f), new Vector3(0.4f, 10f, 18f));
            b.CreateJumpPad("ShaftPadS", new Vector3(0f, 0.1f, -14f), new Vector3(0f, 19f, 6f));
            b.CreateJumpPad("ShaftPadN", new Vector3(0f, 0.1f, 14f), new Vector3(0f, 19f, -6f));
            ArenaExtraMaps.AddStandardArenaPickups(b, new Vector3(0f, 13.5f, 0f), 16f, 16f, 1.0f, MeleeType.Katana);
            b.spawnA = b.CreateSpawnPoint("Spawn_A", new Vector3(0f, 0.1f, -20f), 0f);
            b.spawnB = b.CreateSpawnPoint("Spawn_B", new Vector3(0f, 0.1f, 20f), 180f);
        }

        private static void BuildSkateBowl(ArenaMapBuilder b)
        {
            b.groundAccelScale = 1.22f;
            b.groundFrictionScale = 0.78f;
            b.environmentTag = "4-SIDED SURF BOWL (1.22x)";
            ArenaExtraMaps.BuildWalledEnclosure(b, 68f, 68f, 16f, new Color(0.08f, 0.06f, 0.12f), new Color(0.92f, 0.90f, 0.98f), new Color(0.48f, 0.28f, 0.58f), new Color(0.18f, 0.08f, 0.28f));
            b.CreateSurfRamp("Bowl_W", new Vector3(-28f, 0f, 0f), 9f, 6.2f, 44f, true);
            b.CreateSurfRamp("Bowl_E", new Vector3(28f, 0f, 0f), 9f, 6.2f, 44f, false);
            b.CreateWedge("Bowl_S", new Vector3(0f, 0f, -28f), new Vector3(44f, 6.2f, 9f), 180f, b._rampMat);
            b.CreateWedge("Bowl_N", new Vector3(0f, 0f, 28f), new Vector3(44f, 6.2f, 9f), 0f, b._rampMat);
            b.CreateBox("Funbox", new Vector3(0f, 1.4f, 0f), new Vector3(14f, 2.8f, 12f), b._accentMat, new Vector2(3f, 3f));
            b.CreateWedge("FunRampS", new Vector3(0f, 0f, -9.5f), new Vector3(8f, 2.8f, 7f), 0f, b._rampMat);
            b.CreateWedge("FunRampN", new Vector3(0f, 0f, 9.5f), new Vector3(8f, 2.8f, 7f), 180f, b._rampMat);

            b.CreatePickup("P_Rail", new Vector3(0f, 4.0f, 0f), PickupType.Weapon, WeaponSlot.Railgun);
            b.CreateMeleePickup("P_Katana", new Vector3(-4f, 4.0f, 0f), MeleeType.Katana);
            b.CreatePickup("P_Quad", new Vector3(4f, 4.0f, 0f), PickupType.QuadDamage, WeaponSlot.Pistol, 1);
            b.CreatePickup("P_RocketW", new Vector3(-16f, 1.0f, 0f), PickupType.Weapon, WeaponSlot.RocketLauncher);
            b.CreatePickup("P_RocketE", new Vector3(16f, 1.0f, 0f), PickupType.Weapon, WeaponSlot.RocketLauncher);
            b.CreatePickup("P_ShotS", new Vector3(-12f, 1.0f, -15f), PickupType.Weapon, WeaponSlot.Shotgun);
            b.CreatePickup("P_ShotN", new Vector3(12f, 1.0f, 15f), PickupType.Weapon, WeaponSlot.Shotgun);
            b.CreatePickup("P_SMG_NW", new Vector3(-12f, 1.0f, 15f), PickupType.Weapon, WeaponSlot.SMG);
            b.CreatePickup("P_SMG_SE", new Vector3(12f, 1.0f, -15f), PickupType.Weapon, WeaponSlot.SMG);
            b.CreatePickup("P_Disc", new Vector3(-16f, 1.0f, -7f), PickupType.Weapon, WeaponSlot.DiscLauncher);
            b.CreatePickup("P_Light", new Vector3(16f, 1.0f, 7f), PickupType.Weapon, WeaponSlot.LightningGun);
            b.CreatePickup("P_Mega", new Vector3(-16f, 1.0f, 7f), PickupType.MegaArmor, WeaponSlot.Pistol, 100);
            b.CreatePickup("P_HP_S", new Vector3(0f, 1.0f, -18f), PickupType.Health, WeaponSlot.Pistol, 25);
            b.CreatePickup("P_HP_N", new Vector3(0f, 1.0f, 18f), PickupType.Health, WeaponSlot.Pistol, 25);
            b.spawnA = b.CreateSpawnPoint("Spawn_A", new Vector3(-16f, 0.1f, -18f), 30f);
            b.spawnB = b.CreateSpawnPoint("Spawn_B", new Vector3(16f, 0.1f, 18f), -150f);
        }

        private static void BuildNeonBridge(ArenaMapBuilder b)
        {
            b.environmentTag = "HIGH-ALTITUDE SPAN BRIDGE";
            b.ConfigureAtmosphere(new Color(0.04f, 0.06f, 0.14f), 36f, 140f);
            b.CreateMaterials(new Color(0.86f, 0.90f, 1f), new Color(0.28f, 0.40f, 0.72f), new Color(0.10f, 0.18f, 0.36f));
            ArenaExtraMaps.AddHazardPlane(b, -10f, 175f, null, "DEEP GORGE", "BRIDGE FALL");

            b.CreateBox("Span_Deck", new Vector3(0f, -0.5f, 0f), new Vector3(12f, 1f, 84f), b._floorMat, new Vector2(3f, 20f));
            b.CreateBox("TowerBase_S", new Vector3(0f, 2.4f, -16f), new Vector3(22f, 0.8f, 8f), b._accentMat, new Vector2(5f, 2f));
            b.CreateBox("TowerBase_N", new Vector3(0f, 2.4f, 16f), new Vector3(22f, 0.8f, 8f), b._accentMat, new Vector2(5f, 2f));
            b.CreateBox("Cat_W", new Vector3(-11f, 0.4f, 0f), new Vector3(5f, 0.7f, 44f), b._accentMat, new Vector2(1f, 10f));
            b.CreateBox("Cat_E", new Vector3(11f, 0.4f, 0f), new Vector3(5f, 0.7f, 44f), b._accentMat, new Vector2(1f, 10f));
            b.CreateBox("Spur_W", new Vector3(-7.5f, 0.1f, 0f), new Vector3(4f, 0.6f, 6f), b._wallMat, new Vector2(1f, 2f));
            b.CreateBox("Spur_E", new Vector3(7.5f, 0.1f, 0f), new Vector3(4f, 0.6f, 6f), b._wallMat, new Vector2(1f, 2f));
            b.CreateJumpPad("SpanPad_S", new Vector3(0f, 0.1f, -24f), new Vector3(0f, 14f, 8f));
            b.CreateJumpPad("SpanPad_N", new Vector3(0f, 0.1f, 24f), new Vector3(0f, 14f, -8f));

            b.CreatePickup("P_Rail", new Vector3(0f, 1.3f, 0f), PickupType.Weapon, WeaponSlot.Railgun);
            b.CreateMeleePickup("P_Katana", new Vector3(0f, 1.3f, -4.5f), MeleeType.Katana);
            b.CreatePickup("P_Disc", new Vector3(0f, 1.3f, 4.5f), PickupType.Weapon, WeaponSlot.DiscLauncher);
            b.CreatePickup("P_RocketW", new Vector3(-11f, 1.8f, 0f), PickupType.Weapon, WeaponSlot.RocketLauncher);
            b.CreatePickup("P_RocketE", new Vector3(11f, 1.8f, 0f), PickupType.Weapon, WeaponSlot.RocketLauncher);
            b.CreatePickup("P_Quad", new Vector3(11f, 1.8f, -12f), PickupType.QuadDamage, WeaponSlot.Pistol, 1);
            b.CreatePickup("P_Mega", new Vector3(-11f, 1.8f, 12f), PickupType.MegaArmor, WeaponSlot.Pistol, 100);
            b.CreatePickup("P_ShotS", new Vector3(0f, 3.6f, -16f), PickupType.Weapon, WeaponSlot.Shotgun);
            b.CreatePickup("P_ShotN", new Vector3(0f, 3.6f, 16f), PickupType.Weapon, WeaponSlot.Shotgun);
            b.CreatePickup("P_HP_S", new Vector3(0f, 1.2f, -31f), PickupType.Health, WeaponSlot.Pistol, 25);
            b.CreatePickup("P_HP_N", new Vector3(0f, 1.2f, 31f), PickupType.Health, WeaponSlot.Pistol, 25);
            b.spawnA = b.CreateSpawnPoint("Spawn_A", new Vector3(0f, 0.1f, -38f), 0f);
            b.spawnB = b.CreateSpawnPoint("Spawn_B", new Vector3(0f, 0.1f, 38f), 180f);
        }

        private static void BuildMirrorHall(ArenaMapBuilder b)
        {
            b.environmentTag = "PRISM CRYSTAL SANCTUM";
            ArenaExtraMaps.BuildWalledEnclosure(b, 58f, 62f, 18f, new Color(0.06f, 0.08f, 0.14f), new Color(0.88f, 0.94f, 1f), new Color(0.32f, 0.62f, 0.84f), new Color(0.10f, 0.30f, 0.45f));
            Material prismMat = ProceduralTextures.CreateRetroMaterial(
                new Color(0.45f, 0.92f, 1f), ProceduralTextures.SolidWhite, Vector2.one, new Color(0.14f, 0.45f, 0.62f), 0.3f);

            for (int x = -12; x <= 12; x += 12)
            {
                if (x == 0) continue;
                for (int z = -12; z <= 12; z += 12)
                    b.CreateBox($"Prism_{x}_{z}", new Vector3(x, 3.2f, z), new Vector3(2.4f, 6.4f, 2.4f), prismMat, Vector2.one);
            }
            b.CreateDestructibleBridge("PrismBridge_C", new Vector3(0f, 4.6f, 0f), new Vector3(14f, 0.45f, 20f));
            b.CreateJumpPad("MirPad_W", new Vector3(-16f, 0.1f, 0f), new Vector3(6f, 16.5f, 0f));
            b.CreateJumpPad("MirPad_E", new Vector3(16f, 0.1f, 0f), new Vector3(-6f, 16.5f, 0f));
            ArenaExtraMaps.AddStandardArenaPickups(b, new Vector3(0f, 5.8f, 0f), 19f, 22f, 1.0f, MeleeType.Katana);
            b.spawnA = b.CreateSpawnPoint("Spawn_A", new Vector3(0f, 0.1f, -26f), 0f);
            b.spawnB = b.CreateSpawnPoint("Spawn_B", new Vector3(0f, 0.1f, 26f), 180f);
        }

        private static void BuildSubZeroDam(ArenaMapBuilder b)
        {
            b.groundFrictionScale = 0.18f;
            b.groundAccelScale = 0.72f;
            b.environmentTag = "SLICK ICE SPILLWAY (0.18x)";
            ArenaExtraMaps.BuildWalledEnclosure(b, 60f, 72f, 20f, new Color(0.06f, 0.11f, 0.20f), new Color(0.76f, 0.92f, 1f), new Color(0.32f, 0.66f, 0.88f), new Color(0.08f, 0.26f, 0.42f));
            b.CreateBox("DamCrest_N", new Vector3(0f, 2.4f, 20f), new Vector3(58f, 4.8f, 18f), b._accentMat, new Vector2(12f, 4f));
            b.CreateWedge("Spillway_L", new Vector3(-14f, 0f, 3f), new Vector3(14f, 4.8f, 16f), 0f, b._rampMat);
            b.CreateWedge("Spillway_R", new Vector3(14f, 0f, 3f), new Vector3(14f, 4.8f, 16f), 0f, b._rampMat);
            b.CreateBox("PowerPier_S", new Vector3(0f, 1.2f, -16f), new Vector3(16f, 2.4f, 10f), b._wallMat, new Vector2(4f, 2f));
            b.CreateJumpPad("Dam_PadS", new Vector3(0f, 0.1f, -8f), new Vector3(0f, 18f, 11f));
            b.CreateJumpPad("Dam_PadN", new Vector3(0f, 4.9f, 13f), new Vector3(0f, 13f, -15f));
            b.CreatePickup("P_Rail", new Vector3(0f, 6.0f, 16f), PickupType.Weapon, WeaponSlot.Railgun);
            b.CreatePickup("P_RocketW", new Vector3(-18f, 1.0f, -18f), PickupType.Weapon, WeaponSlot.RocketLauncher);
            b.CreatePickup("P_RocketE", new Vector3(18f, 1.0f, -18f), PickupType.Weapon, WeaponSlot.RocketLauncher);
            b.CreatePickup("P_Quad", new Vector3(0f, 3.6f, -16f), PickupType.QuadDamage, WeaponSlot.Pistol, 1);
            b.CreatePickup("P_Mega", new Vector3(-18f, 6.0f, 20f), PickupType.MegaArmor, WeaponSlot.Pistol, 100);
            b.CreateMeleePickup("P_Katana", new Vector3(0f, 1.0f, 0f), MeleeType.Katana);
            b.CreatePickup("P_Shot_S", new Vector3(-8f, 1.0f, -24f), PickupType.Weapon, WeaponSlot.Shotgun);
            b.CreatePickup("P_SMG_N", new Vector3(14f, 6.0f, 22f), PickupType.Weapon, WeaponSlot.SMG);
            b.spawnA = b.CreateSpawnPoint("Spawn_A", new Vector3(0f, 0.1f, -30f), 0f);
            b.spawnB = b.CreateSpawnPoint("Spawn_B", new Vector3(0f, 5.0f, 28f), 180f);
        }

        private static void BuildCargoYard(ArenaMapBuilder b)
        {
            b.environmentTag = "CARGO CONTAINER YARD";
            ArenaExtraMaps.BuildWalledEnclosure(b, 64f, 64f, 18f, new Color(0.06f, 0.07f, 0.08f), new Color(0.80f, 0.82f, 0.84f), new Color(0.45f, 0.34f, 0.22f), new Color(0.18f, 0.10f, 0.04f));
            Material redBox = ProceduralTextures.CreateRetroMaterial(new Color(0.72f, 0.22f, 0.20f), ProceduralTextures.GridWall, Vector2.one, Color.black, 0f);
            Material blueBox = ProceduralTextures.CreateRetroMaterial(new Color(0.20f, 0.42f, 0.68f), ProceduralTextures.GridWall, Vector2.one, Color.black, 0f);

            b.CreateBox("Crate_SW", new Vector3(-12f, 1.8f, -12f), new Vector3(10f, 3.6f, 5f), redBox, new Vector2(3f, 1f));
            b.CreateBox("Crate_NE", new Vector3(12f, 1.8f, 12f), new Vector3(10f, 3.6f, 5f), redBox, new Vector2(3f, 1f));
            b.CreateBox("Crate_NW", new Vector3(-12f, 1.8f, 12f), new Vector3(5f, 3.6f, 10f), blueBox, new Vector2(1f, 3f));
            b.CreateBox("Crate_SE", new Vector3(12f, 1.8f, -12f), new Vector3(5f, 3.6f, 10f), blueBox, new Vector2(1f, 3f));
            b.CreateBox("Crate_Center", new Vector3(0f, 1.8f, 0f), new Vector3(6f, 3.6f, 6f), b._wallMat, new Vector2(2f, 2f));

            GameObject crane = b.CreateBox("OverheadCrane", new Vector3(-10f, 6.2f, 0f), new Vector3(8f, 0.8f, 12f), b._accentMat, new Vector2(2f, 3f));
            crane.AddComponent<MovingPlatform>().moveOffset = new Vector3(20f, 0f, 0f);
            b.CreatePickup("CY_RailCrane", new Vector3(0f, 1.25f, 0f), PickupType.Weapon, WeaponSlot.Railgun, 1, crane.transform);

            b.CreateJumpPad("CY_PadW", new Vector3(-20f, 0.1f, 0f), new Vector3(4f, 17f, 0f));
            b.CreateJumpPad("CY_PadE", new Vector3(20f, 0.1f, 0f), new Vector3(-4f, 17f, 0f));
            b.CreatePickup("P_Rail", new Vector3(0f, 4.9f, 0f), PickupType.Weapon, WeaponSlot.Railgun);
            b.CreateMeleePickup("P_Hammer", new Vector3(0f, 1.0f, -7.5f), MeleeType.Hammer);
            b.CreatePickup("P_RocketW", new Vector3(-20f, 1.0f, 0f), PickupType.Weapon, WeaponSlot.RocketLauncher);
            b.CreatePickup("P_RocketE", new Vector3(20f, 1.0f, 0f), PickupType.Weapon, WeaponSlot.RocketLauncher);
            b.CreatePickup("P_ShotS", new Vector3(-12f, 4.9f, -12f), PickupType.Weapon, WeaponSlot.Shotgun);
            b.CreatePickup("P_ShotN", new Vector3(12f, 4.9f, 12f), PickupType.Weapon, WeaponSlot.Shotgun);
            b.CreatePickup("P_SMG_NW", new Vector3(-12f, 4.9f, 12f), PickupType.Weapon, WeaponSlot.SMG);
            b.CreatePickup("P_SMG_SE", new Vector3(12f, 4.9f, -12f), PickupType.Weapon, WeaponSlot.SMG);
            b.CreatePickup("P_Quad", new Vector3(0f, 1.0f, 7.5f), PickupType.QuadDamage, WeaponSlot.Pistol, 1);
            b.CreatePickup("P_Mega", new Vector3(-16f, 1.0f, 0f), PickupType.MegaArmor, WeaponSlot.Pistol, 100);
            b.CreatePickup("P_HP_S", new Vector3(0f, 1.0f, -20f), PickupType.Health, WeaponSlot.Pistol, 25);
            b.CreatePickup("P_HP_N", new Vector3(0f, 1.0f, 20f), PickupType.Health, WeaponSlot.Pistol, 25);
            b.spawnA = b.CreateSpawnPoint("Spawn_A", new Vector3(0f, 0.1f, -26f), 0f);
            b.spawnB = b.CreateSpawnPoint("Spawn_B", new Vector3(0f, 0.1f, 26f), 180f);
        }

        private static void BuildRooftopRun(ArenaMapBuilder b)
        {
            b.environmentTag = "NIGHT SKYSCRAPER ROOFS";
            b.ConfigureAtmosphere(new Color(0.03f, 0.04f, 0.09f), 34f, 130f);
            b.CreateMaterials(new Color(0.45f, 0.48f, 0.54f), new Color(0.24f, 0.34f, 0.48f), new Color(0.08f, 0.18f, 0.32f));
            ArenaExtraMaps.AddHazardPlane(b, -12f, 160f, null, "CITY STREETS", "ROOFTOP FALL");

            b.CreateBox("Roof_S", new Vector3(0f, -0.5f, -18f), new Vector3(36f, 1f, 22f), b._floorMat, new Vector2(9f, 5f));
            b.CreateBox("Roof_N", new Vector3(0f, -0.5f, 18f), new Vector3(36f, 1f, 22f), b._floorMat, new Vector2(9f, 5f));
            b.CreateBox("HVAC_S", new Vector3(-8f, 1.2f, -15f), new Vector3(4.5f, 2.4f, 4.5f), b._wallMat, Vector2.one);
            b.CreateBox("HVAC_N", new Vector3(8f, 1.2f, 15f), new Vector3(4.5f, 2.4f, 4.5f), b._wallMat, Vector2.one);
            b.CreateDestructibleBridge("RoofGlass_W", new Vector3(-11f, 0.1f, 0f), new Vector3(5f, 0.4f, 14f));
            b.CreateDestructibleBridge("RoofGlass_E", new Vector3(11f, 0.1f, 0f), new Vector3(5f, 0.4f, 14f));
            b.CreateBox("RoofCenterSpan", new Vector3(0f, 0.3f, 0f), new Vector3(6f, 0.8f, 16f), b._accentMat, new Vector2(2f, 4f));
            b.CreateJumpPad("RR_PadS", new Vector3(8f, 0.1f, -10f), new Vector3(-2f, 15f, 13f));
            b.CreateJumpPad("RR_PadN", new Vector3(-8f, 0.1f, 10f), new Vector3(2f, 15f, -13f));
            b.CreatePickup("P_Rail", new Vector3(0f, 1.6f, 0f), PickupType.Weapon, WeaponSlot.Railgun);
            b.CreateMeleePickup("P_Katana", new Vector3(0f, 1.6f, -4.5f), MeleeType.Katana);
            b.CreatePickup("P_Quad", new Vector3(0f, 1.6f, 4.5f), PickupType.QuadDamage, WeaponSlot.Pistol, 1);
            b.CreatePickup("P_RocketW", new Vector3(-14f, 1.1f, -18f), PickupType.Weapon, WeaponSlot.RocketLauncher);
            b.CreatePickup("P_RocketE", new Vector3(14f, 1.1f, 18f), PickupType.Weapon, WeaponSlot.RocketLauncher);
            b.CreatePickup("P_ShotS", new Vector3(12f, 1.1f, -18f), PickupType.Weapon, WeaponSlot.Shotgun);
            b.CreatePickup("P_ShotN", new Vector3(-12f, 1.1f, 18f), PickupType.Weapon, WeaponSlot.Shotgun);
            b.spawnA = b.CreateSpawnPoint("Spawn_A", new Vector3(0f, 0.1f, -24f), 0f);
            b.spawnB = b.CreateSpawnPoint("Spawn_B", new Vector3(0f, 0.1f, 24f), 180f);
        }

        private static void BuildGravWell(ArenaMapBuilder b)
        {
            b.gravityScale = 0.52f;
            b.environmentTag = "ULTRA LOW-G SINGULARITY (0.52x)";
            ArenaExtraMaps.BuildWalledEnclosure(b, 66f, 66f, 26f, new Color(0.04f, 0.02f, 0.10f), new Color(0.86f, 0.84f, 1f), new Color(0.42f, 0.24f, 0.68f), new Color(0.20f, 0.08f, 0.42f));
            b.CreateBox("GW_Ring1", new Vector3(0f, 3.0f, 0f), new Vector3(28f, 0.8f, 28f), b._accentMat, new Vector2(6f, 6f));
            b.CreateBox("GW_Ring2", new Vector3(0f, 7.2f, 0f), new Vector3(14f, 0.8f, 14f), b._wallMat, new Vector2(3f, 3f));
            b.CreateJumpPad("GW_PadS", new Vector3(0f, 0.1f, -20f), new Vector3(0f, 14f, 8f));
            b.CreateJumpPad("GW_PadN", new Vector3(0f, 0.1f, 20f), new Vector3(0f, 14f, -8f));
            b.CreateJumpPad("GW_PadW", new Vector3(-20f, 0.1f, 0f), new Vector3(8f, 14f, 0f));
            b.CreateJumpPad("GW_PadE", new Vector3(20f, 0.1f, 0f), new Vector3(-8f, 14f, 0f));
            ArenaExtraMaps.AddStandardArenaPickups(b, new Vector3(0f, 8.5f, 0f), 22f, 22f, 1.0f, MeleeType.Katana);
            b.spawnA = b.CreateSpawnPoint("Spawn_A", new Vector3(0f, 0.1f, -28f), 0f);
            b.spawnB = b.CreateSpawnPoint("Spawn_B", new Vector3(0f, 0.1f, 28f), 180f);
        }

        private static void BuildTrainTrack(ArenaMapBuilder b)
        {
            b.environmentTag = "TWIN MAGLEV SHUTTLES";
            ArenaExtraMaps.BuildWalledEnclosure(b, 60f, 72f, 16f, new Color(0.05f, 0.07f, 0.10f), new Color(0.84f, 0.88f, 0.94f), new Color(0.28f, 0.40f, 0.56f), new Color(0.08f, 0.20f, 0.34f));
            b.CreateBox("CenterIsland", new Vector3(0f, 1.0f, 0f), new Vector3(10f, 2f, 44f), b._accentMat, new Vector2(3f, 10f));
            GameObject tW = b.CreateBox("Maglev_W", new Vector3(-13f, 1.4f, -20f), new Vector3(6f, 2.8f, 14f), b._wallMat, new Vector2(2f, 4f));
            MovingPlatform mw = tW.AddComponent<MovingPlatform>();
            mw.moveOffset = new Vector3(0f, 0f, 40f);
            mw.cycleSpeed = 0.28f;
            GameObject tE = b.CreateBox("Maglev_E", new Vector3(13f, 1.4f, 20f), new Vector3(6f, 2.8f, 14f), b._wallMat, new Vector2(2f, 4f));
            MovingPlatform me = tE.AddComponent<MovingPlatform>();
            me.moveOffset = new Vector3(0f, 0f, -40f);
            me.cycleSpeed = 0.28f;

            b.CreateTeleporterPair("MagPortal", new Vector3(-22f, 0f, 0f), 90f, new Vector3(22f, 0f, 0f), -90f, new Color(0.25f, 0.9f, 1f));
            b.CreateJumpPad("TT_PadS", new Vector3(0f, 2.1f, -14f), new Vector3(0f, 13f, 10f));
            b.CreateJumpPad("TT_PadN", new Vector3(0f, 2.1f, 14f), new Vector3(0f, 13f, -10f));
            b.CreatePickup("P_Rail", new Vector3(0f, 3.3f, 0f), PickupType.Weapon, WeaponSlot.Railgun);
            b.CreateMeleePickup("P_Katana", new Vector3(0f, 3.3f, -4f), MeleeType.Katana);
            b.CreatePickup("P_Quad", new Vector3(0f, 3.3f, 4f), PickupType.QuadDamage, WeaponSlot.Pistol, 1);
            b.CreatePickup("P_RocketW", new Vector3(-22f, 1.0f, -16f), PickupType.Weapon, WeaponSlot.RocketLauncher);
            b.CreatePickup("P_RocketE", new Vector3(22f, 1.0f, 16f), PickupType.Weapon, WeaponSlot.RocketLauncher);
            b.CreatePickup("P_ShotS", new Vector3(-16f, 1.0f, -24f), PickupType.Weapon, WeaponSlot.Shotgun);
            b.CreatePickup("P_ShotN", new Vector3(16f, 1.0f, 24f), PickupType.Weapon, WeaponSlot.Shotgun);
            b.spawnA = b.CreateSpawnPoint("Spawn_A", new Vector3(0f, 0.1f, -29f), 0f);
            b.spawnB = b.CreateSpawnPoint("Spawn_B", new Vector3(0f, 0.1f, 29f), 180f);
        }

        private static void BuildTrenchWar(ArenaMapBuilder b)
        {
            b.environmentTag = "TRENCHES & BUNKER RIDGES";
            ArenaExtraMaps.BuildWalledEnclosure(b, 60f, 66f, 16f, new Color(0.08f, 0.07f, 0.05f), new Color(0.76f, 0.72f, 0.64f), new Color(0.42f, 0.36f, 0.26f), new Color(0.16f, 0.12f, 0.04f));
            b.CreateBox("Ridge_S", new Vector3(0f, 1.3f, -15f), new Vector3(44f, 2.6f, 6f), b._accentMat, new Vector2(10f, 2f));
            b.CreateBox("Ridge_N", new Vector3(0f, 1.3f, 15f), new Vector3(44f, 2.6f, 6f), b._accentMat, new Vector2(10f, 2f));
            b.CreateBox("NoMansBunk_C", new Vector3(0f, 1.2f, 0f), new Vector3(10f, 2.4f, 8f), b._wallMat, new Vector2(3f, 2f));
            b.CreateWedge("TR_RampS", new Vector3(-8f, 0f, -19.5f), new Vector3(5f, 2.6f, 4f), 0f, b._rampMat);
            b.CreateWedge("TR_RampN", new Vector3(8f, 0f, 19.5f), new Vector3(5f, 2.6f, 4f), 180f, b._rampMat);
            b.CreateJumpPad("TR_Pad_W", new Vector3(-16f, 0.1f, 0f), new Vector3(6f, 14f, 0f));
            b.CreateJumpPad("TR_Pad_E", new Vector3(16f, 0.1f, 0f), new Vector3(-6f, 14f, 0f));
            b.CreatePickup("P_Rail", new Vector3(0f, 3.6f, 0f), PickupType.Weapon, WeaponSlot.Railgun);
            b.CreateMeleePickup("P_Hammer", new Vector3(-3f, 3.6f, 0f), MeleeType.Hammer);
            b.CreatePickup("P_Quad", new Vector3(3f, 3.6f, 0f), PickupType.QuadDamage, WeaponSlot.Pistol, 1);
            b.CreatePickup("P_RocketW", new Vector3(-20f, 1.0f, 0f), PickupType.Weapon, WeaponSlot.RocketLauncher);
            b.CreatePickup("P_RocketE", new Vector3(20f, 1.0f, 0f), PickupType.Weapon, WeaponSlot.RocketLauncher);
            b.CreatePickup("P_ShotS", new Vector3(-11f, 1.0f, -22f), PickupType.Weapon, WeaponSlot.Shotgun);
            b.CreatePickup("P_ShotN", new Vector3(11f, 1.0f, 22f), PickupType.Weapon, WeaponSlot.Shotgun);
            b.CreatePickup("P_SMG_NW", new Vector3(-11f, 1.0f, 22f), PickupType.Weapon, WeaponSlot.SMG);
            b.CreatePickup("P_SMG_SE", new Vector3(11f, 1.0f, -22f), PickupType.Weapon, WeaponSlot.SMG);
            b.CreatePickup("P_Light", new Vector3(0f, 1.0f, -8f), PickupType.Weapon, WeaponSlot.LightningGun);
            b.CreatePickup("P_Disc", new Vector3(0f, 1.0f, 8f), PickupType.Weapon, WeaponSlot.DiscLauncher);
            b.CreatePickup("P_Mega", new Vector3(-12f, 1.0f, 0f), PickupType.MegaArmor, WeaponSlot.Pistol, 100);
            b.CreatePickup("P_HP_S", new Vector3(0f, 1.0f, -23f), PickupType.Health, WeaponSlot.Pistol, 25);
            b.CreatePickup("P_HP_N", new Vector3(0f, 1.0f, 23f), PickupType.Health, WeaponSlot.Pistol, 25);
            b.spawnA = b.CreateSpawnPoint("Spawn_A", new Vector3(0f, 0.1f, -27f), 0f);
            b.spawnB = b.CreateSpawnPoint("Spawn_B", new Vector3(0f, 0.1f, 27f), 180f);
        }

        private static void BuildHexArena(ArenaMapBuilder b)
        {
            b.environmentTag = "HONEYCOMB BALCONY DOME";
            ArenaExtraMaps.BuildWalledEnclosure(b, 64f, 64f, 18f, new Color(0.06f, 0.05f, 0.09f), new Color(0.88f, 0.86f, 0.94f), new Color(0.38f, 0.30f, 0.56f), new Color(0.16f, 0.10f, 0.28f));
            for (int i = 0; i < 6; i++)
            {
                float rad = i * Mathf.PI / 3f;
                Vector3 p = new Vector3(Mathf.Cos(rad) * 14f, 2.8f, Mathf.Sin(rad) * 14f);
                b.CreateBox($"HexPil_{i}", p, new Vector3(2.8f, 5.6f, 2.8f), b._wallMat, Vector2.one);
            }
            b.CreateSurfRamp("HexSurf_W", new Vector3(-26f, 0f, 0f), 6f, 5.4f, 36f, true);
            b.CreateSurfRamp("HexSurf_E", new Vector3(26f, 0f, 0f), 6f, 5.4f, 36f, false);
            b.CreateBox("HexDais", new Vector3(0f, 0.9f, 0f), new Vector3(10f, 1.8f, 10f), b._accentMat, new Vector2(3f, 3f));
            b.CreateJumpPad("Hex_PadS", new Vector3(0f, 0.1f, -18f), new Vector3(0f, 15f, 9f));
            b.CreateJumpPad("Hex_PadN", new Vector3(0f, 0.1f, 18f), new Vector3(0f, 15f, -9f));
            b.CreatePickup("P_Rail", new Vector3(0f, 2.9f, 0f), PickupType.Weapon, WeaponSlot.Railgun);
            b.CreateMeleePickup("P_Hammer", new Vector3(0f, 2.9f, -3.5f), MeleeType.Hammer);
            b.CreatePickup("P_Quad", new Vector3(0f, 2.9f, 3.5f), PickupType.QuadDamage, WeaponSlot.Pistol, 1);
            b.CreatePickup("P_RocketW", new Vector3(-19f, 1.0f, 0f), PickupType.Weapon, WeaponSlot.RocketLauncher);
            b.CreatePickup("P_RocketE", new Vector3(19f, 1.0f, 0f), PickupType.Weapon, WeaponSlot.RocketLauncher);
            b.CreatePickup("P_ShotS", new Vector3(-9f, 1.0f, -14f), PickupType.Weapon, WeaponSlot.Shotgun);
            b.CreatePickup("P_ShotN", new Vector3(9f, 1.0f, 14f), PickupType.Weapon, WeaponSlot.Shotgun);
            b.CreatePickup("P_SMG_NW", new Vector3(-9f, 1.0f, 14f), PickupType.Weapon, WeaponSlot.SMG);
            b.CreatePickup("P_SMG_SE", new Vector3(9f, 1.0f, -14f), PickupType.Weapon, WeaponSlot.SMG);
            b.CreatePickup("P_Light", new Vector3(-8f, 1.0f, 0f), PickupType.Weapon, WeaponSlot.LightningGun);
            b.CreatePickup("P_Disc", new Vector3(8f, 1.0f, 0f), PickupType.Weapon, WeaponSlot.DiscLauncher);
            b.CreatePickup("P_Mega", new Vector3(-16f, 1.0f, 8f), PickupType.MegaArmor, WeaponSlot.Pistol, 100);
            b.CreatePickup("P_HP_S", new Vector3(0f, 1.0f, -22f), PickupType.Health, WeaponSlot.Pistol, 25);
            b.CreatePickup("P_HP_N", new Vector3(0f, 1.0f, 22f), PickupType.Health, WeaponSlot.Pistol, 25);
            b.spawnA = b.CreateSpawnPoint("Spawn_A", new Vector3(0f, 0.1f, -26f), 0f);
            b.spawnB = b.CreateSpawnPoint("Spawn_B", new Vector3(0f, 0.1f, 26f), 180f);
        }

        private static void BuildObsidianSpire(ArenaMapBuilder b)
        {
            b.environmentTag = "VOLCANIC MONOLITH ABYSS";
            b.ConfigureAtmosphere(new Color(0.08f, 0.03f, 0.06f), 32f, 125f);
            b.CreateMaterials(new Color(0.28f, 0.26f, 0.34f), new Color(0.46f, 0.16f, 0.32f), new Color(0.26f, 0.05f, 0.18f));
            ArenaExtraMaps.AddHazardPlane(b, -10f, 160f, null, "OBSIDIAN ABYSS", "SPIRE FALL");

            b.CreateBox("Obs_S", new Vector3(0f, -0.5f, -24f), new Vector3(18f, 1f, 12f), b._floorMat, new Vector2(4f, 3f));
            b.CreateBox("Obs_N", new Vector3(0f, -0.5f, 24f), new Vector3(18f, 1f, 12f), b._floorMat, new Vector2(4f, 3f));
            b.CreateBox("Obs_Base", new Vector3(0f, 0.8f, 0f), new Vector3(18f, 1.6f, 18f), b._floorMat, new Vector2(4f, 4f));
            b.CreateBox("Obs_Peak", new Vector3(0f, 3.8f, 0f), new Vector3(8f, 1f, 8f), b._accentMat, new Vector2(2f, 2f));
            b.CreateBox("Obs_SpanS", new Vector3(0f, 0.2f, -13f), new Vector3(6f, 0.8f, 12f), b._wallMat, new Vector2(2f, 3f));
            b.CreateBox("Obs_SpanN", new Vector3(0f, 0.2f, 13f), new Vector3(6f, 0.8f, 12f), b._wallMat, new Vector2(2f, 3f));
            b.CreateJumpPad("ObsPad_S", new Vector3(0f, 1.7f, -7f), new Vector3(0f, 15f, 5f));
            b.CreateJumpPad("ObsPad_N", new Vector3(0f, 1.7f, 7f), new Vector3(0f, 15f, -5f));

            b.CreatePickup("P_Rail", new Vector3(0f, 5.1f, 0f), PickupType.Weapon, WeaponSlot.Railgun);
            b.CreateMeleePickup("P_Katana", new Vector3(-5.5f, 2.7f, 0f), MeleeType.Katana);
            b.CreatePickup("P_Quad", new Vector3(5.5f, 2.7f, 0f), PickupType.QuadDamage, WeaponSlot.Pistol, 1);
            b.CreatePickup("P_RocketW", new Vector3(-6.5f, 2.7f, -5f), PickupType.Weapon, WeaponSlot.RocketLauncher);
            b.CreatePickup("P_RocketE", new Vector3(6.5f, 2.7f, 5f), PickupType.Weapon, WeaponSlot.RocketLauncher);
            b.CreatePickup("P_HP_S", new Vector3(0f, 1.0f, -21f), PickupType.Health, WeaponSlot.Pistol, 25);
            b.CreatePickup("P_HP_N", new Vector3(0f, 1.0f, 21f), PickupType.Health, WeaponSlot.Pistol, 25);
            b.spawnA = b.CreateSpawnPoint("Spawn_A", new Vector3(0f, 0.1f, -26f), 0f);
            b.spawnB = b.CreateSpawnPoint("Spawn_B", new Vector3(0f, 0.1f, 26f), 180f);
        }

        private static void BuildArcadeGrid(ArenaMapBuilder b)
        {
            b.groundAccelScale = 1.30f;
            b.environmentTag = "TRON LIGHT-GRID (1.30x ACCEL)";
            ArenaExtraMaps.BuildWalledEnclosure(b, 64f, 64f, 14f, new Color(0.02f, 0.04f, 0.09f), new Color(0.18f, 0.34f, 0.44f), new Color(0.14f, 0.72f, 0.92f), new Color(0.10f, 0.48f, 0.68f));
            Material cyanFin = ProceduralTextures.CreateRetroMaterial(new Color(0.18f, 0.92f, 1f), ProceduralTextures.SolidWhite, Vector2.one, new Color(0.10f, 0.65f, 0.82f), 0f);
            Material magFin = ProceduralTextures.CreateRetroMaterial(new Color(1f, 0.24f, 0.82f), ProceduralTextures.SolidWhite, Vector2.one, new Color(0.75f, 0.12f, 0.55f), 0f);

            b.CreateBox("Fin_S1", new Vector3(-12f, 1.8f, -14f), new Vector3(12f, 3.6f, 0.6f), cyanFin, Vector2.one);
            b.CreateBox("Fin_N1", new Vector3(12f, 1.8f, 14f), new Vector3(12f, 3.6f, 0.6f), magFin, Vector2.one);
            b.CreateBox("Fin_W1", new Vector3(-14f, 1.8f, 8f), new Vector3(0.6f, 3.6f, 14f), cyanFin, Vector2.one);
            b.CreateBox("Fin_E1", new Vector3(14f, 1.8f, -8f), new Vector3(0.6f, 3.6f, 14f), magFin, Vector2.one);
            b.CreateJumpPad("AG_PadSW", new Vector3(-20f, 0.1f, -20f), new Vector3(8f, 14f, 8f));
            b.CreateJumpPad("AG_PadNE", new Vector3(20f, 0.1f, 20f), new Vector3(-8f, 14f, -8f));
            ArenaExtraMaps.AddStandardArenaPickups(b, new Vector3(0f, 1.2f, 0f), 20f, 20f, 1.1f, MeleeType.Katana);
            b.spawnA = b.CreateSpawnPoint("Spawn_A", new Vector3(0f, 0.1f, -26f), 0f);
            b.spawnB = b.CreateSpawnPoint("Spawn_B", new Vector3(0f, 0.1f, 26f), 180f);
        }

        private static void BuildVerticalSilo(ArenaMapBuilder b)
        {
            b.gravityScale = 0.82f;
            b.environmentTag = "HELIX MISSILE SILO (0.82x)";
            ArenaExtraMaps.BuildWalledEnclosure(b, 44f, 44f, 28f, new Color(0.05f, 0.06f, 0.08f), new Color(0.82f, 0.84f, 0.88f), new Color(0.36f, 0.38f, 0.44f), new Color(0.18f, 0.12f, 0.06f));
            b.CreateBox("SiloPlat_1", new Vector3(-13f, 3.0f, -10f), new Vector3(10f, 0.8f, 10f), b._accentMat, new Vector2(2f, 2f));
            b.CreateBox("SiloPlat_2", new Vector3(13f, 5.5f, -10f), new Vector3(10f, 0.8f, 10f), b._accentMat, new Vector2(2f, 2f));
            b.CreateBox("SiloPlat_3", new Vector3(13f, 8.0f, 10f), new Vector3(10f, 0.8f, 10f), b._accentMat, new Vector2(2f, 2f));
            b.CreateBox("SiloPlat_4", new Vector3(-13f, 10.5f, 10f), new Vector3(10f, 0.8f, 10f), b._accentMat, new Vector2(2f, 2f));
            b.CreateBox("SiloCrown", new Vector3(0f, 12.2f, 0f), new Vector3(9f, 0.8f, 9f), b._wallMat, new Vector2(2f, 2f));
            b.CreateJumpPad("SiloPad_S", new Vector3(0f, 0.1f, -12f), new Vector3(0f, 20f, 4f));
            b.CreateJumpPad("SiloPad_N", new Vector3(0f, 0.1f, 12f), new Vector3(0f, 20f, -4f));
            ArenaExtraMaps.AddStandardArenaPickups(b, new Vector3(0f, 13.5f, 0f), 14f, 14f, 1.0f, MeleeType.Katana);
            b.spawnA = b.CreateSpawnPoint("Spawn_A", new Vector3(0f, 0.1f, -18f), 0f);
            b.spawnB = b.CreateSpawnPoint("Spawn_B", new Vector3(0f, 0.1f, 18f), 180f);
        }

        private static void BuildBridgeTooFar(ArenaMapBuilder b)
        {
            b.environmentTag = "TWIN VIADUCTS + GLASS SKYWAY";
            b.ConfigureAtmosphere(new Color(0.05f, 0.08f, 0.12f), 34f, 132f);
            b.CreateMaterials(new Color(0.86f, 0.88f, 0.94f), new Color(0.28f, 0.42f, 0.56f), new Color(0.08f, 0.22f, 0.34f));
            ArenaExtraMaps.AddHazardPlane(b, -10f, 165f, null, "GORGE VOID", "VIADUCT FALL");

            b.CreateBox("ViaDock_S", new Vector3(0f, -0.5f, -24f), new Vector3(36f, 1f, 12f), b._floorMat, new Vector2(8f, 3f));
            b.CreateBox("ViaDock_N", new Vector3(0f, -0.5f, 24f), new Vector3(36f, 1f, 12f), b._floorMat, new Vector2(8f, 3f));
            b.CreateBox("Viaduct_W", new Vector3(-13f, -0.3f, 0f), new Vector3(7f, 0.8f, 36f), b._accentMat, new Vector2(2f, 9f));
            b.CreateBox("Viaduct_E", new Vector3(13f, -0.3f, 0f), new Vector3(7f, 0.8f, 36f), b._accentMat, new Vector2(2f, 9f));
            b.CreateDestructibleBridge("CenterSkyGlass", new Vector3(0f, 1.6f, 0f), new Vector3(6f, 0.45f, 34f));
            b.CreateJumpPad("BTF_PadS", new Vector3(0f, 0.1f, -19.5f), new Vector3(0f, 13f, 8f));
            b.CreateJumpPad("BTF_PadN", new Vector3(0f, 0.1f, 19.5f), new Vector3(0f, 13f, -8f));

            b.CreatePickup("P_Rail", new Vector3(0f, 2.8f, 0f), PickupType.Weapon, WeaponSlot.Railgun);
            b.CreatePickup("P_RocketW", new Vector3(-13f, 1.2f, 0f), PickupType.Weapon, WeaponSlot.RocketLauncher);
            b.CreatePickup("P_RocketE", new Vector3(13f, 1.2f, 0f), PickupType.Weapon, WeaponSlot.RocketLauncher);
            b.CreatePickup("P_Quad", new Vector3(13f, 1.2f, -10f), PickupType.QuadDamage, WeaponSlot.Pistol, 1);
            b.CreatePickup("P_Mega", new Vector3(-13f, 1.2f, 10f), PickupType.MegaArmor, WeaponSlot.Pistol, 100);
            b.CreateMeleePickup("P_Katana", new Vector3(0f, 1.0f, -21f), MeleeType.Katana);
            b.spawnA = b.CreateSpawnPoint("Spawn_A", new Vector3(0f, 0.1f, -26.5f), 0f);
            b.spawnB = b.CreateSpawnPoint("Spawn_B", new Vector3(0f, 0.1f, 26.5f), 180f);
        }

        private static void BuildFactoryFloor(ArenaMapBuilder b)
        {
            b.environmentTag = "INDUSTRIAL GANTRIES & PRESSES";
            ArenaExtraMaps.BuildWalledEnclosure(b, 64f, 60f, 18f, new Color(0.07f, 0.06f, 0.04f), new Color(0.76f, 0.74f, 0.70f), new Color(0.46f, 0.34f, 0.18f), new Color(0.24f, 0.14f, 0.04f));
            b.CreateBox("Gantry_W", new Vector3(-20f, 4.4f, 0f), new Vector3(8f, 0.8f, 44f), b._accentMat, new Vector2(2f, 10f));
            b.CreateBox("Gantry_E", new Vector3(20f, 4.4f, 0f), new Vector3(8f, 0.8f, 44f), b._accentMat, new Vector2(2f, 10f));
            b.CreateBox("Gantry_Cross", new Vector3(0f, 4.4f, 0f), new Vector3(32f, 0.8f, 7f), b._wallMat, new Vector2(8f, 2f));
            GameObject press = b.CreateBox("PressShuttle", new Vector3(0f, 1.2f, -10f), new Vector3(10f, 0.8f, 8f), b._accentMat, new Vector2(3f, 2f));
            press.AddComponent<MovingPlatform>().moveOffset = new Vector3(0f, 0f, 20f);
            b.CreateWallKickStrip("Fac_W", new Vector3(-31.7f, 4.5f, 0f), new Vector3(0.4f, 7f, 24f));
            b.CreateWallKickStrip("Fac_E", new Vector3(31.7f, 4.5f, 0f), new Vector3(0.4f, 7f, 24f));
            b.CreateJumpPad("Fac_PadS", new Vector3(-14f, 0.1f, -20f), new Vector3(-3f, 17f, 4f));
            b.CreateJumpPad("Fac_PadN", new Vector3(14f, 0.1f, 20f), new Vector3(3f, 17f, -4f));
            b.CreatePickup("P_Rail", new Vector3(0f, 5.7f, 0f), PickupType.Weapon, WeaponSlot.Railgun);
            b.CreateMeleePickup("P_Hammer", new Vector3(0f, 5.7f, -2.6f), MeleeType.Hammer);
            b.CreatePickup("P_RocketW", new Vector3(-20f, 5.7f, 0f), PickupType.Weapon, WeaponSlot.RocketLauncher);
            b.CreatePickup("P_RocketE", new Vector3(20f, 5.7f, 0f), PickupType.Weapon, WeaponSlot.RocketLauncher);
            b.CreatePickup("P_ShotS", new Vector3(-12f, 1.0f, -16f), PickupType.Weapon, WeaponSlot.Shotgun);
            b.CreatePickup("P_ShotN", new Vector3(12f, 1.0f, 16f), PickupType.Weapon, WeaponSlot.Shotgun);
            b.CreatePickup("P_Quad", new Vector3(12f, 1.0f, -12f), PickupType.QuadDamage, WeaponSlot.Pistol, 1);
            b.CreatePickup("P_Mega", new Vector3(-12f, 1.0f, 12f), PickupType.MegaArmor, WeaponSlot.Pistol, 100);
            b.CreatePickup("P_HP_S", new Vector3(0f, 1.0f, -20f), PickupType.Health, WeaponSlot.Pistol, 25);
            b.CreatePickup("P_HP_N", new Vector3(0f, 1.0f, 20f), PickupType.Health, WeaponSlot.Pistol, 25);
            b.spawnA = b.CreateSpawnPoint("Spawn_A", new Vector3(0f, 0.1f, -25f), 0f);
            b.spawnB = b.CreateSpawnPoint("Spawn_B", new Vector3(0f, 0.1f, 25f), 180f);
        }

        private static void BuildSolarTower(ArenaMapBuilder b)
        {
            b.gravityScale = 0.80f;
            b.environmentTag = "GOLDEN SOLAR REFLECTORS (0.80x)";
            ArenaExtraMaps.BuildWalledEnclosure(b, 66f, 66f, 20f, new Color(0.10f, 0.08f, 0.03f), new Color(0.96f, 0.90f, 0.72f), new Color(0.68f, 0.52f, 0.14f), new Color(0.32f, 0.22f, 0.02f));
            b.CreateSurfRamp("SolarWing_W", new Vector3(-24f, 0f, 0f), 8f, 6.4f, 40f, true);
            b.CreateSurfRamp("SolarWing_E", new Vector3(24f, 0f, 0f), 8f, 6.4f, 40f, false);
            b.CreateBox("Collector_Core", new Vector3(0f, 6.0f, 0f), new Vector3(12f, 0.8f, 12f), b._accentMat, new Vector2(3f, 3f));
            b.CreateUpdraftVent("SolarThermal", new Vector3(0f, 3.2f, 0f), 4.5f, 7f);
            b.CreateJumpPad("Sol_PadSW", new Vector3(-16f, 0.1f, -18f), new Vector3(6f, 18f, 6f));
            b.CreateJumpPad("Sol_PadNE", new Vector3(16f, 0.1f, 18f), new Vector3(-6f, 18f, -6f));
            ArenaExtraMaps.AddStandardArenaPickups(b, new Vector3(0f, 7.3f, 0f), 18f, 20f, 1.0f, MeleeType.Katana);
            b.spawnA = b.CreateSpawnPoint("Spawn_A", new Vector3(0f, 0.1f, -27f), 0f);
            b.spawnB = b.CreateSpawnPoint("Spawn_B", new Vector3(0f, 0.1f, 27f), 180f);
        }

        private static void BuildFinalDestination(ArenaMapBuilder b)
        {
            b.environmentTag = "PURE COMPETITIVE STAGE";
            b.ConfigureAtmosphere(new Color(0.03f, 0.03f, 0.07f), 36f, 145f);
            b.CreateMaterials(new Color(0.90f, 0.92f, 0.98f), new Color(0.24f, 0.42f, 0.68f), new Color(0.10f, 0.20f, 0.42f));
            ArenaExtraMaps.AddHazardPlane(b, -10f, 165f, null, "DEEP SPACE", "STAGE FALL");

            b.CreateBox("FinalStageDeck", new Vector3(0f, -0.5f, 0f), new Vector3(38f, 1f, 52f), b._floorMat, new Vector2(10f, 13f));
            b.CreateBox("StagePlat_W", new Vector3(-11f, 2.8f, 0f), new Vector3(7f, 0.7f, 12f), b._accentMat, new Vector2(2f, 3f));
            b.CreateBox("StagePlat_E", new Vector3(11f, 2.8f, 0f), new Vector3(7f, 0.7f, 12f), b._accentMat, new Vector2(2f, 3f));
            b.CreateBox("StageCover_S", new Vector3(0f, 1.2f, -12f), new Vector3(6f, 2.4f, 1.6f), b._wallMat, Vector2.one);
            b.CreateBox("StageCover_N", new Vector3(0f, 1.2f, 12f), new Vector3(6f, 2.4f, 1.6f), b._wallMat, Vector2.one);
            b.CreateJumpPad("FS_Pad_S", new Vector3(0f, 0.1f, -17f), new Vector3(0f, 15.5f, 8f));
            b.CreateJumpPad("FS_Pad_N", new Vector3(0f, 0.1f, 17f), new Vector3(0f, 15.5f, -8f));
            ArenaExtraMaps.AddStandardArenaPickups(b, new Vector3(0f, 1.2f, 0f), 11f, 18f, 1.1f, MeleeType.Katana);
            b.spawnA = b.CreateSpawnPoint("Spawn_A", new Vector3(0f, 0.1f, -22f), 0f);
            b.spawnB = b.CreateSpawnPoint("Spawn_B", new Vector3(0f, 0.1f, 22f), 180f);
        }
    }
}
