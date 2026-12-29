using UnityEngine;
using SansadSurfers.Core;

namespace SansadSurfers.World
{
    public class ObstacleCollider : MonoBehaviour
    {
        public ObstacleKind kind = ObstacleKind.TrainFrontFatal;
        public string headlineCause = "an unscheduled express coach";

        private void Awake()
        {
            int layer = kind == ObstacleKind.RampSlope ? GameLayers.Ramp :
                kind == ObstacleKind.BarrierLowJump || kind == ObstacleKind.BarrierHighRoll
                    ? GameLayers.Barrier : GameLayers.Train;
            gameObject.layer = layer;
            GameLayers.TrySetTag(gameObject, layer == GameLayers.Ramp ? GameLayers.TagRamp :
                layer == GameLayers.Barrier ? GameLayers.TagBarrier : GameLayers.TagTrain);
        }
    }
}
