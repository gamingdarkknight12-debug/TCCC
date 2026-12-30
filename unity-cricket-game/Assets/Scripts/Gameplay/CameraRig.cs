using UnityEngine;

namespace Cricket.Gameplay
{
    /// <summary>
    /// Phase 1 placeholder camera: plain Transform lerping between a bowler-end view and a
    /// ball-follow view, no Cinemachine dependency yet. Proper Cinemachine broadcast cameras,
    /// replays and cuts are built in Phase 4 (Presentation) per the project's own build order.
    /// </summary>
    public class CameraRig : MonoBehaviour
    {
        [SerializeField] private Transform bowlerEndView;
        [SerializeField] private BallController ball;
        [SerializeField] private float followLerpSpeed = 6f;
        [SerializeField] private Vector3 followOffset = new Vector3(2.5f, 1.8f, -2.5f);

        private bool _following;
        private bool _inReplayView;
        private Transform _replayLookTarget;

        public void ShowBowlerEndView()
        {
            _following = false;
            _inReplayView = false;
            if (bowlerEndView == null) return;

            transform.position = bowlerEndView.position;
            transform.rotation = bowlerEndView.rotation;
        }

        public void FollowBall()
        {
            _following = true;
            _inReplayView = false;
        }

        /// <summary>Cuts to a fixed side-on angle and tracks lookTarget (the replay ghost ball) - used by ReplayController.</summary>
        public void ShowReplayView(Transform anchor, Transform lookTarget)
        {
            _following = false;
            _inReplayView = true;
            _replayLookTarget = lookTarget;

            if (anchor == null) return;
            transform.position = anchor.position;
            transform.rotation = anchor.rotation;
        }

        private void LateUpdate()
        {
            if (_inReplayView)
            {
                if (_replayLookTarget != null)
                {
                    transform.LookAt(_replayLookTarget.position + Vector3.up * 0.3f);
                }

                return;
            }

            if (!_following || ball == null) return;

            Vector3 targetPosition = ball.transform.position + followOffset;
            transform.position = Vector3.Lerp(transform.position, targetPosition, Time.deltaTime * followLerpSpeed);
            transform.LookAt(ball.transform.position + Vector3.up * 0.5f);
        }
    }
}
