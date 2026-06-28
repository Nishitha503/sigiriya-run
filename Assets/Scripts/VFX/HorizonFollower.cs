using UnityEngine;

namespace SigiriyaRun.VFX
{
    public class HorizonFollower : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private float zOffset = 165f;

        private float _initialX;
        private float _initialY;

        private void Awake()
        {
            _initialX = transform.position.x;
            _initialY = transform.position.y;
        }

        private void LateUpdate()
        {
            if (target == null)
                return;

            transform.position = new Vector3(_initialX, _initialY, target.position.z + zOffset);
        }
    }
}
