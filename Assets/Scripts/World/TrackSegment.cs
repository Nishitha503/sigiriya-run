using System.Collections.Generic;
using UnityEngine;

namespace SigiriyaRun.World
{
    public class TrackSegment : MonoBehaviour
    {
        [Header("Track Geometry")]
        [SerializeField] private float segmentLength = 30f;
        [SerializeField] private float laneWidth = 3.0f;
        [SerializeField] private Transform dynamicContentRoot;

        public float SegmentLength => segmentLength;
        public float EndZ => transform.position.z + segmentLength;

        private static readonly float[] RowPositionsZ = { 9f, 22f };

        public void Populate(
            bool spawnHazards,
            float difficulty01,
            GameObject lowBarrierPrefab,
            GameObject highArchPrefab,
            GameObject tallPillarPrefab,
            GameObject coinPrefab)
        {
            if (dynamicContentRoot == null)
            {
                Transform existing = transform.Find("DynamicContent");
                if (existing != null)
                {
                    dynamicContentRoot = existing;
                }
                else
                {
                    GameObject go = new GameObject("DynamicContent");
                    go.transform.SetParent(transform, false);
                    dynamicContentRoot = go.transform;
                }
            }

            ClearDynamicContent();

            if (!spawnHazards)
            {
                // Spawn welcoming trail of golden Kahavanu coins on the starting stretches.
                int coinLane = Random.Range(-1, 2);
                SpawnCoinLine(coinLane, 8f, 16f, 5, coinPrefab);
                return;
            }

            foreach (float rowZ in RowPositionsZ)
            {
                SpawnSolvableRow(rowZ, difficulty01, lowBarrierPrefab, highArchPrefab, tallPillarPrefab, coinPrefab);
            }
        }

        private void ClearDynamicContent()
        {
            for (int i = dynamicContentRoot.childCount - 1; i >= 0; i--)
            {
                Destroy(dynamicContentRoot.GetChild(i).gameObject);
            }
        }

        private void SpawnSolvableRow(
            float rowZ,
            float difficulty01,
            GameObject lowBarrierPrefab,
            GameObject highArchPrefab,
            GameObject tallPillarPrefab,
            GameObject coinPrefab)
        {
            // Lane indices: 0 -> left (-1), 1 -> center (0), 2 -> right (+1)
            List<int> lanes = new List<int> { -1, 0, 1 };
            Shuffle(lanes);

            // Guarantee at least one completely open or jump/slide-passable lane.
            // Never spawn 3 TallPillars blocking the whole track.
            float doubleHazardChance = Mathf.Lerp(0.35f, 0.78f, difficulty01);
            int hazardCount = Random.value < doubleHazardChance ? 2 : 1;

            int safeLane = lanes[0];
            int lowBarrierLane = -999;

            for (int i = 0; i < hazardCount; i++)
            {
                int lane = lanes[i + 1];
                GameObject chosenPrefab = PickObstaclePrefab(difficulty01, lowBarrierPrefab, highArchPrefab, tallPillarPrefab);
                if (chosenPrefab == null)
                    continue;

                Vector3 localPos = new Vector3(lane * laneWidth, 0f, rowZ);
                GameObject instance = Instantiate(chosenPrefab, dynamicContentRoot);
                instance.transform.localPosition = localPos;
                instance.transform.localRotation = Quaternion.identity;

                if (chosenPrefab == lowBarrierPrefab)
                {
                    lowBarrierLane = lane;
                }
            }

            // Reward player with Kahavanu coins: either a parabolic jump arc over a low barrier or a line in the safe lane.
            if (coinPrefab != null && Random.value < 0.85f)
            {
                if (lowBarrierLane != -999 && Random.value < 0.5f)
                {
                    SpawnCoinArc(lowBarrierLane, rowZ - 4.2f, rowZ + 4.2f, 5, coinPrefab);
                }
                else
                {
                    SpawnCoinLine(safeLane, rowZ - 4.0f, rowZ + 4.0f, 5, coinPrefab);
                }
            }
        }

        private GameObject PickObstaclePrefab(
            float difficulty01,
            GameObject lowBarrierPrefab,
            GameObject highArchPrefab,
            GameObject tallPillarPrefab)
        {
            float roll = Random.value;
            float pillarWeight = Mathf.Lerp(0.22f, 0.40f, difficulty01);
            float archWeight = Mathf.Lerp(0.35f, 0.32f, difficulty01);

            if (roll < pillarWeight && tallPillarPrefab != null)
                return tallPillarPrefab;
            if (roll < pillarWeight + archWeight && highArchPrefab != null)
                return highArchPrefab;
            return lowBarrierPrefab;
        }

        private void SpawnCoinLine(int lane, float startZ, float endZ, int count, GameObject coinPrefab)
        {
            if (coinPrefab == null || count <= 0)
                return;

            for (int i = 0; i < count; i++)
            {
                float t = count == 1 ? 0.5f : (float)i / (count - 1);
                float z = Mathf.Lerp(startZ, endZ, t);
                GameObject coin = Instantiate(coinPrefab, dynamicContentRoot);
                coin.transform.localPosition = new Vector3(lane * laneWidth, 1.0f, z);
            }
        }

        private void SpawnCoinArc(int lane, float startZ, float endZ, int count, GameObject coinPrefab)
        {
            if (coinPrefab == null || count <= 0)
                return;

            for (int i = 0; i < count; i++)
            {
                float t = count == 1 ? 0.5f : (float)i / (count - 1);
                float z = Mathf.Lerp(startZ, endZ, t);
                float y = 0.9f + Mathf.Sin(t * Mathf.PI) * 1.6f;
                GameObject coin = Instantiate(coinPrefab, dynamicContentRoot);
                coin.transform.localPosition = new Vector3(lane * laneWidth, y, z);
            }
        }

        private static void Shuffle(List<int> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                int temp = list[i];
                list[i] = list[j];
                list[j] = temp;
            }
        }
    }
}
