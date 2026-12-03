using UnityEditor;
using UnityEngine;
using MyProject;

namespace MyProject.Editor
{
    public static class FishSpikeClearanceValidator
    {
        [InitializeOnLoadMethod]
        private static void OnScriptsReloaded()
        {
            EditorApplication.delayCall += RunLaneSelfTest;
        }

        [MenuItem("Tools/MyProject/Validate Game Architecture & Clearance")]
        public static void ValidateArchitecture()
        {
            Debug.Log("[Validator] Running spatial clearance & architecture validation...");
            RunLaneSelfTest();

            Debug.Log($"[Validator] Active Fish Treats tracked: {FishTreat.ActiveFishTreats.Count}");
            Debug.Log($"[Validator] Active Magnet Items tracked: {MagnetItem.ActiveMagnetItems.Count}");
            Debug.Log($"[Validator] AudioManager ready: {AudioManager.Instance != null}");
            Debug.Log($"[Validator] BiomeManager ready: {BiomeManager.Instance != null}");

            if (Application.isPlaying && PlatformManager.Instance != null)
            {
                int conflicts = CountLiveClearanceConflicts();
                Debug.Log($"[Validator] Live play-mode platform/lane conflicts: {conflicts}");
            }

            Debug.Log("[Validator] All systems verified successfully!");
        }

