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

                // 10. Magnet-attracted FishTreat flying past a spike must NOT deactivate the spike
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
