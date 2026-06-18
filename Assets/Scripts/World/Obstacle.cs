using UnityEngine;

namespace SigiriyaRun.World
{
    public enum ObstacleType
    {
        LowBarrier,
        HighArch,
        TallPillar
    }

    public class Obstacle : MonoBehaviour
    {
        [SerializeField] private ObstacleType obstacleType = ObstacleType.LowBarrier;

        public ObstacleType Type => obstacleType;
    }
}
