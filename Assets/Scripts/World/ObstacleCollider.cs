using UnityEngine;
using SansadSurfers.Core;

namespace SansadSurfers.World
{
    public class ObstacleCollider : MonoBehaviour
    {
        public ObstacleKind kind = ObstacleKind.TrainFrontFatal;
        public string headlineCause = "an unscheduled express coach";
    }
}
