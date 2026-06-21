using System.Collections.Generic;
using UnityEngine;
using SigiriyaRun.Core;

namespace SigiriyaRun.World
{
    public class TrackManager : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Transform player;
        [SerializeField] private TrackSegment segmentPrefab;

        [Header("Obstacles & Collectibles")]
        [SerializeField] private GameObject lowBarrierPrefab;
        [SerializeField] private GameObject highArchPrefab;
        [SerializeField] private GameObject tallPillarPrefab;
        [SerializeField] private GameObject coinPrefab;

        [Header("Pooling Settings")]
        [SerializeField] private int segmentsAhead = 7;
        [SerializeField] private int safeStartSegments = 2;
        [SerializeField] private float recycleBehindDistance = 18f;

        private readonly Queue<TrackSegment> _activeSegments = new Queue<TrackSegment>();
        private readonly Queue<TrackSegment> _pooledSegments = new Queue<TrackSegment>();

        private float _nextSpawnZ;
        private int _spawnedCount;

        private void Start()
        {
            if (segmentPrefab == null)
            {
                Debug.LogError("[TrackManager] Segment Prefab is not assigned!");
                return;
            }

            _nextSpawnZ = -10f;
            _spawnedCount = 0;

            for (int i = 0; i < segmentsAhead; i++)
            {
                SpawnNextSegment();
            }
        }

        private void Update()
        {
            if (player == null || _activeSegments.Count == 0)
                return;

            while (_activeSegments.Count > 0 && _activeSegments.Peek().EndZ < player.position.z - recycleBehindDistance)
            {
                TrackSegment oldSegment = _activeSegments.Dequeue();
                oldSegment.gameObject.SetActive(false);
                _pooledSegments.Enqueue(oldSegment);
                SpawnNextSegment();
            }
        }

        private void SpawnNextSegment()
        {
            TrackSegment segment = _pooledSegments.Count > 0
                ? _pooledSegments.Dequeue()
                : Instantiate(segmentPrefab, transform);

            segment.transform.position = new Vector3(0f, 0f, _nextSpawnZ);
            segment.transform.rotation = Quaternion.identity;
            segment.gameObject.SetActive(true);

            int safeCount = safeStartSegments;
            if (GameManager.Instance != null)
            {
                switch (GameManager.Instance.CurrentDifficulty)
                {
                    case DifficultyLevel.Easy: safeCount = 3; break;
                    case DifficultyLevel.Hard: safeCount = 1; break;
                    default: safeCount = 2; break;
                }
            }

            bool spawnHazards = _spawnedCount >= safeCount;
            float baseDiff = Mathf.Clamp01(_spawnedCount / 40f);
            float scale = GameManager.Instance != null ? GameManager.Instance.ObstacleDifficultyScale : 1f;
            float difficulty01 = Mathf.Clamp01(baseDiff * scale + (scale > 1f ? 0.2f : 0f));
            segment.Populate(
                spawnHazards,
                difficulty01,
                lowBarrierPrefab,
                highArchPrefab,
                tallPillarPrefab,
                coinPrefab
            );

            _activeSegments.Enqueue(segment);
            _nextSpawnZ += segment.SegmentLength;
            _spawnedCount++;
        }
    }
}
