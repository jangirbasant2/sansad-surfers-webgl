using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;
using SansadSurfers.Core;
using SansadSurfers.Player;

namespace SansadSurfers.World
{
    public class TrackGenerator : MonoBehaviour
    {
        private const float LaneWidth = 2.6f;
        private const int ActiveAheadCount = 7;

        [Header("Prefabs (Assigned by Scene Setup)")]
        public TrackChunk chunkPrefab;
        public GameObject[] trainPrefabs; // 0: VB Blue, 1: VB Saffron, 2: ICF Blue, 3: Rajdhani, 4: Mumbai Local
        public GameObject rampPrefab;
        public GameObject barrierLowPrefab;
        public GameObject barrierHighPrefab;
        public GameObject coinPrefab;
        public GameObject[] powerUpPrefabs; // 0: Magnet, 1: Kettle, 2: Springs, 3: 2x
        public GameObject fobPrefab;
        public Transform sansadDomeHorizon;

        private ObjectPool<TrackChunk> _chunkPool;
        private readonly Dictionary<GameObject, Queue<GameObject>> _subPools = new Dictionary<GameObject, Queue<GameObject>>();
        private readonly List<TrackChunk> _activeChunks = new List<TrackChunk>();
        private readonly List<CollectibleItem> _activeCoins = new List<CollectibleItem>();
        private GameObject _menuBgTrain;
        private float _menuTrainZ = 38f;

        private Transform _player;
        private float _nextSpawnZ;
        private int _chunkIndex;
        private System.Random _rng;
        private bool _highScenery;

        public static float WaveSpacing(float speed) => Mathf.Clamp(speed * 0.68f, 8f, 15.5f);

        private static readonly (string en, string hi)[] StationNames = new[]
        {
            ("SANSAD JUNCTION", "संसद जंक्शन"),
            ("JUMLA NAGAR", "जुमला नगर"),
            ("CHAI CHOWK", "चाय चौक"),
            ("KURSI NAGRI", "कुर्सी नगरी"),
            ("LOKTANTRA TERMINUS", "लोकतंत्र टर्मिनस"),
            ("PLATFORM PATA NAHIN", "प्लेटफॉर्म पता नहीं"),
            ("CHAI JUNCTION EAST WEST", "चाय जंक्शन ईस्ट वेस्ट")
        };

        public void InitializeGenerator(Transform playerTransform)
        {
            _player = playerTransform;
            if (_chunkPool == null)
            {
                _chunkPool = new ObjectPool<TrackChunk>(
                    createFunc: () => Instantiate(chunkPrefab, transform),
                    actionOnGet: c => c.gameObject.SetActive(true),
                    actionOnRelease: ReleaseChunkContents,
                    actionOnDestroy: c => { if (c != null) Destroy(c.gameObject); },
                    collectionCheck: false,
                    defaultCapacity: 14,
                    maxSize: 22
                );
                PrewarmSubPools();
            }
            ResetTrack();
        }

        private void PrewarmSubPools()
        {
            PrewarmPrefab(rampPrefab, 8);
            PrewarmPrefab(barrierLowPrefab, 14);
            PrewarmPrefab(barrierHighPrefab, 12);
            PrewarmPrefab(coinPrefab, 160);
            PrewarmPrefab(fobPrefab, 3);
            if (trainPrefabs != null)
            {
                foreach (var t in trainPrefabs) PrewarmPrefab(t, 6);
            }
            if (powerUpPrefabs != null)
            {
                foreach (var p in powerUpPrefabs) PrewarmPrefab(p, 4);
            }
        }

        private void PrewarmPrefab(GameObject prefab, int count)
        {
            if (prefab == null) return;
            if (!_subPools.TryGetValue(prefab, out var q))
            {
                q = new Queue<GameObject>();
                _subPools[prefab] = q;
            }
            for (int i = 0; i < count; i++)
            {
                var inst = Instantiate(prefab, transform);
                inst.SetActive(false);
                q.Enqueue(inst);
            }
        }

