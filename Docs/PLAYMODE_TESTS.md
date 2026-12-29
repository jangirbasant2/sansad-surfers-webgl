# PlayMode results

Unity 6000.3.31f1 batchmode completed the collision and pacing suite with **12/12 passed**.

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

The allocation test reported 0 managed bytes for 1,000 isolated runner simulation steps. The six collision and retry cases all passed.
