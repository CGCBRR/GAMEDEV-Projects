using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace BrewRush
{
    public enum InteractionMode
    {
        Press,
        Hold,
        InstructionOnly
    }

    [DisallowMultipleComponent]
    public class Interactable : MonoBehaviour
    {
        [SerializeField] private InteractionMode interactionMode;
        [SerializeField, TextArea] private string instruction = "[E] Interact";
        [SerializeField, TextArea] private string holdingInstruction;
        [SerializeField] private UnityEvent onPressed = new UnityEvent();
        [SerializeField] private UnityEvent onHoldStarted = new UnityEvent();
        [SerializeField] private UnityEvent<float> onHeld = new UnityEvent<float>();
        [SerializeField] private UnityEvent onHoldEnded = new UnityEvent();

        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorProperty = Shader.PropertyToID("_Color");
        private static readonly Color HighlightColor = new Color32(183, 223, 162, 255);
        private readonly List<(Renderer renderer, int slot, MaterialPropertyBlock original)> tints = new();

        public virtual InteractionMode Mode => interactionMode;
        public virtual bool IsAvailable => true;

        public virtual string GetInstruction(bool isHolding)
        {
            return isHolding && !string.IsNullOrWhiteSpace(holdingInstruction) ? holdingInstruction : instruction;
        }

        public void SetInstruction(string text) => instruction = text;
        public void SetMode(InteractionMode mode) => interactionMode = mode;
        public virtual void Press() => onPressed.Invoke();
        public virtual void BeginHold() => onHoldStarted.Invoke();
        public virtual void Hold(float deltaTime) => onHeld.Invoke(deltaTime);
        public virtual void EndHold() => onHoldEnded.Invoke();

        protected virtual void OnDisable()
        {
            SetHighlighted(false);
        }

        internal void SetHighlighted(bool highlighted)
        {
            if (!highlighted)
            {
                foreach (var tint in tints)
                {
                    if (tint.renderer != null)
                        tint.renderer.SetPropertyBlock(tint.original.isEmpty ? null : tint.original, tint.slot);
                }
                tints.Clear();
                return;
            }

            var highlight = new MaterialPropertyBlock();
            foreach (var renderer in GetComponentsInChildren<Renderer>())
            {
                Material[] materials = renderer.sharedMaterials;
                for (int slot = 0; slot < materials.Length; slot++)
                {
                    Material material = materials[slot];
                    if (material == null)
                        continue;
                    int property = material.HasProperty(BaseColor) ? BaseColor : ColorProperty;
                    if (!material.HasProperty(property))
                        continue;

                    var original = new MaterialPropertyBlock();
                    renderer.GetPropertyBlock(original, slot);
                    renderer.GetPropertyBlock(highlight, slot);
                    if (highlight.isEmpty)
                        renderer.GetPropertyBlock(highlight);
                    Color color = highlight.HasColor(property) ? highlight.GetColor(property) : material.GetColor(property);
                    highlight.SetColor(property, Color.Lerp(color, HighlightColor, 0.55f));
                    renderer.SetPropertyBlock(highlight, slot);
                    tints.Add((renderer, slot, original));
                }
            }
        }
    }
}