        private GameObject RentFromPool(GameObject prefab, Transform parent)
        {
            if (prefab == null) return null;
            if (!_subPools.TryGetValue(prefab, out var q))
            {
                q = new Queue<GameObject>();
                _subPools[prefab] = q;
            }

            GameObject go = null;
            while (q.Count > 0 && go == null)
            {
                go = q.Dequeue();
            }
            if (go == null)
            {
                go = Instantiate(prefab, parent);
            }
            go.transform.SetParent(parent, false);
            go.SetActive(true);
            return go;
        }

        private void ReturnToPool(GameObject prefabKey, GameObject instance)
        {
            if (instance == null || prefabKey == null) return;
            instance.SetActive(false);
            instance.transform.SetParent(transform, false);
            if (!_subPools.TryGetValue(prefabKey, out var q))
            {
                q = new Queue<GameObject>();
                _subPools[prefabKey] = q;
            }
            q.Enqueue(instance);
        }

        public void ResetTrack()
        {
            for (int i = _activeChunks.Count - 1; i >= 0; i--)
            {
                _chunkPool.Release(_activeChunks[i]);
            }
            _activeChunks.Clear();
            _activeCoins.Clear();

            _rng = new System.Random(20261229);
            _nextSpawnZ = -90f;
            _chunkIndex = 0;
            _highScenery = SaveData.Current.highQuality;

            for (int i = 0; i < ActiveAheadCount + 3; i++)
            {
                SpawnNextChunk();
            }
        }

        public void UpdateMenuBackground(float dt)
        {
            if (sansadDomeHorizon != null)
            {
                // Place Parliament dome cleanly in front of rear Main Menu camera looking toward -Z
                sansadDomeHorizon.position = new Vector3(0f, -4f, -142f);
            }
            if (_menuBgTrain == null && trainPrefabs != null && trainPrefabs.Length > 0 && trainPrefabs[0] != null)
            {
                _menuBgTrain = Instantiate(trainPrefabs[0], transform);
                _menuBgTrain.name = "MenuBackgroundTrain";
                foreach (var col in _menuBgTrain.GetComponentsInChildren<Collider>(true)) col.enabled = false;
                foreach (var obs in _menuBgTrain.GetComponentsInChildren<ObstacleCollider>(true)) obs.enabled = false;
                var mover = _menuBgTrain.GetComponent<TrainMover>();
                if (mover != null) mover.enabled = false;
                _menuTrainZ = -88f;
            }
            if (_menuBgTrain != null)
            {
                _menuBgTrain.SetActive(true);
                _menuTrainZ += dt * 11.5f;
                if (_menuTrainZ > 36f) _menuTrainZ = -96f;
                // Nose points +Z toward Menu camera while gliding past on outer track (+2.6 = screen-left from Title camera)
                _menuBgTrain.transform.position = new Vector3(LaneWidth, 0f, _menuTrainZ);
                _menuBgTrain.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            }
        }

        public void HideMenuBackground()
        {
            if (_menuBgTrain != null) _menuBgTrain.SetActive(false);
        }

        private void ReleaseChunkContents(TrackChunk chunk)
        {
            for (int i = 0; i < chunk.activeSpawnedItems.Count; i++)
            {
                var item = chunk.activeSpawnedItems[i];
                if (item == null) continue;
                var link = item.GetComponent<PooledPrefabTag>();
                if (link != null && link.sourcePrefab != null)
                {
                    var coinComp = item.GetComponent<CollectibleItem>();
                    if (coinComp != null) _activeCoins.Remove(coinComp);
                    ReturnToPool(link.sourcePrefab, item);
                }
                else
                {
                    item.SetActive(false);
                }
            }
            chunk.activeSpawnedItems.Clear();
            chunk.gameObject.SetActive(false);
        }

