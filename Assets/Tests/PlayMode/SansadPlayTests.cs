using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using SansadSurfers.Core;
using SansadSurfers.Player;
using SansadSurfers.World;
using SansadSurfers.Audio;
using SansadSurfers.UI;

namespace SansadSurfers.Tests.PlayMode
{
    public class CollisionPlayTests
    {
        private GameManager _game;
        private TrackGenerator _track;
        private readonly System.Collections.Generic.List<GameObject> _objects = new System.Collections.Generic.List<GameObject>();
        private static readonly Vector3 TestOrigin = new Vector3(0f, 0f, 5000f);

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            var load = SceneManager.LoadSceneAsync("Main", LoadSceneMode.Single);
            while (!load.isDone) yield return null;
            yield return null;
            _game = GameManager.Instance;
            Assert.IsNotNull(_game);
            _game.StartNewRun();
            _track = _game.trackGenerator;
            _game.trackGenerator = null;
            PlaceRunner(TestOrigin);
        }

        private void PlaceRunner(Vector3 position)
        {
            var runner = _game.runner;
            runner.GetComponent<Rigidbody>().position = position;
            runner.transform.position = position;
            Physics.SyncTransforms();
        }

        private BoxCollider Obstacle(ObstacleKind kind, Vector3 center, Vector3 size)
        {
            var go = new GameObject("Test " + kind);
            _objects.Add(go);
            go.transform.position = center;
            var box = go.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = size;
            var obstacle = go.AddComponent<ObstacleCollider>();
            obstacle.kind = kind;
            go.layer = GameLayers.Train;
            Physics.SyncTransforms();
            return box;
        }

