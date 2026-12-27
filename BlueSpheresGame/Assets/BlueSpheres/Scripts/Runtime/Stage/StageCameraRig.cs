using UnityEngine;

namespace BlueSpheres.Runtime.Stage
{
    /// <summary>
    /// Follows the player behind and slightly above the apex of the spherical world,
    /// rotating smoothly around the player's facing yaw so the curved horizon stays framed ahead.
    /// </summary>
    public sealed class StageCameraRig : MonoBehaviour
    {
        [SerializeField] private Vector3 localOffset = new Vector3(0f, 3.1f, -4.6f);
        [SerializeField] private Vector3 lookAheadOffset = new Vector3(0f, 0.35f, 4.2f);

        private Transform _target;

        public void SetTarget(Transform target)
        {
            _target = target;
        }

        public void SyncImmediate(Vector3 logicalOrigin, float yawDegrees)
        {
            Quaternion yawRot = Quaternion.Euler(0f, yawDegrees, 0f);
            transform.position = logicalOrigin + yawRot * localOffset;
            Vector3 lookTarget = logicalOrigin + yawRot * lookAheadOffset;
            transform.LookAt(lookTarget, Vector3.up);
        }

        private void LateUpdate()
        {
            if (_target == null) return;
            SyncImmediate(_target.position, _target.eulerAngles.y);
        }
    }
}
