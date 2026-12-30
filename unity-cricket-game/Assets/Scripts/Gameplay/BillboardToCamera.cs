using UnityEngine;

namespace Cricket.Gameplay
{
    /// <summary>
    /// Rotates this transform every frame to face the active camera, regardless of its parent's
    /// own rotation. Runs in LateUpdate so it applies after the Animator has already moved the
    /// parent bone for the frame.
    /// </summary>
    public class BillboardToCamera : MonoBehaviour
    {
        private void LateUpdate()
        {
            Camera cam = Camera.main;
            if (cam == null) return;

            transform.rotation = Quaternion.LookRotation(transform.position - cam.transform.position);
        }
    }
}
