#if UNITY_WEBGL && !UNITY_EDITOR
using UnityEngine;
using SansadSurfers.World;

namespace SansadSurfers.Core
{
    internal static class WebReactionVerification
    {
        public static void Run(GameManager game, DeathCause cause)
        {
            game.StartNewRun();
            var runner = game.runner;
            if (cause == DeathCause.AutoShield) game.TryActivateAutoShield();
            var kind = cause == DeathCause.LowBarrier ? ObstacleKind.BarrierLowJump :
                cause == DeathCause.OverheadGantry ? ObstacleKind.BarrierHighRoll :
                cause == DeathCause.GuardCatch ? ObstacleKind.TrainSideStumble : ObstacleKind.TrainFrontFatal;
            var obstacle = MakeObstacle(kind);
            runner.StepSimulation(0.1f, true);
            obstacle.SetActive(false);
            Object.Destroy(obstacle);
            if (cause != DeathCause.GuardCatch) return;
            runner.StepSimulation(1.3f, true);
            var body = runner.GetComponent<Rigidbody>();
            body.position = Vector3.zero;
            runner.transform.position = Vector3.zero;
            runner.TryChangeLane(-runner.CurrentLane);
            Physics.SyncTransforms();
            obstacle = MakeObstacle(kind);
            runner.StepSimulation(0.1f, true);
            obstacle.SetActive(false);
            Object.Destroy(obstacle);
        }

        private static GameObject MakeObstacle(ObstacleKind kind)
        {
            var go = new GameObject("Verification obstacle");
            go.layer = GameLayers.Train;
            go.transform.position = new Vector3(0f, kind == ObstacleKind.BarrierLowJump ? 0.5f : 1.4f, 1.5f);
            var box = go.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(2f, kind == ObstacleKind.BarrierLowJump ? 1f : 2.8f, 0.3f);
            go.AddComponent<ObstacleCollider>().kind = kind;
            Physics.SyncTransforms();
            return go;
        }
    }
}
#endif
