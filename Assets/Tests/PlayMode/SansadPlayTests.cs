using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using SansadSurfers.Core;
using SansadSurfers.Player;

namespace SansadSurfers.Tests.PlayMode
{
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
