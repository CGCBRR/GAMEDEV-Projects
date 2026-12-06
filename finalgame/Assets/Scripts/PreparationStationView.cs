using UnityEngine;

namespace BrewRush
{
    public sealed class PreparationStationView : MonoBehaviour
    {
        [SerializeField] private GameObject progressBar;
        [SerializeField] private Transform barFill;
        [SerializeField] private GameObject effects;
        [SerializeField] private Transform rotatingPart;
        [SerializeField] private Vector3 rotationAxis = Vector3.up;
        [SerializeField] private float turns;
        [SerializeField] private Transform pitcherPivot;
        [SerializeField] private Transform liquidSurface;
        [SerializeField] private Renderer liquidRenderer;
        [SerializeField] private Color initialLiquidColor = Color.white;
        [SerializeField] private Color finalLiquidColor = Color.white;
        [SerializeField] private float initialFillHeight;
        [SerializeField] private float finalFillHeight;
        [SerializeField] private Transform stream;
        [SerializeField] private float streamStartHeight;

        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private MaterialPropertyBlock liquidProperties;

        internal void Show(PreparationState state, float progress)
        {
            SetVisible(progressBar, state != PreparationState.Idle);
            if (barFill != null)
                barFill.localScale = new Vector3(progress, 1f, 1f);

            bool processing = state == PreparationState.Processing;
            SetVisible(effects, processing);
            if (!processing)
                return;

            if (rotatingPart != null)
                rotatingPart.localRotation = Quaternion.AngleAxis(progress * turns * 360f, rotationAxis);
            if (pitcherPivot != null)
            {
                float tip = Mathf.SmoothStep(0f, 1f, Mathf.Min(progress, 1f - progress) * 6f);
                pitcherPivot.localRotation = Quaternion.Euler(0f, 0f, -63f * tip);
            }

            float fill = pitcherPivot == null ? progress : Mathf.Clamp01((progress - .14f) / .73f);
            float liquidHeight = Mathf.Lerp(initialFillHeight, finalFillHeight, fill);
            if (liquidSurface != null)
            {
                SetVisible(liquidSurface.gameObject, fill > .01f);
                liquidSurface.localPosition = new Vector3(0f, liquidHeight, 0f);
                float diameter = Mathf.Lerp(.093f, .122f, Mathf.InverseLerp(.014f, .172f, liquidHeight));
                liquidSurface.localScale = new Vector3(diameter, .0025f, diameter);
            }
            if (liquidRenderer != null)
            {
                liquidProperties ??= new MaterialPropertyBlock();
                liquidRenderer.GetPropertyBlock(liquidProperties);
                liquidProperties.SetColor(BaseColor, Color.Lerp(initialLiquidColor, finalLiquidColor, fill));
                liquidRenderer.SetPropertyBlock(liquidProperties);
            }
            if (stream != null)
            {
                float start = pitcherPivot == null ? .025f : .14f;
                SetVisible(stream.gameObject, progress > start && progress < .94f);
                stream.localPosition = new Vector3(0f, (streamStartHeight + liquidHeight) * .5f, 0f);
                stream.localScale = new Vector3(.012f, Mathf.Max(0f, (streamStartHeight - liquidHeight) * .5f), .012f);
            }
        }

        private static void SetVisible(GameObject item, bool visible)
        {
            if (item != null && item.activeSelf != visible)
                item.SetActive(visible);
        }
    }
}
