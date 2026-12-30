using UnityEngine;
using UnityEngine.UI;

namespace Cricket.Gameplay.Presentation
{
    public enum ShotMarkerKind
    {
        Runs,
        Four,
        Six,
    }

    /// <summary>
    /// Draws one radial line per scoring shot from a center point, built from plain colored UI
    /// Images (no sprite/art assets) - length scales with shot distance, rotation with shot angle
    /// using the same convention as ShotDefinition.baseAngleDeg / PitchGeometry.
    /// </summary>
    public class WagonWheelDisplay : MonoBehaviour
    {
        [SerializeField] private RectTransform centerAnchor;
        [SerializeField] private float maxRadiusPixels = 150f;
        [SerializeField] private float maxDistanceMeters = 80f;
        [SerializeField] private float lineWidthPixels = 4f;

        public void AddShot(float angleDeg, float distanceMeters, ShotMarkerKind kind)
        {
            if (centerAnchor == null) return;

            var lineObject = new GameObject("ShotLine", typeof(RectTransform), typeof(Image));
            var rect = (RectTransform)lineObject.transform;
            rect.SetParent(centerAnchor, false);
            rect.pivot = new Vector2(0.5f, 0f);
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;

            float length = Mathf.Max(2f, Mathf.Clamp01(distanceMeters / maxDistanceMeters) * maxRadiusPixels);
            rect.sizeDelta = new Vector2(lineWidthPixels, length);
            rect.localRotation = Quaternion.Euler(0f, 0f, -angleDeg);

            var image = lineObject.GetComponent<Image>();
            image.color = ColorForKind(kind);
        }

        public void Clear()
        {
            if (centerAnchor == null) return;

            for (int i = centerAnchor.childCount - 1; i >= 0; i--)
            {
                Destroy(centerAnchor.GetChild(i).gameObject);
            }
        }

        private static Color ColorForKind(ShotMarkerKind kind)
        {
            switch (kind)
            {
                case ShotMarkerKind.Six: return new Color(0.9f, 0.15f, 0.15f);
                case ShotMarkerKind.Four: return new Color(0.95f, 0.6f, 0.1f);
                default: return Color.white;
            }
        }
    }
}