        [UnityTest]
        public IEnumerator Simulation_ReportsManagedAllocations()
        {
            var runner = _game.runner;
            for (int i = 0; i < 10; i++) runner.StepSimulation(0.02f, true);
            long before = System.GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 1000; i++) runner.StepSimulation(0.02f, true);
            long bytes = System.GC.GetAllocatedBytesForCurrentThread() - before;
            Debug.Log("[SansadSimulationMetrics] 1000 isolated simulation steps, managed bytes=" + bytes);
            Assert.IsFalse(runner.IsDead);
            yield break;
        }

        [UnityTest]
        public IEnumerator FrontHit_IsFatal()
        {
            Obstacle(ObstacleKind.TrainFrontFatal, TestOrigin + new Vector3(0f, 1.4f, 1.5f), new Vector3(2f, 2.8f, 0.3f));
            _game.runner.StepSimulation(0.1f, true);
            Assert.IsTrue(_game.runner.IsDead);
            Assert.AreEqual(GameState.Ended, _game.State);
            AssertReaction(DeathCause.FrontTrain, RunnerAnimPose.TrainRecoil);
            yield break;
        }

        private void AssertReaction(DeathCause cause, RunnerAnimPose pose)
        {
            Assert.AreEqual(cause, _game.LastDeathCause);
            Assert.AreEqual(cause, _game.audioManager.LastDeathReaction);
            var animator = _game.runner.GetComponentInChildren<ProceduralCharacterAnimator>();
            Assert.IsNotNull(animator);
            Assert.AreEqual(pose, animator.CurrentPose);
            Assert.IsFalse(string.IsNullOrEmpty(_game.LastHeadline));
        }

        [UnityTest]
        public IEnumerator LowBarrier_TripsWithDistinctReaction()
        {
            Obstacle(ObstacleKind.BarrierLowJump, TestOrigin + new Vector3(0f, 0.5f, 1.5f), new Vector3(2f, 1f, 0.3f));
            _game.runner.StepSimulation(0.1f, true);
            Assert.IsTrue(_game.runner.IsDead);
            AssertReaction(DeathCause.LowBarrier, RunnerAnimPose.Trip);
            Assert.IsNotNull(_game.audioManager.GetDeathClip(DeathAudioSlot.LowTrip));
            yield break;
        }

        [UnityTest]
        public IEnumerator OverheadGantry_BonksWithDistinctReaction()
        {
            Obstacle(ObstacleKind.BarrierHighRoll, TestOrigin + new Vector3(0f, 1.4f, 1.5f), new Vector3(2f, 2.8f, 0.3f));
            _game.runner.StepSimulation(0.1f, true);
            Assert.IsTrue(_game.runner.IsDead);
            AssertReaction(DeathCause.OverheadGantry, RunnerAnimPose.HeadBonk);
            Assert.IsNotNull(_game.audioManager.GetDeathClip(DeathAudioSlot.OverheadBonk));
            yield break;
        }

        [UnityTest]
        public IEnumerator Pace_StartsSlowAndEasesToCap()
        {
            var runner = _game.runner;
            Assert.AreEqual(8f, runner.CurrentSpeed, 0.01f);
            Assert.AreEqual(8f, RunnerController.CalculatePace(0f, 110f, 8f, 24f), 0.01f);
            Assert.Less(RunnerController.CalculatePace(5f, 110f, 8f, 24f), 8.2f);
            Assert.AreEqual(16f, RunnerController.CalculatePace(55f, 110f, 8f, 24f), 0.01f);
            Assert.AreEqual(24f, RunnerController.CalculatePace(150f, 110f, 8f, 24f), 0.01f);
            Assert.Less(TrackGenerator.WaveSpacing(8f), TrackGenerator.WaveSpacing(24f));
            Assert.LessOrEqual(TrackGenerator.WaveSpacing(24f), 15.5f);
            runner.StepSimulation(0.5f, true);
            Assert.GreaterOrEqual(runner.CurrentSpeed, 8f);
            Assert.Less(runner.CurrentSpeed, 8.1f);
            yield break;
        }

        [UnityTest]
        public IEnumerator Guide_ShowsDevicePromptsAndDismissesIndividually()
        {
            SaveData.Current.showControlsGuide = true;
            _game.uiManager.ShowOpeningGuide();
            var guide = _game.uiManager.OpeningGuide;
            Assert.IsNotNull(guide);
            guide.Show(false);
            Assert.AreEqual(4, guide.VisibleCount);
            _game.runnerInput.TriggerJump();
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.AreEqual(3, guide.VisibleCount);
            guide.Show(true);
            Assert.AreEqual(4, guide.VisibleCount);
            guide.Dismiss(BufferedAction.Left);
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.AreEqual(3, guide.VisibleCount);
            guide.Hide();
        }

        [UnityTest]
        public IEnumerator SideScrape_ThenSecondScrape_EndsRun()
        {
            var first = Obstacle(ObstacleKind.TrainSideStumble, TestOrigin + new Vector3(0f, 1.4f, 1.5f), new Vector3(2f, 2.8f, 0.3f));
            _game.runner.StepSimulation(0.1f, true);
            Assert.IsTrue(_game.runner.IsStumbled);
            Assert.IsFalse(_game.runner.IsDead);
            first.enabled = false;
            _game.runner.StepSimulation(1.3f, true);
            PlaceRunner(TestOrigin);
            _game.runner.TryChangeLane(-_game.runner.CurrentLane);
            Obstacle(ObstacleKind.TrainSideStumble, TestOrigin + new Vector3(0f, 1.4f, 1.5f), new Vector3(2f, 2.8f, 0.3f));
            _game.runner.StepSimulation(0.1f, true);
            Assert.IsTrue(_game.runner.IsDead);
            Assert.AreEqual(GameState.Ended, _game.State);
            AssertReaction(DeathCause.GuardCatch, RunnerAnimPose.Surrender);
            yield break;
        }

        [UnityTest]
        public IEnumerator TenCoins_AreCollectedOnce()
        {
            for (int i = 0; i < 10; i++)
            {
                var go = new GameObject("Test coin");
                _objects.Add(go);
                go.transform.position = TestOrigin;
                var sphere = go.AddComponent<SphereCollider>();
                sphere.isTrigger = true;
                sphere.radius = 1.05f;
                var coin = go.AddComponent<CollectibleItem>();
                coin.Initialize(TestOrigin, true);
            }
            Physics.SyncTransforms();
            _game.runner.StepSimulation(0.02f, true);
            Assert.AreEqual(10, _game.RunCoins);
            _game.runner.StepSimulation(0.02f, true);
            Assert.AreEqual(10, _game.RunCoins);
            yield break;
        }

        [UnityTest]
        public IEnumerator RoofLanding_RemainsGrounded()
        {
            Obstacle(ObstacleKind.TrainRoofWalkable, TestOrigin + new Vector3(0f, 3.1f, 0.5f), new Vector3(2f, 0.2f, 6f));
            PlaceRunner(TestOrigin + Vector3.up * 3.2f);
            _game.runner.StepSimulation(0.02f, true);
            Assert.IsFalse(_game.runner.IsDead);
            Assert.IsTrue(_game.runner.IsGrounded);
            yield break;
        }

        [UnityTest]
        public IEnumerator ShieldHit_ConsumesShieldAndSurvives()
        {
            Assert.IsTrue(_game.TryActivateAutoShield());
            Obstacle(ObstacleKind.TrainFrontFatal, TestOrigin + new Vector3(0f, 1.4f, 1.5f), new Vector3(2f, 2.8f, 0.3f));
            _game.runner.StepSimulation(0.1f, true);
            Assert.IsFalse(_game.runner.IsDead);
            Assert.IsFalse(_game.runner.IsAutoShieldActive);
            Assert.AreEqual(GameState.Playing, _game.State);
            Assert.AreEqual(DeathCause.AutoShield, _game.LastDeathCause);
            Assert.AreEqual(DeathCause.AutoShield, _game.audioManager.LastDeathReaction);
            yield break;
        }

        [UnityTest]
        public IEnumerator Retry_ResetsCollisionAndRunState()
        {
            Obstacle(ObstacleKind.TrainFrontFatal, TestOrigin + new Vector3(0f, 1.4f, 1.5f), new Vector3(2f, 2.8f, 0.3f));
            _game.runner.StepSimulation(0.1f, true);
            Assert.IsTrue(_game.runner.IsDead);
            _game.trackGenerator = _track;
            _game.StartNewRun();
            Assert.AreEqual(GameState.Playing, _game.State);
            Assert.IsFalse(_game.runner.IsDead);
            Assert.IsFalse(_game.runner.IsStumbled);
            Assert.AreEqual(0, _game.runner.CurrentLane);
            Assert.AreEqual(0, _game.RunCoins);
            Assert.AreEqual(0, _game.RunScore);
            yield break;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (_game != null)
            {
                _game.trackGenerator = _track;
                _game.ResetToTitleState();
            }
            for (int i = 0; i < _objects.Count; i++)
                if (_objects[i] != null) Object.Destroy(_objects[i]);
            _objects.Clear();
            yield return null;
        }
    }

    public class SansadPlayTests
    {
        [UnityTest]
        public IEnumerator MainScene_FullLoopPauseEndAndCleanRestart()
        {
            SaveData.ResetForTests();
            SaveData.Current.disclaimerAccepted = true;
            SaveData.Save();

            var op = SceneManager.LoadSceneAsync("Main", LoadSceneMode.Single);
            while (!op.isDone) yield return null;
            yield return null;

            var gm = GameManager.Instance;
            Assert.IsNotNull(gm, "GameManager missing");
            Assert.IsNotNull(gm.runner, "Runner missing");
            Assert.IsNotNull(gm.trackGenerator, "TrackGenerator missing");
            Assert.AreEqual(GameState.Title, gm.State);

            gm.StartNewRun();
            yield return null;
            Assert.AreEqual(GameState.Playing, gm.State);

            // Lane clamping [-1, 1]
            Assert.AreEqual(0, gm.runner.CurrentLane);
            Assert.IsTrue(gm.runner.TryChangeLane(-1));
            Assert.AreEqual(-1, gm.runner.CurrentLane);
            Assert.IsFalse(gm.runner.TryChangeLane(-1), "Cannot go past left lane -1");
            Assert.IsTrue(gm.runner.TryChangeLane(1));
            Assert.IsTrue(gm.runner.TryChangeLane(1));
            Assert.AreEqual(1, gm.runner.CurrentLane);
            Assert.IsFalse(gm.runner.TryChangeLane(1), "Cannot go past right lane +1");

            // Jump & Roll physics
            Assert.IsTrue(gm.runner.TryJump());
            Assert.IsFalse(gm.runner.IsGrounded);
            gm.runner.TryRoll();
            Assert.IsTrue(gm.runner.IsRolling);

            // Simulate forward progress -> TrackGenerator recycling check & score accumulation
            float t = 0f;
            while (t < 0.8f)
            {
                t += Time.deltaTime;
                yield return null;
            }
            Assert.Greater(gm.runner.DistanceRun, 5f);
            Assert.Greater(gm.RunScore, 0);

            // Coin + Multiplier math
            int beforeCoins = gm.RunCoins;
            gm.NotifyPowerUpCollected(PowerUpType.ExitPoll2x, Vector3.zero);
            Assert.AreEqual(2, gm.ActiveMultiplier);
            gm.NotifyCoinCollected(Vector3.zero);
            Assert.AreEqual(beforeCoins + 1, gm.RunCoins);

            // Pause & Resume
            gm.TogglePause();
            Assert.AreEqual(GameState.Paused, gm.State);
            Assert.AreEqual(0f, Time.timeScale, 0.001f);
            gm.TogglePause();
            Assert.IsTrue(gm.IsResuming);
            yield return new WaitForSecondsRealtime(3.2f);
            Assert.AreEqual(GameState.Playing, gm.State);
            Assert.AreEqual(1f, Time.timeScale, 0.001f);

            // Game Over & Clean Restart
            gm.NotifyCrash("test express");
            Assert.AreEqual(GameState.Ended, gm.State);
            Assert.IsFalse(string.IsNullOrEmpty(gm.LastHeadline));

            gm.StartNewRun();
            yield return null;
            Assert.AreEqual(GameState.Playing, gm.State);
            Assert.AreEqual(0, gm.RunScore);
            Assert.AreEqual(0, gm.RunCoins);
            Assert.AreEqual(1, gm.ActiveMultiplier);
            Assert.AreEqual(0, gm.runner.CurrentLane);

            SaveData.ResetForTests();
        }
    }
}
