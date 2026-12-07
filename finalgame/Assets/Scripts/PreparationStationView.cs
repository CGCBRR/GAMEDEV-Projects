using UnityEngine;

namespace BrewRush
{
    public sealed class PreparationStationView : MonoBehaviour
    {
        private enum StationCue { Silent, Grinder, Espresso, Milk, Water, Mixing, Oven }
        [SerializeField] private StationCue cue;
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
        private MaterialPropertyBlock progressProperties;
        private Renderer progressRenderer;
        private PreparationState previousProgressState;
        private AudioSource loopSource;
        private ParticleSystem emitter;
        private Transform stirringSurface;
        private Quaternion stirringRestRotation;

        internal void Show(PreparationState state, float progress, DraggableItem activeItem = null)
        {
            bool changedState = previousProgressState != state;
            previousProgressState = state;
            SetVisible(progressBar, state != PreparationState.Idle);
            if (barFill != null)
            {
                barFill.localScale = new Vector3(progress, 1f, 1f);
                if (progressProperties == null || changedState)
                {
                    progressRenderer ??= barFill.GetComponentInChildren<Renderer>(true);
                    if (progressRenderer != null)
                    {
                        progressProperties ??= new MaterialPropertyBlock();
                        progressRenderer.GetPropertyBlock(progressProperties);
                        progressProperties.SetColor(BaseColor, state == PreparationState.Processing
                            ? new Color32(246, 198, 116, 255)
                            : new Color32(171, 212, 149, 255));
                        progressRenderer.SetPropertyBlock(progressProperties);
                    }
                }
            }

            bool processing = state == PreparationState.Processing;
            SetVisible(effects, processing);
            UpdateAudio(processing);
            if (!processing)
            {
                StopParticles();
                ResetStirring();
                if (changedState && state == PreparationState.Completed && cue == StationCue.Espresso &&
                    liquidSurface != null)
                {
                    Vector3 surface = liquidSurface.parent.TransformPoint(0f, finalFillHeight, 0f);
                    BrewFeedback.Emit(FeedbackParticles.Steam, surface + Vector3.up * .035f);
                }
                return;
            }

            if (rotatingPart != null)
                rotatingPart.localRotation = Quaternion.AngleAxis(progress * turns * 360f, rotationAxis);
            if (cue == StationCue.Mixing)
                StirLiquid(activeItem, progress);
            if (pitcherPivot != null)
            {
                float tip = Mathf.SmoothStep(0f, 1f, Mathf.Min(progress, 1f - progress) * 6f);
                pitcherPivot.localRotation = Quaternion.Euler(0f, 0f, -63f * tip);
            }

            float fill = pitcherPivot == null ? progress : Mathf.Clamp01((progress - .14f) / .73f);
            float liquidHeight = Mathf.Lerp(initialFillHeight, finalFillHeight, fill);
            UpdateParticles(progress, liquidHeight);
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

        private void StirLiquid(DraggableItem activeItem, float progress)
        {
            Transform surface = activeItem != null ? activeItem.LiquidSurface : null;
            if (surface == null)
                return;
            if (stirringSurface != surface)
            {
                ResetStirring();
                stirringSurface = surface;
                stirringRestRotation = surface.localRotation;
            }
            float wave = Mathf.Sin(progress * Mathf.PI) * 3f;
            float swirl = progress * turns * (2f * Mathf.PI);
            surface.localRotation = stirringRestRotation * Quaternion.Euler(wave * Mathf.Sin(swirl), 0f, wave * Mathf.Cos(swirl));
        }

        private void ResetStirring()
        {
            if (stirringSurface != null)
                stirringSurface.localRotation = stirringRestRotation;
            stirringSurface = null;
        }

        private void UpdateAudio(bool processing)
        {
            if (!processing)
            {
                if (loopSource != null)
                    loopSource.Stop();
                return;
            }
            if (cue == StationCue.Silent)
                return;

            if (loopSource == null)
            {
                loopSource = BrewFeedback.MakeSource(gameObject);
                loopSource.loop = true;
                loopSource.spatialBlend = .82f;
                loopSource.minDistance = .75f;
                loopSource.maxDistance = 7f;
                loopSource.clip = BrewFeedback.Clip(cue switch
                {
                    StationCue.Grinder => FeedbackSound.Grind,
                    StationCue.Espresso => FeedbackSound.Brew,
                    StationCue.Milk => FeedbackSound.Milk,
                    StationCue.Water => FeedbackSound.Water,
                    StationCue.Mixing => FeedbackSound.Stir,
                    _ => FeedbackSound.Heat
                });
            }
            loopSource.volume = .34f * GameSettings.EffectsVolume;
            if (cue == StationCue.Milk || cue == StationCue.Water)
            {
                float progress = barFill != null ? barFill.localScale.x : 1f;
                float pour = Mathf.InverseLerp(.14f, .94f, progress);
                loopSource.volume *= Mathf.SmoothStep(0f, 1f, Mathf.Min(pour, 1f - pour) * 7f);
            }
            if (loopSource.clip != null && !loopSource.isPlaying && !AudioListener.pause)
                loopSource.Play();
        }

        private void UpdateParticles(float progress, float liquidHeight)
        {
            bool pouring = cue == StationCue.Milk || cue == StationCue.Water;
            if (cue != StationCue.Grinder && cue != StationCue.Espresso && cue != StationCue.Oven && !pouring)
                return;
            if ((pouring && (progress < .14f || progress >= .94f)) ||
                (cue == StationCue.Espresso && progress < .035f))
            {
                StopParticles();
                return;
            }
            Vector3 position = effects != null ? effects.transform.position : transform.position;
            position += Vector3.up * (cue == StationCue.Grinder ? .10f : liquidHeight + .025f);
            if (emitter == null)
            {
                var effect = cue switch
                {
                    StationCue.Grinder => FeedbackParticles.Grounds,
                    StationCue.Water => FeedbackParticles.WaterPour,
                    StationCue.Milk => FeedbackParticles.Pour,
                    StationCue.Oven => FeedbackParticles.Heat,
                    _ => FeedbackParticles.Steam
                };
                emitter = BrewFeedback.Emit(effect, position, transform, true);
            }
            if (emitter != null)
                emitter.transform.position = position;
        }

        private void StopParticles()
        {
            if (emitter == null)
                return;
            var main = emitter.main;
            main.stopAction = ParticleSystemStopAction.Destroy;
            emitter.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            emitter = null;
        }

        private void OnDisable()
        {
            UpdateAudio(false);
            StopParticles();
            ResetStirring();
        }

        private static void SetVisible(GameObject item, bool visible)
        {
            if (item != null && item.activeSelf != visible)
                item.SetActive(visible);
        }
    }
}