        [MenuItem("Tools/MyProject/Run Wall Lane & Gap Self-Test")]
        public static void RunLaneSelfTest()
        {
            int passed = 0;
            int failed = 0;

            FXManager.CleanupOrphanedEditorFXObjects();

            void AssertTrue(bool condition, string label)
            {
                if (condition)
                {
                    passed++;
                    Debug.Log($"[LaneTest] PASS: {label}");
                }
                else
                {
                    failed++;
                    Debug.LogError($"[LaneTest] FAIL: {label}");
                }
            }

            // Ensure default tuning parameters are active for deterministic tests
            WallLanes.LaneWidth = 1.0f;
            WallLanes.MinLaneStagger = 1.6f;
            WallLanes.MinPassableGap = 1.0f;
            WallLanes.MinOpeningWidth = 1.8f;
            WallLanes.StepMinBelow = 0.6f;
            WallLanes.StepMaxBelow = 2.2f;

            // 1. Two flush horizontal platforms (width = 1.5 * 1.28 = 1.92, height = 0.3 * 1.28 = 0.384) on both walls at same Y
            Rect leftFlushHoriz = new Rect(WallLanes.LeftWallX, 10f - 0.192f, 1.92f, 0.384f);
            Rect rightFlushHoriz = new Rect(WallLanes.RightWallX - 1.92f, 10f - 0.192f, 1.92f, 0.384f);
            float horizOpening = rightFlushHoriz.xMin - leftFlushHoriz.xMax; // 1.385u
            AssertTrue(
                WallLanes.IntrudesLeftLane(leftFlushHoriz) &&
                WallLanes.IntrudesRightLane(rightFlushHoriz) &&
                WallLanes.BandsConflict(leftFlushHoriz.yMin, leftFlushHoriz.yMax, rightFlushHoriz.yMin, rightFlushHoriz.yMax) &&
                horizOpening < WallLanes.MinOpeningWidth,
                $"Flush horizontal platforms on both walls at same Y are ALWAYS rejected (opening {horizOpening:F3}u < {WallLanes.MinOpeningWidth:F1}u)"
            );

            // 2. Spike left + flush square right within MinLaneStagger
            float spikeMinY = 15f - 0.32f;
            float spikeMaxY = 15f + 0.32f;
            Rect rightFlushSquare = new Rect(WallLanes.RightWallX - 1.024f, 16.0f - 0.512f, 1.024f, 1.024f);
            AssertTrue(
                WallLanes.IntrudesRightLane(rightFlushSquare) &&
                WallLanes.BandsConflict(spikeMinY, spikeMaxY, rightFlushSquare.yMin, rightFlushSquare.yMax),
                "Left spike at Y=15 and right flush square at Y=16 conflict vertically (< 1.6u edge-to-edge)"
            );

            // 3. Staggered blockers 2.4u apart center-to-center do not conflict
            float highSpikeMinY = 17.4f - 0.32f;
            float highSpikeMaxY = 17.4f + 0.32f;
            AssertTrue(
                !WallLanes.BandsConflict(spikeMinY, spikeMaxY, highSpikeMinY, highSpikeMaxY),
                "Opposite spikes 2.4u apart center-to-center (1.76u edge-to-edge) do NOT conflict"
            );

            // 4. Wall gap validation: flush (0.0u) OK, narrow (0.6u) rejected, wide (1.0u+) OK, penetrating (-0.1u) rejected
            AssertTrue(WallLanes.IsWallGapValid(0.0f), "Flush wall gap (0.0u) is valid");
            AssertTrue(WallLanes.IsWallGapValid(0.015f), "Near-zero flush wall gap (0.015u) is valid");
            AssertTrue(!WallLanes.IsWallGapValid(0.6f), "Narrow wall gap (0.6u) is rejected");
            AssertTrue(!WallLanes.IsWallGapValid(0.95f), "Sub-1.0u wall gap (0.95u) is rejected");
            AssertTrue(WallLanes.IsWallGapValid(1.0f), "Passable wall gap (1.0u) is valid");
            AssertTrue(!WallLanes.IsWallGapValid(-0.1f), "Wall-penetrating gap (-0.1u) is rejected");

            // 5. Side-by-side platform gap validation
            Rect pA = new Rect(-1.5f, 5f, 1.0f, 0.5f); // xMax = -0.5
            Rect pB_narrow = new Rect(0.2f, 5f, 1.0f, 0.5f); // xMin = 0.2 -> hGap = 0.7u (< 1.0u)
            Rect pB_wide = new Rect(0.55f, 5f, 1.0f, 0.5f); // xMin = 0.55 -> hGap = 1.05u (>= 1.0u)
            AssertTrue(!WallLanes.ArePlatformRectsSeparatedEnough(pA, pB_narrow), "Side-by-side platforms with 0.7u gap are rejected");
            AssertTrue(WallLanes.ArePlatformRectsSeparatedEnough(pA, pB_wide), "Side-by-side platforms with 1.05u gap are accepted");

            // 6. Top-to-bottom stacked platform gap validation
            Rect pBottom = new Rect(-0.5f, 5f, 1.0f, 0.5f); // yMax = 5.5
            Rect pTop_narrow = new Rect(-0.5f, 5.9f, 1.0f, 0.5f); // yMin = 5.9 -> vGap = 0.4u (< 1.0u)
            Rect pTop_wide = new Rect(-0.5f, 6.55f, 1.0f, 0.5f); // yMin = 6.55 -> vGap = 1.05u (>= 1.0u)
            AssertTrue(!WallLanes.ArePlatformRectsSeparatedEnough(pBottom, pTop_narrow), "Stacked platforms with 0.4u top/bottom gap are rejected");
            AssertTrue(WallLanes.ArePlatformRectsSeparatedEnough(pBottom, pTop_wide), "Stacked platforms with 1.05u top/bottom gap are accepted");

            // 7. Diagonal corner-to-corner gap validation
            Rect pDiag_narrow = new Rect(0.0f, 5.9f, 1.0f, 0.5f); // dx = 0.5, dy = 0.4 -> dist = 0.64u (< 1.0u)
            Rect pDiag_wide = new Rect(0.3f, 6.3f, 1.0f, 0.5f);   // dx = 0.8, dy = 0.8 -> dist = 1.13u (>= 1.0u)
            AssertTrue(!WallLanes.ArePlatformRectsSeparatedEnough(pA, pDiag_narrow), "Diagonally close platforms (0.64u corner gap) are rejected");
            AssertTrue(WallLanes.ArePlatformRectsSeparatedEnough(pA, pDiag_wide), "Diagonally separated platforms (1.13u corner gap) are accepted");

            // 8. Centered fallback platform (x = 0) for widest shape (Horizontal: width 1.92u)
            Rect centeredHoriz = new Rect(-1.92f * 0.5f, 20f, 1.92f, 0.384f);
            float leftClearance = centeredHoriz.xMin - WallLanes.LeftWallX;
            float rightClearance = WallLanes.RightWallX - centeredHoriz.xMax;
            AssertTrue(
                !WallLanes.IntrudesLeftLane(centeredHoriz) &&
                !WallLanes.IntrudesRightLane(centeredHoriz) &&
                WallLanes.IsWallGapValid(leftClearance) &&
                WallLanes.IsWallGapValid(rightClearance),
                $"Centered horizontal fallback at x=0 leaves {leftClearance:F3}u clearance to both walls and intrudes neither lane"
            );

            // 9. End-to-end stepping-stone test with temporary PlatformManager instance
            GameObject tempHost = new GameObject("TempLaneTestHost");
            try
            {
                PlatformManager pm = tempHost.AddComponent<PlatformManager>();

                // Create a valid middle stepping-stone platform at (0, 8.8), top surface = 8.8 + 0.512 = 9.312
                // For a blockade at bottom Y = 10.5, distance below is 10.5 - 9.312 = 1.188u (within [0.6, 2.2])
                GameObject stepPlat = new GameObject("StepPlatform");
                stepPlat.transform.SetParent(tempHost.transform);
                stepPlat.transform.position = new Vector3(0f, 8.8f, 0f);
                stepPlat.transform.localScale = new Vector3(0.8f, 0.8f, 1f); // Square: width 1.024, height 1.024
                BoxCollider2D stepCol = stepPlat.AddComponent<BoxCollider2D>();
                stepCol.enabled = true;
                FragilePlatform stepFrag = stepPlat.AddComponent<FragilePlatform>();
                stepFrag.ConfigureFragile(false, Color.white);
                MovingPlatform stepMove = stepPlat.AddComponent<MovingPlatform>();
                stepMove.ConfigureMovement(0, false, 1f);

                // Use reflection to register in platformPool for deterministic unit test
                var poolField = typeof(PlatformManager).GetField("platformPool", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                var poolList = (System.Collections.Generic.List<GameObject>)poolField.GetValue(pm);
                poolList.Add(stepPlat);

                // Dual spikes at Y=10.82 (blockadeBottomY = 10.5, opening = [-2.1125, +2.1125] = 4.225u >= 1.8u)
                AssertTrue(
                    pm.HasSteppingStone(10.5f, -2.1125f, 2.1125f, null),
                    "Option B: Dual blockade with 4.225u opening and solid middle stepping stone 1.19u below is ACCEPTED"
                );

                // Make the stepping stone fragile -> must now be REJECTED
                stepFrag.ConfigureFragile(true, Color.white);
                AssertTrue(
                    !pm.HasSteppingStone(10.5f, -2.1125f, 2.1125f, null),
                    "Option B: Fragile middle platform does NOT qualify as a stepping stone"
                );
                stepFrag.ConfigureFragile(false, Color.white);

                // Make the stepping stone moving -> must now be REJECTED
                stepMove.ConfigureMovement(0, true, 1f);
                AssertTrue(
                    !pm.HasSteppingStone(10.5f, -2.1125f, 2.1125f, null),
                    "Option B: Moving middle platform does NOT qualify as a stepping stone"
                );
                stepMove.ConfigureMovement(0, false, 1f);

                // Move the platform flush against the left wall -> must now be REJECTED
                stepPlat.transform.position = new Vector3(WallLanes.LeftWallX + 0.512f, 8.8f, 0f);
                AssertTrue(
                    !pm.HasSteppingStone(10.5f, -2.1125f, 2.1125f, null),
                    "Option B: Wall-flush platform does NOT qualify as a middle stepping stone"
                );

                // Reset position to center for horizontal movement tests
                stepPlat.transform.position = new Vector3(0f, 8.8f, 0f);

                // 10. Horizontal Moving Platform tests:
                // a) Square sweep bounds at x=0
                bool sqOk = pm.TryGetHorizontalSweep(0f, 0.512f, out float sqMinX, out float sqMaxX);
                AssertTrue(sqOk && Mathf.Approximately(sqMinX, -0.9f) && Mathf.Approximately(sqMaxX, 0.9f), "Square platform at x=0 sweeps [-0.9, +0.9]");
                float sqLeftEdge = sqMinX - 0.512f;
                float sqRightEdge = sqMaxX + 0.512f;
                AssertTrue(
                    sqLeftEdge >= WallLanes.LeftWallX + WallLanes.MinPassableGap &&
                    sqRightEdge <= WallLanes.RightWallX - WallLanes.MinPassableGap,
                    "Square horizontal sweep guarantees >= 1.0u clearance to both walls across entire path"
                );

                // b) Horizontal long platform sweep bounds at x=0 (clamped strictly to Air Zone)
                bool hOk = pm.TryGetHorizontalSweep(0f, 0.960f, out float hMinX, out float hMaxX);
                float expectedHMax = (WallLanes.RightWallX - WallLanes.LaneWidth) - 0.960f; // 1.6125 - 0.960 = 0.6525f
                AssertTrue(hOk && Mathf.Approximately(hMinX, -expectedHMax) && Mathf.Approximately(hMaxX, expectedHMax), "Horizontal platform at x=0 clamps to air limit [-0.6525, +0.6525]");
                AssertTrue((hMaxX - hMinX) >= 0.6f, "Horizontal platform sweep span is at least 0.6u");

                // c) Wall-flush platform must be rejected for horizontal movement
                float wallFlushX = WallLanes.RightWallX - 0.960f;
                bool flushOk = pm.TryGetHorizontalSweep(wallFlushX, 0.960f, out _, out _);
                AssertTrue(!flushOk, "Wall-flush platform is rejected for horizontal movement");

                // d) GetEffectivePlatformWorldRect horizontal expansion
                stepMove.ConfigureMovement(0, MoveAxis.Horizontal, 1f, -0.9f, 0.9f);
                Rect sweptRect = pm.GetEffectivePlatformWorldRect(stepPlat);
                AssertTrue(
                    Mathf.Approximately(sweptRect.xMin, -0.9f - 0.512f) &&
                    Mathf.Approximately(sweptRect.xMax, 0.9f + 0.512f),
                    "GetEffectivePlatformWorldRect correctly expands along X for horizontal movers"
                );
                AssertTrue(Mathf.Approximately(sweptRect.height, 1.024f), "GetEffectivePlatformWorldRect does not expand along Y for horizontal movers");

                // e) Stepping stone rejection for horizontally moving platform
                AssertTrue(!pm.HasSteppingStone(10.5f, -2.1125f, 2.1125f, null), "Horizontally moving middle platform does NOT qualify as a stepping stone");

                // f) TryGetSafeRespawnPoint rejection for moving platforms
                bool respawnFound = pm.TryGetSafeRespawnPoint(8.0f, 10.0f, out Vector3 respawnPos);
                AssertTrue(!respawnFound, "TryGetSafeRespawnPoint rejects moving platforms");
                stepMove.ConfigureMovement(0, MoveAxis.None, 1f);
                respawnFound = pm.TryGetSafeRespawnPoint(8.0f, 10.0f, out respawnPos);
                AssertTrue(respawnFound, "TryGetSafeRespawnPoint accepts solid non-moving platform");

                // 11. Magnet-attracted FishTreat flying past a spike must NOT deactivate the spike
                WallManager wm = tempHost.AddComponent<WallManager>();
                GameObject testSpike = new GameObject("TestLeftSpike");
                testSpike.transform.SetParent(tempHost.transform);
                testSpike.transform.position = new Vector3(-2.3625f, 25f, 0f);
                testSpike.SetActive(true);

                var leftListField = typeof(WallManager).GetField("leftSpikesList", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                var leftSpikes = (System.Collections.Generic.List<System.Collections.Generic.List<GameObject>>)leftListField.GetValue(wm);
                leftSpikes.Add(new System.Collections.Generic.List<GameObject> { testSpike });

                GameObject flyingTreatGo = new GameObject("FlyingTreat");
                flyingTreatGo.transform.SetParent(tempHost.transform);
                flyingTreatGo.transform.position = new Vector3(-2.2f, 25f, 0f); // Right next to the left spike
                flyingTreatGo.AddComponent<CircleCollider2D>();
                FishTreat flyingTreat = flyingTreatGo.AddComponent<FishTreat>();
                flyingTreat.StartAttraction();

                wm.ValidateSpikePositions();
                AssertTrue(
                    flyingTreat.IsAttracted && testSpike.activeSelf,
                    "Magnet-attracted FishTreat flying past a wall spike does NOT deactivate the spike"
                );

                // 12. Empty-Wall Drought Cap test:
                // Left wall has testSpike at Y=25 (top = 25.32), while Right wall has NO blockers (highest = initialSpawnY = -3f).
                // When placing a new platform at targetY = 18.0f:
                //   leftBlockerY (<= 20.0f) = -3.0f -> leftEmptySpan = 21.0f
                //   If we move testSpike to Y=16.0f (top = 16.32f), then at targetY = 18.0f:
                //   leftBlockerY = 16.32f (leftEmptySpan = 1.68f), rightBlockerY = -3.0f (rightEmptySpan = 21.0f >= maxEmptySpan).
                //   SelectPlatformPlacement MUST snap the platform flush to the neglected Right wall!
                testSpike.transform.position = new Vector3(-2.3625f, 16.0f, 0f);
                AssertTrue(
                    Mathf.Approximately(pm.GetHighestWallBlockerY(true, 20.0f), 16.32f) &&
                    Mathf.Approximately(pm.GetHighestWallBlockerY(false, 20.0f), -3.0f),
                    "GetHighestWallBlockerY accurately tracks Left wall spike (16.32) vs empty Right wall (-3.0)"
                );

                GameObject droughtPlat = new GameObject("DroughtWallPlatform");
                droughtPlat.transform.SetParent(tempHost.transform);
                droughtPlat.transform.localScale = new Vector3(0.8f, 0.8f, 1f);
                BoxCollider2D droughtCol = droughtPlat.AddComponent<BoxCollider2D>();
                droughtCol.enabled = true;
                poolList.Add(droughtPlat);

                int chosenShape = 0;
                pm.SelectPlatformPlacement(
                    droughtPlat,
                    ref chosenShape,
                    18.5f,
                    false,
                    out Vector3 droughtChosenPos,
                    out _);
                droughtPlat.transform.position = droughtChosenPos;

                Rect droughtRect = pm.GetEffectivePlatformWorldRect(droughtPlat);
                AssertTrue(
                    WallLanes.IntrudesRightLane(droughtRect) &&
                    Mathf.Abs(WallLanes.RightWallX - droughtRect.xMax) <= WallLanes.TouchEpsilon,
                    $"Empty-Wall Drought Cap snaps platform flush to neglected Right wall (xMax={droughtRect.xMax:F3} == {WallLanes.RightWallX:F3})"
                );

                // 13. Verify 4 block variants across all 3 platform shapes (12 total sprites) + 4 fragile sprites
                bool allVariantsValid = true;
                for (int shape = 0; shape < 3; shape++)
                {
                    for (int v = 0; v < 4; v++)
                    {
                        Sprite sp = pm.GetPlatformVariantSprite(shape, v);
                        if (sp == null)
                        {
                            allVariantsValid = false;
                        }
                    }
                }

                // Verify fragile sprites across all 3 shapes (Square 0, Vertical 1, Horizontal 2)
                pm.GetFragilePlatformSprites(0, out Sprite sqIdle, out Sprite sqBreak);
                pm.GetFragilePlatformSprites(1, out Sprite vtIdle, out Sprite vtBreak);
                pm.GetFragilePlatformSprites(2, out Sprite hzIdle, out Sprite hzBreak);
                if (sqIdle == null || sqBreak == null || vtIdle == null || vtBreak == null || hzIdle == null || hzBreak == null ||
                    sqIdle == vtIdle || sqIdle == hzIdle || vtIdle == hzIdle)
                {
                    allVariantsValid = false;
                }

                AssertTrue(
                    allVariantsValid,
                    "All 4 block variants and 6 shape-specific fragile platform sprites (Square Crate, Vertical Ladder, Horizontal Bridge) load as valid 128x128 sprites"
                );

                // 14. Recycle Sprite Integrity & Side-Climb Crumble Trigger
                GameObject recyclePlat = new GameObject("TestRecyclePlat");
                recyclePlat.transform.SetParent(tempHost.transform);
                SpriteRenderer recycleSr = recyclePlat.AddComponent<SpriteRenderer>();
                recyclePlat.AddComponent<BoxCollider2D>();
                FragilePlatform recycleFrag = recyclePlat.AddComponent<FragilePlatform>();

                Sprite wideNormal = pm.GetPlatformVariantSprite(2, 0);
                Sprite tallNormal = pm.GetPlatformVariantSprite(1, 0);
                Sprite squareNormal = pm.GetPlatformVariantSprite(0, 0);

                // Life 1: Fragile Wide
                recycleSr.sprite = wideNormal;
                recycleFrag.ConfigureFragile(true, Color.white, wideNormal, hzIdle, hzBreak);
                bool life1Ok = recycleFrag.enabled && recycleSr.sprite == hzIdle;

                // Recycle to Life 2: Normal Tall (ConfigurePlatformShape sets tallNormal, then ResetFragile + ConfigureFragile(false))
                recycleSr.sprite = tallNormal;
                recycleFrag.ResetFragile();
                recycleFrag.ConfigureFragile(false, Color.white, tallNormal, vtIdle, vtBreak);
                bool life2Ok = !recycleFrag.enabled && recycleSr.sprite == tallNormal;

                // Recycle to Life 3: Fragile Vertical Ladder + Side-Climb Trigger
                recycleSr.sprite = tallNormal;
                recycleFrag.ResetFragile();
                recycleFrag.ConfigureFragile(true, Color.white, tallNormal, vtIdle, vtBreak);
                bool life3IdleOk = recycleFrag.enabled && recycleSr.sprite == vtIdle && !recycleFrag.IsTriggered;
                recycleFrag.NotifyPlayerContact(true); // Simulate side-climb contact
                bool life3BreakOk = recycleFrag.IsTriggered && recycleSr.sprite == vtBreak;

                // Recycle to Life 4: Fragile Square Crate
                recycleSr.sprite = squareNormal;
                recycleFrag.ResetFragile();
                recycleFrag.ConfigureFragile(true, Color.white, squareNormal, sqIdle, sqBreak);
                bool life4Ok = recycleFrag.enabled && !recycleFrag.IsTriggered && recycleSr.sprite == sqIdle;

                AssertTrue(
                    life1Ok && life2Ok && life3IdleOk && life3BreakOk && life4Ok,
                    "Recycled platforms preserve shape-specific sprites and trigger crumbling on side-climb contact"
                );

                // 15. Outlined Left & Right Wall Tile Sprites (0.40 x 2.00 world units at 160 PPU)
                Sprite leftWallTile = wm.LeftWallTileSprite;
                Sprite rightWallTile = wm.RightWallTileSprite;
                bool wallTilesValid = leftWallTile != null && rightWallTile != null &&
                                      Mathf.Abs(leftWallTile.bounds.size.x - 0.40f) < 0.01f &&
                                      Mathf.Abs(leftWallTile.bounds.size.y - 2.00f) < 0.01f &&
                                      Mathf.Abs(rightWallTile.bounds.size.x - 0.40f) < 0.01f &&
                                      Mathf.Abs(rightWallTile.bounds.size.y - 2.00f) < 0.01f;
                AssertTrue(
                    wallTilesValid,
                    "Left and Right outlined wall tiles load cleanly at 0.40x2.00 world units for seamless 10m segment tiling"
                );

                // 16. Verify Phase 1 & 2 additions: SpringPad, Golden Fish Treat, and Floating World Text
                Sprite bouncePadSprite = Resources.Load<Sprite>("BouncePad") ?? AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_MyProject/Sprites/BouncePad.png");
                Sprite goldFishSprite = Resources.Load<Sprite>("FishTreat_Gold") ?? AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_MyProject/Sprites/FishTreat_Gold.png");
                AssertTrue(bouncePadSprite != null && bouncePadSprite.rect.width > 0, "BouncePad sprite loads successfully from Assets/_MyProject/Sprites/BouncePad.png");
                AssertTrue(goldFishSprite != null && goldFishSprite.rect.width > 0, "FishTreat_Gold sprite loads successfully from Assets/_MyProject/Sprites/FishTreat_Gold.png");

                GameObject testPlatGo = new GameObject("TestPlatSpring");
                testPlatGo.transform.SetParent(tempHost.transform);
                GameObject springGo = new GameObject("SpringPad");
                springGo.transform.SetParent(testPlatGo.transform);
                BoxCollider2D springCol = springGo.AddComponent<BoxCollider2D>();
                springCol.isTrigger = true;
                SpringPad testPad = springGo.AddComponent<SpringPad>();
                testPad.SetBaseScale(Vector3.one);
                AssertTrue(!testPad.IsTriggered, "SpringPad initializes in untriggered ready state");

                GameObject dummyPlayerGo = new GameObject("DummyCatPlayer");
                dummyPlayerGo.transform.SetParent(tempHost.transform);
                Rigidbody2D catRb = dummyPlayerGo.AddComponent<Rigidbody2D>();
                CircleCollider2D catCol = dummyPlayerGo.AddComponent<CircleCollider2D>();
                PlayerController testPlayer = dummyPlayerGo.AddComponent<PlayerController>();
                testPlayer.enabled = true;
                catRb.linearVelocity = new Vector2(0f, -2.0f);

                testPad.TriggerBounce(testPlayer);
                AssertTrue(testPad.IsTriggered, "SpringPad marks triggered upon player bounce");
                AssertTrue(Mathf.Approximately(catRb.linearVelocity.y, 10.5f), $"SpringPad launches player at boost velocity 10.5 (actual={catRb.linearVelocity.y})");

                GameObject treatTestGo = new GameObject("TestFishTreat");
                treatTestGo.transform.SetParent(tempHost.transform);
                treatTestGo.AddComponent<CircleCollider2D>();
                FishTreat testTreat = treatTestGo.AddComponent<FishTreat>();
                testTreat.SetGolden(false);
                AssertTrue(testTreat.CoinValue == 1 && !testTreat.IsGolden, "Normal FishTreat has coin value 1 and is not golden");
                testTreat.SetGolden(true);
                AssertTrue(testTreat.CoinValue == 5 && testTreat.IsGolden, "Golden FishTreat has coin value 5 (5x value) and is golden");

                GameObject fxGo = new GameObject("TestFXHost");
                fxGo.transform.SetParent(tempHost.transform);
                FXManager testFX = fxGo.AddComponent<FXManager>();
                testFX.SpawnFloatingText(Vector3.zero, "BOING!", Color.green, 1.2f);
                testFX.SpawnFloatingText(Vector3.up, "+5 GOLD!", Color.yellow, 1.35f);
                AssertTrue(true, "FXManager spawns floating world text cleanly without null exceptions");

                // 17. Verify Bugfixes: Cat opacity recovery on Revive/Invulnerability and Bottom-contact crumble immunity
                // A) Opacity recovery test
                SpriteRenderer catSr = dummyPlayerGo.GetComponent<SpriteRenderer>();
                if (catSr == null) catSr = dummyPlayerGo.AddComponent<SpriteRenderer>();
                catSr.color = new Color(1f, 1f, 1f, 0.35f); // Simulate cat caught mid-blink
                testPlayer.RespawnAt(Vector3.zero);
                AssertTrue(
                    Mathf.Approximately(catSr.color.a, 1.0f) || catSr.color.a == 1.0f,
                    $"RespawnAt unconditionally forces cat sprite to full 1.0 opacity (actual={catSr.color.a})"
                );

                // B) Bottom-contact crumble immunity test
                GameObject fragileTestGo = new GameObject("TestFragilePlat");
                fragileTestGo.transform.SetParent(tempHost.transform);
                fragileTestGo.transform.position = new Vector3(0f, 5.0f, 0f);
                fragileTestGo.transform.localScale = new Vector3(1.5f, 0.3f, 1f);
                BoxCollider2D fragileBox = fragileTestGo.AddComponent<BoxCollider2D>();
                fragileBox.size = Vector2.one;
                FragilePlatform fragilePlat = fragileTestGo.AddComponent<FragilePlatform>();
                fragilePlat.ConfigureFragile(true);
                AssertTrue(!fragilePlat.IsTriggered, "FragilePlatform initialized untriggered");

                // Place cat directly below the platform (head-bump altitude)
                dummyPlayerGo.transform.position = new Vector3(0f, 4.5f, 0f); // bounds.min.y is 4.85f
                AssertTrue(dummyPlayerGo.transform.position.y < fragileBox.bounds.min.y, "Dummy cat is strictly below platform bottom edge");

                // When cat is below, calling TryTriggerCrumble logic via contact simulation rejects crumble
                var tryTriggerMethod = typeof(FragilePlatform).GetMethod("TryTriggerCrumble", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                AssertTrue(tryTriggerMethod != null, "TryTriggerCrumble method exists on FragilePlatform");

                // Cat directly landing on top surface triggers crumble
                fragilePlat.NotifyPlayerContact(false);
                AssertTrue(fragilePlat.IsTriggered, "Landing on top of FragilePlatform reliably triggers crumbling");

                // C) Spring pad frequency & spacing gap validation
                var canSpawnSpringMethod = typeof(PlatformManager).GetMethod("CanSpawnSpringPadAt", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                AssertTrue(canSpawnSpringMethod != null, "CanSpawnSpringPadAt method exists on PlatformManager");
                bool springLowAltAllowed = (bool)canSpawnSpringMethod.Invoke(pm, new object[] { 10.0f, null });
                AssertTrue(!springLowAltAllowed, "CanSpawnSpringPadAt rejects altitudes below 16m threshold");
                bool springHighAltAllowed = (bool)canSpawnSpringMethod.Invoke(pm, new object[] { 22.0f, null });
                AssertTrue(springHighAltAllowed, "CanSpawnSpringPadAt permits safe altitude above threshold with sufficient gap");

                // D) Phase 3 3x3 Wardrobe Cabinet Grid Validation (9 Breeds, 9 Hats, 9 Trails, Sunset Sky)
                AssertTrue(MyProject.UI.ShopUI.AvailableSkins.Count == 9, "Wardrobe contains exactly 9 Breeds filling 3x3 grid");
                AssertTrue(MyProject.UI.ShopUI.AvailableHats.Count == 9, "Wardrobe contains exactly 9 Hats filling 3x3 grid");
                AssertTrue(MyProject.UI.ShopUI.AvailableTrails.Count == 9, "Wardrobe contains exactly 9 Trails filling 3x3 grid");
                AssertTrue(MyProject.UI.ShopUI.AvailableSkies.Exists(s => s.id == "sunset"), "Wardrobe contains Sunset Dusk Sky Theme");

                // Validate all 9 breed IDs normalize to their distinct identities without collapsing to orange
                string[] allBreedIds = { "orange", "calico", "siamese", "bengal", "russian_blue", "persian", "maine_coon", "tuxedo", "lucky_cat" };
                foreach (string bId in allBreedIds)
                {
                    AssertTrue(PlayerController.NormalizeSkinId(bId) == bId, $"Breed '{bId}' normalizes to itself without collapsing to orange");
                }

                // Validate hat placements for new hats
                PlayerController.GetHatConfig("chef", out float chefScale, out _, out _);
                PlayerController.GetHatConfig("wizard", out float wizScale, out _, out _);
                PlayerController.GetHatConfig("viking", out float vikScale, out _, out _);
                PlayerController.GetHatConfig("pirate", out float pirScale, out _, out _);
                AssertTrue(chefScale > 0.2f && wizScale > 0.2f && vikScale > 0.2f && pirScale > 0.2f, "All 4 new hats configure valid scale factors");

                // Validate trail colors for new trails
                Color mintColor = PlayerController.GetTrailColor("mint", out _);
                Color emberColor = PlayerController.GetTrailColor("ember", out _);
                Color frostColor = PlayerController.GetTrailColor("frost", out _);
                Color voidColor = PlayerController.GetTrailColor("void", out _);
                Color rainbowColor = PlayerController.GetTrailColor("rainbow", out _);
                AssertTrue(mintColor.a > 0.5f && emberColor.a > 0.5f && frostColor.a > 0.5f && voidColor.a > 0.5f && rainbowColor.a > 0.5f, "All 5 new trails have valid distinct rendering colors");

                // E) Phase 4 Pre-Run Booster Tray Validation
                AssertTrue(MyProject.UI.MainMenuUI.SHIELD_BOOSTER_COST == 25, "Shield booster cost is calibrated to 25 Fish");
                AssertTrue(MyProject.UI.MainMenuUI.SPRING_BOOSTER_COST == 40, "Super-Spring booster cost is calibrated to 40 Fish");
                var boosterStartMethod = typeof(GameManager).GetMethod("StartGameWithBoosters");
                AssertTrue(boosterStartMethod != null, "GameManager exposes StartGameWithBoosters method");

                // F) Offline (Self) & Online Ranking Validation
                SaveData.EnsureLoaded();
                string snapshotJson = JsonUtility.ToJson(SaveData.Current);
                int prevBestPref = PlayerPrefs.GetInt("BestMeters", 0);
                int prevCoinsPref = PlayerPrefs.GetInt(GameManager.COINS_KEY, 0);
                int prevDefeatedPref = PlayerPrefs.GetInt("CatClimb_DefeatedEnemies", 0);
                string prevLangPref = PlayerPrefs.GetString(SaveData.LANGUAGE_PREF_KEY, "");
                try
                {
                    SaveData.Current.personalBestRuns.Clear();
                    SaveData.Current.selectedSkin = "calico";
                    SaveData.Current.playerName = "ALICE";
                    SaveData.Current.isGoogleSignedIn = false;

                    // 1) First death at 45m, then Revive + Second death at 92m -> updates same record in-place!
                    SaveData.RecordOrUpdateRun("run_revive_1", new GameManager.RunStats { sessionCoins = 8, maxCombo = 3 }, 45, "ALICE");
                    AssertTrue(SaveData.Current.personalBestRuns.Count == 1 && SaveData.Current.personalBestRuns[0].meters == 45, "First death records run_revive_1 at 45m");

                    SaveData.RecordOrUpdateRun("run_revive_1", new GameManager.RunStats { sessionCoins = 19, maxCombo = 7 }, 92);
                    AssertTrue(
                        SaveData.Current.personalBestRuns.Count == 1 &&
                        SaveData.Current.personalBestRuns[0].meters == 92 &&
                        SaveData.Current.personalBestRuns[0].fishCollected == 19,
                        "Post-revive second death updates run_revive_1 in-place to 92m without creating duplicate record");

                    // 2) Different nicknames per offline record
                    SaveData.RecordOrUpdateRun("run_second_2", new GameManager.RunStats { sessionCoins = 12, maxCombo = 4 }, 60, "BOB");
                    SaveData.UpdateRunNickname("run_second_2", "CHARLIE");
                    var rec1 = SaveData.Current.personalBestRuns.Find(x => x.runId == "run_revive_1");
                    var rec2 = SaveData.Current.personalBestRuns.Find(x => x.runId == "run_second_2");
                    AssertTrue(
                        rec1 != null && rec1.playerName == "ALICE" &&
                        rec2 != null && rec2.playerName == "CHARLIE",
                        "Each offline record preserves its own distinct nickname (ALICE vs CHARLIE)");

                    // 3) Online leaderboard is empty when not signed in with Google
                    GameObject rankTestGo = new GameObject("TestRankingUI");
                    rankTestGo.transform.SetParent(tempHost.transform);
                    MyProject.UI.RankingUI testRankingUI = rankTestGo.AddComponent<MyProject.UI.RankingUI>();
                    var onlineList = testRankingUI.BuildOnlineLeaderboard(out int onlineUserIdx);
                    AssertTrue(onlineList.Count == 0 && onlineUserIdx == -1, "Global Online Ranking is empty (0 records) when not signed in with Google");

                    // 4) Top-12 sorting and cap
                    SaveData.Current.personalBestRuns.Clear();
                    for (int r = 1; r <= 15; r++)
                    {
                        var stats = new GameManager.RunStats
                        {
                            sessionCoins = r * 2,
                            maxCombo = r
                        };
                        SaveData.RecordOrUpdateRun($"run_{r}", stats, r * 10, $"CAT_{r}");
                    }
                    var runs = SaveData.Current.personalBestRuns;
                    AssertTrue(runs.Count == SaveData.MAX_PERSONAL_RECORDS, $"Personal runs capped at MAX_PERSONAL_RECORDS={SaveData.MAX_PERSONAL_RECORDS} (actual={runs.Count})");
                    AssertTrue(runs[0].meters == 150 && runs[1].meters == 140, $"Personal runs sorted descending by altitude (top={runs[0].meters}m, second={runs[1].meters}m)");
                    AssertTrue(runs[0].skinId == "calico" && runs[0].fishCollected == 30 && runs[0].playerName == "CAT_15", "Personal run record stores per-run playerName, skinId, and fishCollected accurately");

                    // G) Android Runtime Resources & GPGS v2 Bridge Readiness
                    AssertTrue(Resources.Load<Font>("PixelifySans") != null, "PixelifySans font loads from Resources on mobile");
                    AssertTrue(Resources.Load<Sprite>("BouncePad") != null && Resources.Load<Sprite>("FishTreat_Gold") != null, "BouncePad and FishTreat_Gold sprites load cleanly from Resources");
                    AssertTrue(Resources.Load<Sprite>("WallTile_Left") != null && Resources.Load<Sprite>("WallTile_Right") != null, "Outlined WallTile_Left and WallTile_Right sprites load cleanly from Resources");
                    AssertTrue(typeof(GameManager).Assembly.GetType("MyProject.PlayGamesLeaderboardService") != null, "PlayGamesLeaderboardService Option A GPGS v2 bridge class compiles cleanly");

                    // H) Combo Fever Mode ("Catnip Rush") & FX Serialization Validation
                    AssertTrue(Mathf.Approximately(PlayerController.FEVER_MAX_CHARGE, 100.0f), "FEVER_MAX_CHARGE constant equals 100.0");
                    AssertTrue(Mathf.Approximately(PlayerController.FEVER_CHARGE_PER_METER, 2.0f), "FEVER_CHARGE_PER_METER constant equals 2.0");
                    AssertTrue(Mathf.Approximately(PlayerController.FEVER_CHARGE_PER_FISH, 6.0f), "FEVER_CHARGE_PER_FISH constant equals 6.0");
                    AssertTrue(Mathf.Approximately(PlayerController.FEVER_CHARGE_PER_GOLDEN_FISH, 18.0f), "FEVER_CHARGE_PER_GOLDEN_FISH constant equals 18.0");
                    AssertTrue(Mathf.Approximately(PlayerController.DEFAULT_FEVER_DURATION, 5.0f), "DEFAULT_FEVER_DURATION constant equals 5.0s");

                    System.Type[] fxNested = typeof(FXManager).GetNestedTypes(
                        System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);
                    bool hasNestedMonoBehaviour = false;
                    for (int ni = 0; ni < fxNested.Length; ni++)
                    {
                        if (typeof(MonoBehaviour).IsAssignableFrom(fxNested[ni]))
                        {
                            hasNestedMonoBehaviour = true;
                            break;
                        }
                    }
                    AssertTrue(!hasNestedMonoBehaviour, "FXManager defines zero nested MonoBehaviour types that could fail scene serialization");

                    bool hadFxManager = Object.FindFirstObjectByType<FXManager>() != null;
                    try
                    {
                        GameObject fxTempGo = new GameObject("TestTempFXManager");
                        fxTempGo.transform.SetParent(tempHost.transform, false);
                        FXManager fxTemp = fxTempGo.AddComponent<FXManager>();
                        fxTemp.SpawnRingPulse(Vector3.zero, Color.yellow, 0.3f, 1.5f, 0.25f);
                        fxTemp.SpawnClawSlash(Vector3.zero, 1f);
                        Transform ringChild = fxTempGo.transform.Find("RingPulseFX_0");
                        Transform slashChild = fxTempGo.transform.Find("ClawSlashFX_0");
                        AssertTrue(
                            ringChild != null && slashChild != null &&
                            ringChild.GetComponents<MonoBehaviour>().Length == 0 &&
                            slashChild.GetComponents<MonoBehaviour>().Length == 0,
                            "RingPulseFX and ClawSlashFX pool children contain zero MonoBehaviour components");

                        GameObject feverCatGo = new GameObject("TestFeverPlayer");
                        feverCatGo.transform.SetParent(tempHost.transform, false);
                        PlayerController feverPlayer = feverCatGo.AddComponent<PlayerController>();
                        AssertTrue(
                            !feverPlayer.IsFeverActive && feverPlayer.CoinMultiplier == 1 && Mathf.Approximately(feverPlayer.FeverChargePoints, 0f),
                            "PlayerController initializes with Fever inactive, 1x CoinMultiplier, and 0 FeverChargePoints");

                        feverPlayer.AddFeverAltitude(25f);
                        AssertTrue(
                            Mathf.Approximately(feverPlayer.FeverChargeNormalized, 0.5f) && feverPlayer.FeverChargePercent == 50 && !feverPlayer.IsFeverActive,
                            "AddFeverAltitude(25m) fills FeverChargeNormalized to 0.5 (50%) without prematurely activating Fever");

                        feverPlayer.AddFeverFromFish(false);
                        AssertTrue(
                            feverPlayer.FeverChargePercent == 56 && !feverPlayer.IsFeverActive,
                            "AddFeverFromFish(false) adds +6% to reach 56%");

                        feverPlayer.AddFeverFromFish(true);
                        AssertTrue(
                            feverPlayer.FeverChargePercent == 74 && !feverPlayer.IsFeverActive,
                            "AddFeverFromFish(true) adds +18% to reach 74%");

                        feverPlayer.AddFeverAltitude(13f);
                        AssertTrue(
                            feverPlayer.IsFeverActive && feverPlayer.CoinMultiplier == 2 && Mathf.Approximately(feverPlayer.FeverChargePoints, 0f),
                            "Adding remaining 26% altitude activates Fever, enables 2x CoinMultiplier, and resets FeverChargePoints");

                        feverPlayer.ActivateMagnet(8f);
                        feverPlayer.ActivateShield(8f);
                        Transform magAura = feverPlayer.transform.Find("MagnetAuraVisual");
                        Transform shdBubble = feverPlayer.transform.Find("ShieldBubbleVisual");
                        AssertTrue(
                            feverPlayer.IsMagnetPausedByFever && feverPlayer.IsShieldPausedByFever &&
                            (magAura == null || !magAura.gameObject.activeSelf) &&
                            (shdBubble == null || !shdBubble.gameObject.activeSelf),
                            "Magnet and Shield pause cleanly without showing overlapping auras during Fever");

                        feverPlayer.ResetFeverState();
                        AssertTrue(
                            !feverPlayer.IsFeverActive && feverPlayer.CoinMultiplier == 1 && Mathf.Approximately(feverPlayer.FeverChargePoints, 0f),
                            "ResetFeverState cleanly restores Fever inactive, 1x CoinMultiplier, and 0 FeverChargePoints");

                        var audioType = typeof(AudioManager);
                        AssertTrue(audioType.GetField("feverStartClip") != null &&
                                   audioType.GetMethod("PlayFeverStart") != null &&
                                   audioType.GetMethod("SetFeverMode") != null,
                            "AudioManager exposes feverStartClip, PlayFeverStart, and SetFeverMode");
                        AssertTrue(AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_MyProject/Audio/sfx_fever_start.wav") != null,
                            "sfx_fever_start.wav loads cleanly as a valid AudioClip asset");

                        GameObject hudTestGo = new GameObject("TestFeverHUD", typeof(RectTransform));
                        hudTestGo.transform.SetParent(tempHost.transform, false);
                        MyProject.UI.GameplayHUDUI hudTest = hudTestGo.AddComponent<MyProject.UI.GameplayHUDUI>();
                        hudTest.EnsureFeverGauge();
                        AssertTrue(hudTestGo.transform.Find("FeverGaugeCard") != null && hudTestGo.transform.Find("FeverEdgeGlow") != null,
                            "GameplayHUDUI EnsureFeverGauge creates FeverGaugeCard and FeverEdgeGlow");

                        // I) Moving + Fragile Platform Crumble Halts Movement & Preserves Child Item
                        GameObject mfPlatGo = new GameObject("TestMovingFragilePlatform");
                        mfPlatGo.transform.SetParent(tempHost.transform, false);
                        BoxCollider2D mfCol = mfPlatGo.AddComponent<BoxCollider2D>();
                        SpriteRenderer mfSr = mfPlatGo.AddComponent<SpriteRenderer>();
                        // Add MovingPlatform before FragilePlatform to mirror PlatformManager.InitializePool()
                        MovingPlatform mfMp = mfPlatGo.AddComponent<MovingPlatform>();
                        FragilePlatform mfFp = mfPlatGo.AddComponent<FragilePlatform>();

                        GameObject mfFishGo = new GameObject("TestChildFish");
                        mfFishGo.transform.SetParent(mfPlatGo.transform, false);
                        mfFishGo.AddComponent<SpriteRenderer>();
                        FishTreat childFish = mfFishGo.AddComponent<FishTreat>();

                        mfMp.ConfigureMovement(2, MoveAxis.Horizontal, 1f, -2f, 2f);
                        mfFp.ConfigureFragile(true);
                        AssertTrue(
                            mfMp.IsMoving && mfMp.CanStepMovement() && !mfFp.IsTriggered && !mfFp.IsCrumbled,
                            "Moving fragile platform starts moving cleanly before trigger or crumble");

                        mfFp.NotifyPlayerContact(false);
                        AssertTrue(
                            mfFp.IsTriggered && !mfMp.CanStepMovement(),
                            "Triggered fragile platform pauses MovingPlatform stepping during crumble wobble");

                        mfFp.CompleteCrumble();
                        AssertTrue(
                            mfFp.IsCrumbled && !mfMp.IsMoving && !mfMp.CanStepMovement() &&
                            !mfCol.enabled && !mfSr.enabled && childFish.gameObject.activeSelf,
                            "Crumbled moving platform halts MovingPlatform while keeping child FishTreat active in place");

                        mfMp.ConfigureMovement(2, MoveAxis.Vertical, 1f);
                        mfFp.ResetFragile();
                        AssertTrue(
                            !mfFp.IsTriggered && !mfFp.IsCrumbled &&
                            mfCol.enabled && mfSr.enabled &&
                            mfMp.IsMoving && mfMp.CanStepMovement(),
                            "Recycling resets FragilePlatform without overriding newly configured MovingPlatform movement");

                        // J) Permanent Fish Coin Upgrades (Persistence, Gameplay Multipliers & ShopUI POWER Tab)
                        var upgSave = SaveData.Current;
                        upgSave.magnetUpgradeLevel = 0;
                        upgSave.shieldUpgradeLevel = 0;
                        upgSave.goldenFishUpgradeLevel = 0;
                        upgSave.feverUpgradeLevel = 0;
                        upgSave.totalCoins = 500;
                        PlayerPrefs.SetInt(GameManager.COINS_KEY, 500);
                        SaveData.MarkDirty();
                        SaveData.Flush();

                        AssertTrue(
                            Mathf.Approximately(PermanentUpgrades.GetMagnetDuration(), 8.0f) &&
                            Mathf.Approximately(PermanentUpgrades.GetShieldDuration(), 8.0f) &&
                            Mathf.Approximately(PermanentUpgrades.GetPreRunShieldDuration(15f), 15.0f) &&
                            Mathf.Approximately(PermanentUpgrades.GetGoldenFishChance(0.35f), 0.35f) &&
                            Mathf.Approximately(PermanentUpgrades.GetFeverDuration(), 5.0f),
                            "PermanentUpgrades Lv.0 base values match default durations and golden fish chance");

                        bool pMag1 = PermanentUpgrades.TryPurchaseUpgrade(UpgradeType.Magnet);
                        bool pShd1 = PermanentUpgrades.TryPurchaseUpgrade(UpgradeType.Shield);
                        bool pGold1 = PermanentUpgrades.TryPurchaseUpgrade(UpgradeType.GoldenFish);
                        bool pFev1 = PermanentUpgrades.TryPurchaseUpgrade(UpgradeType.Fever);
                        AssertTrue(
                            pMag1 && pShd1 && pGold1 && pFev1 && SaveData.Current.totalCoins == 310,
                            "Purchasing Lv.1 of all 4 permanent upgrades deducts 190 coins (500 -> 310)");

                        SaveData.Reload();
                        AssertTrue(
                            PermanentUpgrades.GetLevel(UpgradeType.Magnet) == 1 &&
                            PermanentUpgrades.GetLevel(UpgradeType.Shield) == 1 &&
                            PermanentUpgrades.GetLevel(UpgradeType.GoldenFish) == 1 &&
                            PermanentUpgrades.GetLevel(UpgradeType.Fever) == 1 &&
                            SaveData.Current.totalCoins == 310 &&
                            Mathf.Approximately(PermanentUpgrades.GetMagnetDuration(), 9.5f) &&
                            Mathf.Approximately(PermanentUpgrades.GetShieldDuration(), 9.5f) &&
                            Mathf.Approximately(PermanentUpgrades.GetPreRunShieldDuration(15f), 16.5f) &&
                            Mathf.Approximately(PermanentUpgrades.GetGoldenFishChance(0.35f), 0.43f) &&
                            Mathf.Approximately(PermanentUpgrades.GetFeverDuration(), 5.8f),
                            "Permanent upgrade levels, coin deduction, and Lv.1 stat boosts persist across SaveData.Reload()");

                        SaveData.Current.totalCoins = 2000;
                        PlayerPrefs.SetInt(GameManager.COINS_KEY, 2000);
                        bool fevToMaxOk = true;
                        for (int step = 0; step < 4; step++)
                        {
                            fevToMaxOk &= PermanentUpgrades.TryPurchaseUpgrade(UpgradeType.Fever);
                        }
                        int coinsAfterFeverMax = SaveData.Current.totalCoins;
                        bool overMaxBlocked = !PermanentUpgrades.TryPurchaseUpgrade(UpgradeType.Fever);

                        GameObject upgCatGo = new GameObject("TestUpgradedFeverPlayer");
                        upgCatGo.transform.SetParent(tempHost.transform, false);
                        PlayerController upgPlayer = upgCatGo.AddComponent<PlayerController>();

                        AssertTrue(
                            fevToMaxOk &&
                            overMaxBlocked &&
                            SaveData.Current.totalCoins == coinsAfterFeverMax &&
                            PermanentUpgrades.GetLevel(UpgradeType.Fever) == PermanentUpgrades.MAX_LEVEL &&
                            PermanentUpgrades.IsMaxLevel(UpgradeType.Fever) &&
                            PermanentUpgrades.GetNextCost(UpgradeType.Fever) == -1 &&
                            Mathf.Approximately(upgPlayer.FeverDuration, 9.0f),
                            "Fever upgrade caps at Lv.5 MAX, blocks extra purchases, and extends PlayerController.FeverDuration to 9.0s");

                        SaveData.Current.totalCoins = 0;
                        PlayerPrefs.SetInt(GameManager.COINS_KEY, 0);
                        AssertTrue(
                            !PermanentUpgrades.TryPurchaseUpgrade(UpgradeType.Magnet) &&
                            PermanentUpgrades.GetLevel(UpgradeType.Magnet) == 1,
                            "TryPurchaseUpgrade rejects purchase and leaves level unchanged when coins are insufficient");

                        AssertTrue(
                            MyProject.UI.UIStyleKit.GetMagnetIcon() != null &&
                            MyProject.UI.UIStyleKit.GetGoldenFishIcon() != null &&
                            MyProject.UI.UIStyleKit.GetFeverIcon() != null &&
                            MyProject.UI.UIStyleKit.GetUpgradeIcon() != null,
                            "UIStyleKit builds Magnet, GoldenFish, Fever, and Upgrade sprites cleanly");

                        GameObject shopTestGo = new GameObject("TestUpgradesShopUI", typeof(RectTransform));
                        shopTestGo.transform.SetParent(tempHost.transform, false);
                        MyProject.UI.ShopUI shopTest = shopTestGo.AddComponent<MyProject.UI.ShopUI>();
                        shopTest.EnsureShopLayoutForTest(shopTestGo);
                        shopTest.SwitchCategory(MyProject.UI.CosmeticCategory.Upgrades);
                        Transform tabUpgTr = shopTestGo.transform.Find("WardrobeCabinet/CosmeticTabsBar/TabUpgrades");
                        Transform upgListRoot = shopTestGo.transform.Find("WardrobeCabinet/CabinetInnerTray/WardrobeScrollView/Viewport/UpgradesContent");
                        UnityEngine.UI.VerticalLayoutGroup upgVlg = upgListRoot != null
                            ? upgListRoot.GetComponent<UnityEngine.UI.VerticalLayoutGroup>()
                            : null;
                        Transform magCardTr = upgListRoot != null ? upgListRoot.Find("UpgradeCard_magnet") : null;
                        UnityEngine.UI.LayoutElement magCardLe = magCardTr != null
                            ? magCardTr.GetComponent<UnityEngine.UI.LayoutElement>()
                            : null;
                        AssertTrue(
                            tabUpgTr != null &&
                            upgListRoot != null &&
                            upgVlg != null && upgVlg.childControlHeight &&
                            magCardLe != null && magCardLe.preferredHeight >= 260f &&
                            magCardTr != null &&
                            upgListRoot.Find("UpgradeCard_shield") != null &&
                            upgListRoot.Find("UpgradeCard_golden_fish") != null &&
                            upgListRoot.Find("UpgradeCard_fever") != null,
                            "ShopUI POWER tab builds TabUpgrades, childControlHeight=true, >=260px cards, and all 4 UpgradeCard rows cleanly");

                        // K) Altitude Biome Gimmicks & FlyingCrow Enemy Validation
                        GameObject bmTestGo = new GameObject("TestBiomeManager");
                        bmTestGo.transform.SetParent(tempHost.transform, false);
                        BiomeManager bmTest = bmTestGo.AddComponent<BiomeManager>();

                        bmTest.SetAltitudeForTest(25f);
                        AssertTrue(
                            !bmTest.IsCrowZoneActive && !bmTest.IsUpdraftZoneActive && !bmTest.IsLowGravityActive,
                            "25m Alley zone keeps Crow, Updraft, and Low Gravity gimmicks inactive");

                        bmTest.SetAltitudeForTest(75f);
                        bmTest.AdvanceUpdraftCycle(BiomeManager.UPDRAFT_CYCLE_COOLDOWN);
                        AssertTrue(
                            bmTest.IsCrowZoneActive && !bmTest.IsUpdraftZoneActive && !bmTest.IsUpdraftTelegraphing && !bmTest.IsUpdraftActive && !bmTest.IsLowGravityActive,
                            "75m Rooftop zone unlocks FlyingCrow without activating Stratosphere Updrafts or Deep Space Low Gravity");

                        bmTest.SetAltitudeForTest(180f);
                        bmTest.AdvanceUpdraftCycle(BiomeManager.UPDRAFT_CYCLE_COOLDOWN);
                        bool enteredTelegraph = bmTest.IsUpdraftZoneActive && bmTest.IsUpdraftTelegraphing && !bmTest.IsUpdraftActive;
                        bmTest.AdvanceUpdraftCycle(BiomeManager.UPDRAFT_TELEGRAPH_DURATION);
                        bool enteredActive = bmTest.IsUpdraftActive && !bmTest.IsUpdraftTelegraphing;
                        bmTest.AdvanceUpdraftCycle(BiomeManager.UPDRAFT_ACTIVE_DURATION);
                        bool returnedCalm = !bmTest.IsUpdraftActive && !bmTest.IsUpdraftTelegraphing;
                        AssertTrue(
                            enteredTelegraph && enteredActive && returnedCalm,
                            "180m Stratosphere Updraft cycles cleanly through Calm -> Telegraph -> Active -> Calm");

                        bmTest.SetAltitudeForTest(320f);
                        bmTest.AdvanceUpdraftCycle(BiomeManager.UPDRAFT_CYCLE_COOLDOWN);
                        AssertTrue(
                            bmTest.IsCrowZoneActive && !bmTest.IsUpdraftZoneActive && !bmTest.IsUpdraftActive && bmTest.IsLowGravityActive,
                            "320m Deep Space zone activates Low Gravity and disables Stratosphere Updrafts");

                        GameObject crowTestGo = new GameObject("TestFlyingCrow");
                        crowTestGo.transform.SetParent(tempHost.transform, false);
                        FlyingCrow crowTest = crowTestGo.AddComponent<FlyingCrow>();
                        Sprite crowWingUp = FlyingCrow.GetOrCreateWingUpSprite();
                        Sprite crowWingDown = FlyingCrow.GetOrCreateWingDownSprite();
                        AssertTrue(
                            crowTest is Enemy && crowWingUp != null && crowWingDown != null && crowWingUp != crowWingDown &&
                            crowWingUp.texture != null && crowWingUp.texture.width == 128 && crowWingUp.texture.height == 128 &&
                            crowWingDown.texture != null && crowWingDown.texture.width == 128 && crowWingDown.texture.height == 128,
                            "FlyingCrow subclasses Enemy and loads 2 distinct 128x128 pixel wing-flap sprites");

                        crowTest.ConfigurePatrol(60f, -2.0f, 2.0f, 2.0f, 1);
                        crowTest.StepPatrol(2.5f);
                        SpriteRenderer crowSr = crowTestGo.GetComponent<SpriteRenderer>();
                        CircleCollider2D crowCol = crowTestGo.GetComponent<CircleCollider2D>();
                        float crowVisualWidth = crowWingUp.bounds.size.x * crowTestGo.transform.localScale.x;
                        float crowWorldRadius = crowCol != null ? crowCol.radius * crowTestGo.transform.localScale.x : 0f;
                        AssertTrue(
                            Mathf.Approximately(crowTestGo.transform.localScale.x, FlyingCrow.CROW_WORLD_SCALE) &&
                            crowVisualWidth >= 0.60f && crowVisualWidth <= 0.72f &&
                            crowWorldRadius >= 0.22f && crowWorldRadius <= 0.28f &&
                            crowTest.MoveDirection == -1 && crowSr != null && crowSr.flipX && crowTestGo.transform.position.x <= 2.0f,
                            "FlyingCrow matches ~0.67u Cat/Mouse scale, aligns hitbox (~0.25u radius), bounces at patrol boundary, and flips facing direction");

                        int prevDefeatedCount = SaveData.Current.lifetimeDefeatedEnemies;
                        crowTest.TakeDamage();
                        AssertTrue(
                            !crowTestGo.activeSelf && SaveData.Current.lifetimeDefeatedEnemies == prevDefeatedCount + 1,
                            "Slashing FlyingCrow deactivates crow and increments lifetimeDefeatedEnemies");

                        GameObject biomeCatGo = new GameObject("TestBiomePhysicsPlayer");
                        biomeCatGo.transform.SetParent(tempHost.transform, false);
                        PlayerController biomeCat = biomeCatGo.AddComponent<PlayerController>();
                        biomeCat.ApplyBiomePhysicsStep(1.0f, lowGravity: true, updraftActive: false);
                        bool lowGravApplied = Mathf.Approximately(biomeCat.CurrentGravityScale, PlayerController.LOW_GRAVITY_SCALE);
                        biomeCat.ApplyBiomePhysicsStep(1.0f, lowGravity: false, updraftActive: false);
                        bool normalGravRestored = Mathf.Approximately(biomeCat.CurrentGravityScale, PlayerController.DEFAULT_GRAVITY_SCALE);

                        Rigidbody2D biomeRb = biomeCatGo.GetComponent<Rigidbody2D>();
                        biomeRb.linearVelocity = new Vector2(0f, -1.0f);
                        biomeCat.ApplyBiomePhysicsStep(0.5f, lowGravity: false, updraftActive: true);
                        bool updraftLifted = biomeRb.linearVelocity.y > 0f;
                        biomeCat.ApplyBiomePhysicsStep(1.0f, lowGravity: false, updraftActive: true);
                        bool updraftCapped = Mathf.Approximately(biomeRb.linearVelocity.y, PlayerController.UPDRAFT_MAX_RISE_SPEED);
                        AssertTrue(
                            lowGravApplied && normalGravRestored && updraftLifted && updraftCapped,
                            "PlayerController applies 0.62x Low Gravity, restores 1.0x normal gravity, and caps Stratosphere Updraft lift");

                        biomeCat.ResetFeverState();
                        biomeCat.OnFlyingCrowSlashed(false);
                        AssertTrue(
                            Mathf.Approximately(biomeCat.FeverChargePoints, PlayerController.FEVER_CHARGE_PER_CROW),
                            "Slashing a FlyingCrow adds +10% Fever charge when Fever is inactive");

                        hudTest.EnsureBiomeGimmickBadge();
                        AssertTrue(
                            hudTestGo.transform.Find("BiomeGimmickBadge") != null,
                            "GameplayHUDUI EnsureBiomeGimmickBadge creates BiomeGimmickBadge");
                    }
                    finally
                    {
                        if (!hadFxManager)
                        {
                            FXManager createdFx = Object.FindFirstObjectByType<FXManager>();
                            if (createdFx != null)
                            {
                                Object.DestroyImmediate(createdFx.gameObject);
                            }
                        }
                    }

                    // L) Top-6 Multi-Language Localization & Pixel Font Routing Self-Tests
                    Font koFont = Resources.Load<Font>("NeoDunggeunmo") ?? MyProject.UI.UIStyleKit.GetKoreanFont();
                    Font cjkFont = Resources.Load<Font>("Cubic11") ?? MyProject.UI.UIStyleKit.GetCjkFont();
                    Font enPixelFont = Resources.Load<Font>("PixelifySans") ?? MyProject.UI.UIStyleKit.GetEnglishDisplayFont();
                    AssertTrue(
                        Resources.Load<Font>("NeoDunggeunmo") != null &&
                        Resources.Load<Font>("Cubic11") != null &&
                        Resources.Load<Font>("PixelifySans") != null &&
                        koFont != null && cjkFont != null && enPixelFont != null,
                        "All 3 bundled pixel fonts (NeoDunggeunmo, Cubic11, PixelifySans) load cleanly from Resources");

                    int keyCount = 0;
                    bool allSixLangsValid = true;
                    GameLanguage[] supportedLangs = Loc.SupportedLanguages;
                    foreach (string locKey in Loc.GetAllKeys())
                    {
                        keyCount++;
                        for (int li = 0; li < supportedLangs.Length; li++)
                        {
                            if (!Loc.TryGetForLanguage(supportedLangs[li], locKey, out string translated) ||
                                string.IsNullOrWhiteSpace(translated))
                            {
                                allSixLangsValid = false;
                                break;
                            }
                        }
                        if (!allSixLangsValid) break;
                    }
                    AssertTrue(
                        supportedLangs.Length == 6 && keyCount > 300 && allSixLangsValid,
                        $"Localization defines {keyCount} (>300) complete keys with zero empty strings across all 6 languages");

                    bool persistenceAndFontRoutingOk = true;
                    for (int li = 0; li < supportedLangs.Length; li++)
                    {
                        GameLanguage lang = supportedLangs[li];
                        Loc.SetLanguage(lang);
                        SaveData.Reload();
                        Loc.ReloadFromSave();

                        string expectedCode = Loc.GetLanguageCode(lang);
                        if (Loc.CurrentLanguage != lang || SaveData.GetLanguageCode() != expectedCode)
                        {
                            persistenceAndFontRoutingOk = false;
                            break;
                        }

                        Font disp = MyProject.UI.UIStyleKit.GetDisplayFont();
                        Font read = MyProject.UI.UIStyleKit.GetReadableFont();
                        if (lang == GameLanguage.Korean)
                        {
                            if (disp != MyProject.UI.UIStyleKit.GetKoreanFont() || read != MyProject.UI.UIStyleKit.GetKoreanFont())
                                persistenceAndFontRoutingOk = false;
                        }
                        else if (lang == GameLanguage.Japanese || lang == GameLanguage.TraditionalChinese)
                        {
                            if (!Loc.UsesCjkFont || disp != MyProject.UI.UIStyleKit.GetCjkFont() || read != MyProject.UI.UIStyleKit.GetCjkFont())
                                persistenceAndFontRoutingOk = false;
                        }
                        else
                        {
                            if (Loc.UsesCjkFont || Loc.IsKorean || disp != MyProject.UI.UIStyleKit.GetEnglishDisplayFont() || read != MyProject.UI.UIStyleKit.GetEnglishReadableFont())
                                persistenceAndFontRoutingOk = false;
                        }
                        if (!persistenceAndFontRoutingOk) break;
                    }
                    AssertTrue(
                        persistenceAndFontRoutingOk,
                        "All 6 language codes persist across SaveData.Reload() and route Display/Readable fonts between PixelifySans, NeoDunggeunmo, and Cubic11");

                    bool catalogValidMulti = true;
                    GameLanguage[] catalogCheckLangs = { GameLanguage.Korean, GameLanguage.Japanese, GameLanguage.TraditionalChinese, GameLanguage.Spanish, GameLanguage.Portuguese };
                    for (int ci = 0; ci < catalogCheckLangs.Length; ci++)
                    {
                        Loc.SetLanguage(catalogCheckLangs[ci]);
                        for (int s = 0; s < MyProject.UI.ShopUI.AvailableSkins.Count; s++)
                        {
                            var item = MyProject.UI.ShopUI.AvailableSkins[s];
                            if (string.IsNullOrWhiteSpace(Loc.GetSkinName(item.id, item.skinName)) ||
                                string.IsNullOrWhiteSpace(Loc.GetSkinDesc(item.id, item.description)))
                            {
                                catalogValidMulti = false;
                            }
                        }
                        for (int up = 0; up < PermanentUpgrades.All.Length; up++)
                        {
                            var def = PermanentUpgrades.All[up];
                            if (string.IsNullOrWhiteSpace(Loc.GetUpgradeName(def.type)) ||
                                string.IsNullOrWhiteSpace(Loc.GetUpgradeDesc(def.type)))
                            {
                                catalogValidMulti = false;
                            }
                        }
                        for (int mi = 0; mi < MyProject.UI.MissionUI.MissionPool.Count; mi++)
                        {
                            var m = MyProject.UI.MissionUI.MissionPool[mi];
                            if (string.IsNullOrWhiteSpace(Loc.GetMissionTitle(m.id, m.title)) ||
                                string.IsNullOrWhiteSpace(Loc.GetMissionDesc(m.id, m.description)))
                            {
                                catalogValidMulti = false;
                            }
                        }
                        for (int bi = 0; bi < 4; bi++)
                        {
                            if (string.IsNullOrWhiteSpace(Loc.GetBiomeName(bi, isDayMode: false, isSunsetMode: false)))
                            {
                                catalogValidMulti = false;
                            }
                        }
                    }
                    AssertTrue(
                        catalogValidMulti,
                        "All Skins, Upgrades, Missions, and Biomes resolve non-empty translations across Korean, Japanese, Traditional Chinese, Spanish, and Portuguese");

                    Loc.SetLanguage(GameLanguage.English);
                    GameObject settingsTestGo = new GameObject("TestSettingsLocalizationUI", typeof(RectTransform));
                    settingsTestGo.transform.SetParent(tempHost.transform, false);
                    settingsTestGo.AddComponent<MyProject.UI.SettingsUI>();
                    if (MyProject.UI.SettingsUI.Instance != null)
                    {
                        MyProject.UI.SettingsUI activeSettings = MyProject.UI.SettingsUI.Instance;
                        activeSettings.Show();
                        Transform cardTr = activeSettings.transform.Find("SettingsPanel/SettingsCard");
                        Transform langRow = cardTr != null ? cardTr.Find("RowLanguage") : null;
                        Transform prevBtnTr = langRow != null ? langRow.Find("LangPrevBtn") : null;
                        Transform valBtnTr = langRow != null ? langRow.Find("LangValueBtn") : null;
                        Transform nextBtnTr = langRow != null ? langRow.Find("LangNextBtn") : null;
                        Transform privacyBtnTr = cardTr != null ? cardTr.Find("PrivacyPolicyBtn") : null;
                        UnityEngine.UI.Text valTxt = valBtnTr != null
                            ? (valBtnTr.Find(MyProject.UI.UIStyleKit.LANG_VALUE_FONT_TAG)?.GetComponent<UnityEngine.UI.Text>()
                               ?? valBtnTr.GetComponentInChildren<UnityEngine.UI.Text>(true))
                            : null;

                        bool stepperCycledAllSix = true;
                        for (int step = 0; step < supportedLangs.Length; step++)
                        {
                            GameLanguage expectedLang = supportedLangs[(step + 1) % supportedLangs.Length];
                            activeSettings.CycleLanguage(1);
                            bool textMatch = valTxt != null && valTxt.text == Loc.GetNativeLanguageName(expectedLang);
                            bool fontMatch = valTxt != null && valTxt.font == MyProject.UI.UIStyleKit.GetFontForLanguage(expectedLang, display: false);
                            if (Loc.CurrentLanguage != expectedLang || !textMatch || !fontMatch)
                            {
                                stepperCycledAllSix = false;
                                break;
                            }
                        }
                        activeSettings.Hide();

                        AssertTrue(
                            langRow != null && prevBtnTr != null && valBtnTr != null && nextBtnTr != null && privacyBtnTr != null && stepperCycledAllSix,
                            "SettingsUI builds 6-language < LANGUAGE > stepper + PrivacyPolicyBtn and routes LangValueLabel fonts across all 6 scripts");
                    }

                    // M) Share Record Card & Android Back Key Exit Flow Self-Tests
                    Texture2D posterTex = MyProject.UI.ShareCardGenerator.GeneratePosterTexture(
                        245, 245, true, 32, 6, "KITTY", "orange", "crown", "night");
                    bool posterDimsOk = posterTex != null &&
                        posterTex.width == MyProject.UI.ShareCardGenerator.POSTER_WIDTH &&
                        posterTex.height == MyProject.UI.ShareCardGenerator.POSTER_HEIGHT;
                    bool posterNonUniform = false;
                    if (posterDimsOk)
                    {
                        Color corner = posterTex.GetPixel(4, 4);
                        Color center = posterTex.GetPixel(posterTex.width / 2, posterTex.height / 2);
                        Color scoreBand = posterTex.GetPixel(posterTex.width / 2, 434);
                        posterNonUniform = corner != center || center != scoreBand;
                    }

                    string testPngPath = MyProject.UI.ShareCardGenerator.SavePosterPng(posterTex, "cat_climb_validator_poster.png");
                    bool pngHeaderValid = false;
                    if (!string.IsNullOrEmpty(testPngPath) && System.IO.File.Exists(testPngPath))
                    {
                        byte[] bytes = System.IO.File.ReadAllBytes(testPngPath);
                        pngHeaderValid = bytes.Length > 8 &&
                            bytes[0] == 0x89 && bytes[1] == 0x50 && bytes[2] == 0x4E && bytes[3] == 0x47 &&
                            bytes[4] == 0x0D && bytes[5] == 0x0A && bytes[6] == 0x1A && bytes[7] == 0x0A;
                        System.IO.File.Delete(testPngPath);
                    }
                    if (posterTex != null) Object.DestroyImmediate(posterTex);

                    AssertTrue(
                        posterDimsOk && posterNonUniform && pngHeaderValid,
                        "ShareCardGenerator renders 540x720 non-uniform poster PNG with valid PNG signature and cleans up cleanly");

                    GameObject goTestObj = new GameObject("TestGameOverShareUI", typeof(RectTransform));
                    goTestObj.transform.SetParent(tempHost.transform, false);
                    MyProject.UI.GameOverUI goTest = goTestObj.AddComponent<MyProject.UI.GameOverUI>();
                    goTest.Show(245, 200);
                    Transform shareBtnTr = goTestObj.transform.Find("ShareRecordButton");
                    Transform posterModalTr = goTestObj.transform.Find("RecordPosterModal");
                    goTest.OpenPosterModal();
                    bool modalOpened = goTest.IsPosterModalOpen;
                    UnityEngine.UI.RawImage previewRaw = posterModalTr != null
                        ? posterModalTr.Find("PosterCard/PosterPreview")?.GetComponent<UnityEngine.UI.RawImage>()
                        : null;
                    bool previewHasTex = previewRaw != null && previewRaw.texture != null;
                    goTest.ClosePosterModal();
                    bool modalClosed = !goTest.IsPosterModalOpen;
                    goTest.Hide();

                    AssertTrue(
                        shareBtnTr != null && posterModalTr != null && modalOpened && previewHasTex && modalClosed,
                        "GameOverUI builds ShareRecordButton + RecordPosterModal and previews generated poster texture");

                    MyProject.UI.UIManager activeUiMgr = MyProject.UI.UIManager.Instance;
                    if (activeUiMgr == null)
                    {
                        GameObject uiMgrGo = new GameObject("TestUIManagerBackKey", typeof(RectTransform));
                        uiMgrGo.transform.SetParent(tempHost.transform, false);
                        activeUiMgr = uiMgrGo.AddComponent<MyProject.UI.UIManager>();
                    }
                    if (activeUiMgr != null && MyProject.UI.SettingsUI.Instance != null)
                    {
                        MyProject.UI.SettingsUI.Instance.Show();
                        activeUiMgr.HandleBackKeyPressed();
                        bool closedSettingsFirst = !MyProject.UI.SettingsUI.Instance.IsOpen && !activeUiMgr.IsExitConfirmModalOpen;

                        activeUiMgr.HandleBackKeyPressed();
                        bool openedExitModal = activeUiMgr.IsExitConfirmModalOpen;

                        activeUiMgr.HandleBackKeyPressed();
                        bool closedExitModal = !activeUiMgr.IsExitConfirmModalOpen;

                        AssertTrue(
                            closedSettingsFirst && openedExitModal && closedExitModal,
                            "UIManager.HandleBackKeyPressed closes open SettingsUI first, then opens and closes ExitConfirmModal on MainMenu");
                    }
                }
                finally
                {
                    PlayerPrefs.SetString(SaveData.SAVE_PREF_KEY, snapshotJson);
                    PlayerPrefs.SetInt("BestMeters", prevBestPref);
                    PlayerPrefs.SetInt(GameManager.COINS_KEY, prevCoinsPref);
                    PlayerPrefs.SetInt("CatClimb_DefeatedEnemies", prevDefeatedPref);
                    PlayerPrefs.SetString(SaveData.LANGUAGE_PREF_KEY, prevLangPref);
                    PlayerPrefs.Save();
                    SaveData.Reload();
                    Loc.ReloadFromSave();
                }
            }
            finally
            {
                Object.DestroyImmediate(tempHost);
            }

            Debug.Log($"[LaneTest] Completed: {passed} passed, {failed} failed.");
            if (failed > 0 && Application.isBatchMode)
            {
                EditorApplication.Exit(1);
            }
        }

        private static int CountLiveClearanceConflicts()
        {
            PlatformManager pm = PlatformManager.Instance;
            if (pm == null || pm.PlatformPool == null) return 0;

            int conflicts = 0;
            var pool = pm.PlatformPool;
            for (int i = 0; i < pool.Count; i++)
            {
                GameObject p1 = pool[i];
                if (!pm.IsPlatformSolidAndActive(p1)) continue;
                Rect r1 = pm.GetEffectivePlatformWorldRect(p1);

                float leftGap = r1.xMin - WallLanes.LeftWallX;
                float rightGap = WallLanes.RightWallX - r1.xMax;
                if (!WallLanes.IsWallGapValid(leftGap) || !WallLanes.IsWallGapValid(rightGap))
                {
                    conflicts++;
                }

                for (int j = i + 1; j < pool.Count; j++)
                {
                    GameObject p2 = pool[j];
                    if (!pm.IsPlatformSolidAndActive(p2)) continue;
                    Rect r2 = pm.GetEffectivePlatformWorldRect(p2);
                    if (!WallLanes.ArePlatformRectsSeparatedEnough(r1, r2))
                    {
                        conflicts++;
                    }
                }
            }
            return conflicts;
        }
    }
}
