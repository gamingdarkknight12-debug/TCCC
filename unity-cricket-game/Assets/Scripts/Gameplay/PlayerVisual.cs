using UnityEngine;
using Cricket.Core.Data;

namespace Cricket.Gameplay
{
    /// <summary>
    /// Drives the Animator on a CricketCharacter instance. Pure visual layer - never touches
    /// simulation/RNG state. Bowling clip selection is deterministic from data already computed
    /// elsewhere (bowling style, round-the-wicket), not randomised here.
    /// </summary>
    public class PlayerVisual : MonoBehaviour
    {
        private static readonly int BowlTrigger = Animator.StringToHash("Bowl");
        private static readonly int BowlTypeParam = Animator.StringToHash("BowlType");
        private static readonly int SwingTrigger = Animator.StringToHash("Swing");

        private const string PhotoResourceFolder = "PlayerPhotos";

        [SerializeField] private Animator animator;

        private Transform _faceQuad;
        private Renderer _faceRenderer;
        private string _currentPhotoKey;

        private void Awake()
        {
            if (animator == null)
            {
                animator = GetComponent<Animator>();
            }
        }

        /// <summary>
        /// Applies the player's real photo (Assets/Resources/PlayerPhotos/&lt;slug&gt;.png, written by
        /// RosterImporter) as a small forward-facing decal parented to the Humanoid head bone. No
        /// match on disk - leaves whatever face is already showing, no broken-texture errors.
        /// </summary>
        public void SetFace(PlayerDefinition player)
        {
            if (player == null || string.IsNullOrEmpty(player.playerName)) return;

            string key = Slugify(player.playerName);
            if (key == _currentPhotoKey) return;

            var texture = Resources.Load<Texture2D>($"{PhotoResourceFolder}/{key}");
            if (texture == null) return;

            EnsureFaceQuad();

            _faceRenderer.sharedMaterial.mainTexture = texture;
            float aspect = texture.height > 0 ? (float)texture.width / texture.height : 1f;
            float height = 0.14f;
            _faceQuad.localScale = new Vector3(height * aspect, height, 1f);

            _currentPhotoKey = key;
        }

        private void EnsureFaceQuad()
        {
            if (_faceQuad != null) return;

            if (animator == null) animator = GetComponent<Animator>();
            Transform head = animator != null ? animator.GetBoneTransform(HumanBodyBones.Head) : null;
            Transform parent = head != null ? head : transform;

            GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            var quadCollider = quad.GetComponent<Collider>();
            if (quadCollider != null) Destroy(quadCollider);

            quad.name = "FaceDecal";
            quad.transform.SetParent(parent, worldPositionStays: true);
            // Positioned/oriented in world space (characters are always instantiated unrotated,
            // facing world +Z) rather than relying on the head bone's own bind-pose axes, which
            // vary per rig and would otherwise need per-model tuning.
            quad.transform.position = parent.position + Vector3.forward * 0.11f + Vector3.up * 0.02f;
            quad.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            quad.AddComponent<BillboardToCamera>();

            var renderer = quad.GetComponent<MeshRenderer>();
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Texture");
            renderer.sharedMaterial = new Material(shader);

            _faceQuad = quad.transform;
            _faceRenderer = renderer;
        }

        private static string Slugify(string playerName)
        {
            var builder = new System.Text.StringBuilder(playerName.Length);
            foreach (char c in playerName.ToLowerInvariant())
            {
                if (char.IsLetterOrDigit(c)) builder.Append(c);
                else if (builder.Length > 0 && builder[builder.Length - 1] != '-') builder.Append('-');
            }

            return builder.ToString().Trim('-');
        }

        public void PlayBowlingAction(BowlingStyle style, bool roundTheWicket)
        {
            if (animator == null) return;

            animator.SetInteger(BowlTypeParam, SelectBowlType(style, roundTheWicket));
            animator.SetTrigger(BowlTrigger);
        }

        public void PlayBattingSwing()
        {
            if (animator == null) return;

            animator.SetTrigger(SwingTrigger);
        }

        private static int SelectBowlType(BowlingStyle style, bool roundTheWicket)
        {
            int baseIndex = style switch
            {
                BowlingStyle.Pace => 0,
                BowlingStyle.OffSpin => 4,
                BowlingStyle.LegSpin => 6,
                _ => 0,
            };

            return baseIndex + (roundTheWicket ? 1 : 0);
        }
    }
}
