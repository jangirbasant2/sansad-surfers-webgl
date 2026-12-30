# Test results

Unity 6000.3.31f1 batchmode completed both suites cleanly after the Visual, Character, Sign & Menu Overhaul (PlayMode duration `14.84s`, EditMode duration `0.95s`):

## EditMode (4/4 passed)

| Test | Result |
|---|---|
| CharacterRoster_HasAtLeast4ParodyCharactersAndZeroRealNames | Passed |
| MaterialsAndPrefabs_HaveValidShadersAndBaseMaps | Passed |
| Palette_ParsesNonEmptyDistinctColors | Passed |
| SaveData_UnlockAndPersist_WorksAndChecksCoins | Passed |

## PlayMode (12/12 passed)

| Test | Result |
|---|---|
| FrontHit_IsFatal | Passed |
| SideScrape_ThenSecondScrape_EndsRun | Passed |
| TenCoins_AreCollectedOnce | Passed |
| RoofLanding_RemainsGrounded | Passed |
| ShieldHit_ConsumesShieldAndSurvives | Passed |
| Retry_ResetsCollisionAndRunState | Passed |
| MainScene_FullLoopPauseEndAndCleanRestart | Passed |
| Simulation_ReportsManagedAllocations | Passed |
| LowBarrier_TripsWithDistinctReaction | Passed |
| OverheadGantry_BonksWithDistinctReaction | Passed |
| Pace_StartsSlowAndEasesToCap | Passed |
| Guide_ShowsDevicePromptsAndDismissesIndividually | Passed |

The allocation test reported 0 managed bytes for 1,000 isolated runner simulation steps. All six core collision, coin, roof, shield, and retry cases passed.
