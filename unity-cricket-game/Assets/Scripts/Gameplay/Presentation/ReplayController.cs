using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Cricket.Gameplay.Presentation
{
    /// <summary>
    /// Replays a recorded ball path (see BallController.RecordedPath) in slow motion from a fixed
    /// side-on angle, using a separate "ghost ball" transform so it doesn't disturb the live ball.
    /// </summary>
    public class ReplayController : MonoBehaviour
    {
        [SerializeField] private Transform ghostBall;
        [SerializeField] private Transform replayCameraAnchor;
        [SerializeField] private float playbackSpeed = 0.4f;
        [SerializeField] private float sampleIntervalSeconds = 1f / 30f;

        public bool IsPlaying { get; private set; }

        public void PlayReplay(IReadOnlyList<Vector3> path, CameraRig cameraRig)
        {
            if (ghostBall == null || path == null || path.Count < 2) return;

            StopAllCoroutines();
            StartCoroutine(PlaybackRoutine(new List<Vector3>(path), cameraRig));
        }

        private IEnumerator PlaybackRoutine(List<Vector3> path, CameraRig cameraRig)
        {
            IsPlaying = true;
            ghostBall.gameObject.SetActive(true);
            cameraRig?.ShowReplayView(replayCameraAnchor, ghostBall);

            float waitSeconds = sampleIntervalSeconds / Mathf.Max(0.05f, playbackSpeed);
            for (int i = 0; i < path.Count; i++)
            {
                ghostBall.position = path[i];
                yield return new WaitForSeconds(waitSeconds);
            }

            ghostBall.gameObject.SetActive(false);
            cameraRig?.ShowBowlerEndView();
            IsPlaying = false;
        }
    }
}
