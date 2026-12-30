using UnityEngine;

namespace Cricket.Gameplay.Presentation
{
    /// <summary>
    /// Plays the game's sound cues. Clips default to ProceduralAudioClips' synthetic placeholder
    /// tones (generated at runtime, no audio asset files needed) - assign real AudioClips in the
    /// Inspector to replace any of them with actual recordings once the user supplies some.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        [SerializeField] private AudioSource audioSource;

        [Header("Leave empty to use the generated placeholder tone")]
        [SerializeField] private AudioClip batHitClip;
        [SerializeField] private AudioClip wicketFallClip;
        [SerializeField] private AudioClip boundaryFourClip;
        [SerializeField] private AudioClip boundarySixClip;
        [SerializeField] private AudioClip crowdMurmurClip;

        private AudioClip _generatedBatHit;
        private AudioClip _generatedWicketFall;
        private AudioClip _generatedBoundaryFour;
        private AudioClip _generatedBoundarySix;
        private AudioClip _generatedCrowdMurmur;

        private void Awake()
        {
            if (audioSource == null)
            {
                audioSource = gameObject.AddComponent<AudioSource>();
            }

            _generatedBatHit = ProceduralAudioClips.CreateTone("BatHit", 700f, 0.08f, 0.6f);
            _generatedWicketFall = ProceduralAudioClips.CreateFallingTone("WicketFall", 500f, 120f, 0.35f, 0.5f);
            _generatedBoundaryFour = ProceduralAudioClips.CreateTone("BoundaryFour", 900f, 0.2f, 0.4f);
            _generatedBoundarySix = ProceduralAudioClips.CreateFallingTone("BoundarySix", 1200f, 600f, 0.3f, 0.5f);
            _generatedCrowdMurmur = ProceduralAudioClips.CreateNoiseBurst("CrowdMurmur", 0.6f, 0.15f);
        }

        public void PlayBatHit() => Play(batHitClip != null ? batHitClip : _generatedBatHit);
        public void PlayWicketFall() => Play(wicketFallClip != null ? wicketFallClip : _generatedWicketFall);
        public void PlayBoundaryFour() => Play(boundaryFourClip != null ? boundaryFourClip : _generatedBoundaryFour);
        public void PlayBoundarySix() => Play(boundarySixClip != null ? boundarySixClip : _generatedBoundarySix);
        public void PlayCrowdMurmur() => Play(crowdMurmurClip != null ? crowdMurmurClip : _generatedCrowdMurmur);

        private void Play(AudioClip clip)
        {
            if (clip == null || audioSource == null) return;
            audioSource.PlayOneShot(clip);
        }
    }
}
