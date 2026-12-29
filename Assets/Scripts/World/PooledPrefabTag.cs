using UnityEngine;

namespace SansadSurfers.World
{
    public class PooledPrefabTag : MonoBehaviour
    {
        public GameObject sourcePrefab;
        private Collider[] _obstacleColliders;

        public void RestoreObstacleColliders()
        {
            if (_obstacleColliders == null)
            {
                var obstacles = GetComponentsInChildren<ObstacleCollider>(true);
                _obstacleColliders = new Collider[obstacles.Length];
                for (int i = 0; i < obstacles.Length; i++)
                    _obstacleColliders[i] = obstacles[i].GetComponent<Collider>();
            }
            for (int i = 0; i < _obstacleColliders.Length; i++)
                if (_obstacleColliders[i] != null) _obstacleColliders[i].enabled = true;
        }
    }
}