        public void UpdateTrack(RunnerController runner)
        {
            if (runner == null) return;
            float pz = runner.transform.position.z;
            if (_highScenery != SaveData.Current.highQuality)
            {
                _highScenery = SaveData.Current.highQuality;
                for (int i = 0; i < _activeChunks.Count; i++)
                    _activeChunks[i].SetScenery(_activeChunks[i].SceneryIndex, _highScenery);
            }

            if (sansadDomeHorizon != null)
            {
                sansadDomeHorizon.position = new Vector3(0f, -4f, pz + 148f);
            }

            // Magnet attraction check + crisp near-proximity micro-arc across active coins
            Vector3 playerFocus = runner.transform.position + Vector3.up * 0.85f;
            for (int i = _activeCoins.Count - 1; i >= 0; i--)
            {
                var c = _activeCoins[i];
                if (c == null || !c.gameObject.activeInHierarchy) continue;
                float dist = Vector3.Distance(c.transform.position, playerFocus);
                if (runner.IsMagnetActive && dist < c.magnetPullRadius)
                {
                    c.SetMagnetTarget(runner.transform, c.magnetPullSpeed);
                }
                else if (dist < c.microMagnetRadius)
                {
                    c.SetMagnetTarget(runner.transform, 42f);
                }
            }

            // Recycle behind chunks
            while (_activeChunks.Count > 0 && _activeChunks[0].transform.position.z < pz - TrackChunk.ChunkLength * 1.15f)
            {
                var old = _activeChunks[0];
                _activeChunks.RemoveAt(0);
                _chunkPool.Release(old);
            }

            // Spawn ahead chunks
            while (_nextSpawnZ < pz + TrackChunk.ChunkLength * ActiveAheadCount)
            {
                SpawnNextChunk();
            }
        }

        private void SpawnNextChunk()
        {
            var chunk = _chunkPool.Get();
            chunk.transform.position = new Vector3(0f, 0f, _nextSpawnZ);
            chunk.transform.rotation = Quaternion.identity;
            chunk.SceneryIndex = _chunkIndex;
            chunk.SetScenery(_chunkIndex, _highScenery);

            bool isRearMenuFill = _nextSpawnZ < -20f;
            bool isStartChunk = Mathf.Abs(_nextSpawnZ - (-18f)) < 1f;
            bool isStation = isStartChunk || (!isRearMenuFill && _chunkIndex % 3 == 0);
            int stationIdx = Mathf.Max(0, (_chunkIndex - 2) / 3);
            var st = StationNames[stationIdx % StationNames.Length];
            chunk.SetStationVisuals(isStation, st.en, st.hi, isStartChunk || (!isRearMenuFill && _chunkIndex % 6 == 0));

            if (fobPrefab != null && (_chunkIndex == 1 || (!isRearMenuFill && _chunkIndex > 2 && _chunkIndex % 6 == 0)))
            {
                SpawnPooledChild(fobPrefab, chunk, new Vector3(0f, 0f, 10f));
            }

            if (isRearMenuFill)
            {
                // Clean empty approach rails extending behind Main Menu camera into horizon fog
            }
            else if (isStartChunk)
            {
                // Clean safe opening runway with inviting Kursi Coins ahead of start pad (zLocal 24..34 => world +6..+16)
                SpawnCoinLine(chunk, 0, 24f, 34f, 1.0f, 5);
            }
            else if (_chunkIndex == 3)
            {
                // Introduce a single jump with two clear lanes and a visible coin trail.
                SpawnBarrier(chunk, 0, 22f, highRoll: false);
                SpawnCoinLine(chunk, 1, 10f, 28f, 1f, 6);
            }
            else if (_chunkIndex == 4)
            {
                SpawnBarrier(chunk, -1, 20f, highRoll: true);
                SpawnCoinLine(chunk, 0, 10f, 28f, 1f, 6);
            }
            else if (_player != null && GameManager.Instance != null &&
                     GameManager.Instance.runner != null &&
                     GameManager.Instance.runner.CurrentSpeed < 12f && _chunkIndex % 2 == 0)
            {
                // Leave a full recovery chunk between early waves.
                SpawnCoinLine(chunk, 0, 8f, 28f, 1f, 5);
            }
            else
            {
                PopulateChunkPattern(chunk, _chunkIndex);
            }

            _activeChunks.Add(chunk);
            _nextSpawnZ += TrackChunk.ChunkLength;
            _chunkIndex++;
        }

        private void PopulateChunkPattern(TrackChunk chunk, int index)
        {
            int pattern = _rng.Next(0, 5);
            int safeLane = _rng.Next(-1, 2);

            if (pattern == 0)
            {
                // Classic stationary coach with ramp + roof coins, plus hurdle in adjacent lane
                int trainLane = safeLane == 0 ? 1 : 0;
                SpawnStaticCoachWithRamp(chunk, trainLane, 10f, 2, withCoinsOnRoof: true);
                SpawnBarrier(chunk, -trainLane, 18f, highRoll: _rng.Next(0, 2) == 0);
                SpawnCoinLine(chunk, safeLane, 8f, 28f, 1.0f, 6);
            }
            else if (pattern == 1)
            {
                // Fast oncoming Vande Bharat Express in one lane, barriers in another, coins in safe lane
                int trainLane = _rng.Next(-1, 2);
                int otherLane = trainLane == 1 ? -1 : trainLane + 1;
                SpawnMovingTrain(chunk, trainLane, 18f, _rng.Next(0, 2) == 0 ? TrainVariant.VandeBharatBlue : TrainVariant.VandeBharatSaffron, 13.5f);
                SpawnBarrier(chunk, otherLane, 14f, highRoll: true);
                SpawnCoinArc(chunk, safeLane, 12f, 22f, 1.0f, 2.7f, 5);
            }
            else if (pattern == 2)
            {
                // Double-lane Mumbai Local + Rajdhani express puzzle with 1 guaranteed clear/ramp lane
                int openLane = _rng.Next(-1, 2);
                for (int lane = -1; lane <= 1; lane++)
                {
                    if (lane == openLane)
                    {
                        SpawnBarrier(chunk, lane, 17f, highRoll: false);
                        SpawnCoinArc(chunk, lane, 14f, 20f, 1.1f, 2.6f, 5);
                    }
                    else
                    {
                        bool moving = lane == -1 && index > 2;
                        if (moving)
                            SpawnMovingTrain(chunk, lane, 20f, TrainVariant.MumbaiLocal, 11.5f);
                        else
                            SpawnStaticCoachWithRamp(chunk, lane, 10f, 3, withCoinsOnRoof: true);
                    }
                }
            }
            else if (pattern == 3)
            {
                float speed = GameManager.Instance != null && GameManager.Instance.runner != null
                    ? GameManager.Instance.runner.CurrentSpeed : 8f;
                float spacing = WaveSpacing(speed);
                int count = spacing <= 10f ? 3 : 2;
                for (int i = 0; i < count; i++)
                {
                    int lane = ((i + index) % 3) - 1;
                    SpawnBarrier(chunk, lane, 9f + i * spacing, highRoll: i % 2 == 1);
                    int coinLane = ((i + 1 + index) % 3) - 1;
                    SpawnCoinLine(chunk, coinLane, 7f + i * spacing, 13f + i * spacing, 1.0f, 3);
                }
            }
            else
            {
                // Sky-high aerial coin lane (for PushpakKettle / JumlaSprings) + ground train obstacle
                int coachLane = _rng.Next(-1, 2);
                SpawnStaticCoachWithRamp(chunk, coachLane, 12f, 2, withCoinsOnRoof: true);
                SpawnCoinLine(chunk, safeLane, 8f, 28f, 6.4f, 6);
                SpawnCoinLine(chunk, safeLane, 10f, 24f, 1.0f, 4);
            }

            // Spawn a parody power-up periodically
            if (index % 2 == 1 && powerUpPrefabs != null && powerUpPrefabs.Length > 0)
            {
                int pIdx = _rng.Next(0, powerUpPrefabs.Length);
                var pType = (PowerUpType)(pIdx + 1);
                SpawnPowerUp(chunk, safeLane, 27f, 1.15f, pIdx, pType);
            }
        }

        private void SpawnStaticCoachWithRamp(TrackChunk chunk, int lane, float zLocal, int variantIdx, bool withCoinsOnRoof)
        {
            float x = lane * LaneWidth;
            var ramp = SpawnPooledChild(rampPrefab, chunk, new Vector3(x, 0f, zLocal));
            var trainPrefab = trainPrefabs != null && trainPrefabs.Length > 0
                ? trainPrefabs[Mathf.Clamp(variantIdx, 0, trainPrefabs.Length - 1)]
                : null;
            if (trainPrefab != null)
            {
                var train = SpawnPooledChild(trainPrefab, chunk, new Vector3(x, 0f, zLocal + 9.0f));
                var mover = train.GetComponent<TrainMover>();
                if (mover != null) mover.Configure(_player, false, 0f, new Vector3(x, 0f, zLocal + 9.0f));
            }
            if (withCoinsOnRoof)
            {
                SpawnCoinLine(chunk, lane, zLocal + 4.5f, zLocal + 14.0f, 3.85f, 5);
            }
        }

        private void SpawnMovingTrain(TrackChunk chunk, int lane, float zLocal, TrainVariant variant, float speed)
        {
            int idx = Mathf.Clamp((int)variant, 0, trainPrefabs.Length - 1);
            var train = SpawnPooledChild(trainPrefabs[idx], chunk, new Vector3(lane * LaneWidth, 0f, zLocal));
            var mover = train.GetComponent<TrainMover>();
            if (mover != null) mover.Configure(_player, true, speed, new Vector3(lane * LaneWidth, 0f, zLocal));
        }

        private void SpawnBarrier(TrackChunk chunk, int lane, float zLocal, bool highRoll)
        {
            var prefab = highRoll ? barrierHighPrefab : barrierLowPrefab;
            SpawnPooledChild(prefab, chunk, new Vector3(lane * LaneWidth, 0f, zLocal));
        }

        private void SpawnCoinLine(TrackChunk chunk, int lane, float zStart, float zEnd, float y, int count)
        {
            float x = lane * LaneWidth;
            for (int i = 0; i < count; i++)
            {
                float t = count <= 1 ? 0.5f : (float)i / (count - 1);
                float z = Mathf.Lerp(zStart, zEnd, t);
                SpawnCoin(chunk, new Vector3(x, y, z));
            }
        }

        private void SpawnCoinArc(TrackChunk chunk, int lane, float zStart, float zEnd, float baseY, float apexY, int count)
        {
            float x = lane * LaneWidth;
            for (int i = 0; i < count; i++)
            {
                float t = count <= 1 ? 0.5f : (float)i / (count - 1);
                float z = Mathf.Lerp(zStart, zEnd, t);
                float arc = 4f * t * (1f - t);
                float y = Mathf.Lerp(baseY, apexY, arc);
                SpawnCoin(chunk, new Vector3(x, y, z));
            }
        }

        private void SpawnCoin(TrackChunk chunk, Vector3 localPos)
        {
            var go = SpawnPooledChild(coinPrefab, chunk, localPos);
            if (go == null) return;
            var item = go.GetComponent<CollectibleItem>();
            if (item == null) item = go.AddComponent<CollectibleItem>();
            item.Initialize(localPos, true, PowerUpType.None);
            _activeCoins.Add(item);
        }

        private void SpawnPowerUp(TrackChunk chunk, int lane, float zLocal, float y, int prefabIdx, PowerUpType pType)
        {
            if (powerUpPrefabs == null || prefabIdx >= powerUpPrefabs.Length) return;
            Vector3 localPos = new Vector3(lane * LaneWidth, y, zLocal);
            var go = SpawnPooledChild(powerUpPrefabs[prefabIdx], chunk, localPos);
            if (go == null) return;
            var item = go.GetComponent<CollectibleItem>();
            if (item == null) item = go.AddComponent<CollectibleItem>();
            item.Initialize(localPos, false, pType);
        }

        private GameObject SpawnPooledChild(GameObject prefab, TrackChunk chunk, Vector3 localPos)
        {
            var go = RentFromPool(prefab, chunk.transform);
            if (go == null) return null;
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.identity;
            var tag = go.GetComponent<PooledPrefabTag>();
            if (tag == null) tag = go.AddComponent<PooledPrefabTag>();
            tag.sourcePrefab = prefab;
            tag.RestoreObstacleColliders();
            chunk.activeSpawnedItems.Add(go);
            return go;
        }
    }
}
