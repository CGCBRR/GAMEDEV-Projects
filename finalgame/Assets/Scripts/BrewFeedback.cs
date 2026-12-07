using System.Collections.Generic;
using UnityEngine;

namespace BrewRush
{
    internal enum FeedbackSound
    {
        Grind, Brew, Milk, Water, Stir, Heat, Bell, Warning, Pickup, Place,
        Arrival, Incorrect, Payment, Hover, Click, Countryside, BeansPour,
        OvenOpen, OvenClose, PlatePlace, FoodPlace, Discard
    }

    internal enum FeedbackParticles { Grounds, Steam, Pour, WaterPour, Heat, HotFood, Smoke, Served, Snap }

    internal sealed class BrewFeedback : MonoBehaviour
    {
        private static readonly Dictionary<FeedbackSound, AudioClip> Clips = new();
        private static BrewFeedback instance;
        private AudioSource gameplay;
        private AudioSource menu;
        private AudioSource ambient;
        private bool ambienceRequested;
        private float ambienceEnvelope;
        private float nextHoverTime;
        private AudioClip[] birdCalls;
        private float untilBirdCall;
        private int nextBirdCall;
        private Material particles;
        private Texture2D particleTexture;

        private static BrewFeedback Current
        {
            get
            {
                if (instance == null)
                    instance = new GameObject("Brew Rush Feedback").AddComponent<BrewFeedback>();
                return instance;
            }
        }

        internal static AudioClip Clip(FeedbackSound sound)
        {
            if (!Clips.TryGetValue(sound, out var clip) || clip == null)
            {
                clip = Resources.Load<AudioClip>("BrewRushAudio/Recorded/" + sound);
                if (clip == null)
                    clip = Resources.Load<AudioClip>("BrewRushAudio/" + sound);
                Clips[sound] = clip;
            }
            return clip;
        }

        internal static void Play(FeedbackSound sound, float level = 1f, bool ui = false)
        {
            if (!ui && Time.timeScale == 0f)
                return;
            var clip = Clip(sound);
            if (clip == null)
                return;
            var host = Current;
            if (sound == FeedbackSound.Hover)
            {
                if (Time.unscaledTime < host.nextHoverTime)
                    return;
                host.nextHoverTime = Time.unscaledTime + .12f;
            }
            var source = ui ? host.menu : host.gameplay;
            source.PlayOneShot(clip, level * GameSettings.EffectsVolume);
        }

        private void Awake()
        {
            gameplay = MakeSource(gameObject);
            menu = MakeSource(gameObject);
            menu.ignoreListenerPause = true;
        }

        internal static AudioSource MakeSource(GameObject owner)
        {
            var source = owner.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.dopplerLevel = 0f;
            return source;
        }

        internal static void StartAmbience()
        {
            var host = Current;
            host.ambienceRequested = true;
            if (host.ambient == null)
            {
                var ambienceObject = new GameObject("Park Ambience");
                ambienceObject.transform.SetParent(host.transform, false);
                host.ambient = MakeSource(ambienceObject);
                var filter = ambienceObject.AddComponent<AudioLowPassFilter>();
                filter.cutoffFrequency = 3600f;
                host.ambient.loop = true;
                host.ambient.volume = 0f;
                host.ambient.clip = Resources.Load<AudioClip>("BrewRushAudio/Park Bed");
                if (host.ambient.clip == null)
                    host.ambient.clip = Clip(FeedbackSound.Countryside);
                host.birdCalls = new[]
                {
                    Resources.Load<AudioClip>("BrewRushAudio/Distant Birds 1"),
                    Resources.Load<AudioClip>("BrewRushAudio/Distant Birds 2")
                };
                host.untilBirdCall = Random.Range(24f, 42f);
            }
            if (host.ambient.clip != null && !host.ambient.isPlaying)
                host.ambient.Play();
        }

        internal static void StopAmbience()
        {
            if (instance != null)
                instance.ambienceRequested = false;
        }

        private void Update()
        {
            if (ambient == null)
                return;
            ambienceEnvelope = Mathf.MoveTowards(ambienceEnvelope, ambienceRequested ? 1f : 0f, Time.deltaTime / 3f);
            ambient.volume = .17f * GameSettings.EffectsVolume * ambienceEnvelope;
            if (!ambienceRequested && ambienceEnvelope == 0f && ambient.isPlaying)
                ambient.Stop();
            if (!ambienceRequested || !ambient.isPlaying || (untilBirdCall -= Time.deltaTime) > 0f)
                return;

            AudioClip call = birdCalls[nextBirdCall];
            nextBirdCall = (nextBirdCall + 1) % birdCalls.Length;
            if (call != null)
                ambient.PlayOneShot(call, .36f);
            untilBirdCall = Random.Range(33f, 62f);
        }

        internal static ParticleSystem Emit(FeedbackParticles effect, Vector3 position, Transform parent = null, bool loop = false)
        {
            var host = Current;
            var material = host.ParticleMaterial();
            if (material == null)
                return null;
            var node = new GameObject(effect.ToString());
            node.SetActive(false);
            node.transform.SetParent(parent != null ? parent : host.transform, false);
            node.transform.position = position;
            var system = node.AddComponent<ParticleSystem>();
            var main = system.main;
            var emission = system.emission;
            var shape = system.shape;
            var renderer = node.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            main.playOnAwake = false;
            main.loop = loop;
            main.useUnscaledTime = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.duration = effect == FeedbackParticles.Smoke ? 2.8f : .85f;
            main.stopAction = loop ? ParticleSystemStopAction.None : ParticleSystemStopAction.Destroy;
            main.maxParticles = 45;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = .047f;
            float rate;
            Color tint;
            switch (effect)
            {
                case FeedbackParticles.Grounds:
                    rate = 20; tint = new Color(.61f, .37f, .23f, .78f);
                    main.startSpeed = new ParticleSystem.MinMaxCurve(.08f, .25f);
                    main.startSize = new ParticleSystem.MinMaxCurve(.009f, .02f);
                    main.startLifetime = .39f;
                    main.gravityModifierMultiplier = .27f;
                    break;
                case FeedbackParticles.Pour:
                case FeedbackParticles.WaterPour:
                    rate = 18; tint = effect == FeedbackParticles.Pour
                        ? new Color(1f, .94f, .81f, .69f) : new Color(.79f, .92f, 1f, .48f);
                    main.startSpeed = .18f;
                    main.startSize = new ParticleSystem.MinMaxCurve(.012f, .026f);
                    main.startLifetime = .26f;
                    main.gravityModifierMultiplier = .31f;
                    break;
                case FeedbackParticles.Heat:
                    rate = 4; tint = new Color(1f, .82f, .59f, .19f);
                    main.startSpeed = .12f;
                    main.startSize = new ParticleSystem.MinMaxCurve(.043f, .075f);
                    main.startLifetime = .54f;
                    main.gravityModifierMultiplier = -.075f;
                    break;
                case FeedbackParticles.Served:
                case FeedbackParticles.Snap:
                    rate = 0; tint = new Color(1f, .82f, .38f, .86f);
                    main.startSpeed = effect == FeedbackParticles.Served ? .49f : .21f;
                    main.startSize = effect == FeedbackParticles.Served ? .058f : .026f;
                    main.startLifetime = .53f;
                    emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)(effect == FeedbackParticles.Served ? 11 : 6)) });
                    break;
                default:
                    bool smoke = effect == FeedbackParticles.Smoke;
                    rate = smoke ? 10 : 8;
                    tint = smoke ? new Color(.28f, .26f, .25f, .56f) : new Color(1f, .97f, .88f, .37f);
                    main.startSpeed = .052f;
                    main.startSize = new ParticleSystem.MinMaxCurve(.055f, smoke ? .14f : .10f);
                    main.startLifetime = smoke ? 1.35f : .98f;
                    var velocity = system.velocityOverLifetime;
                    velocity.enabled = true;
                    velocity.space = ParticleSystemSimulationSpace.World;
                    velocity.y = new ParticleSystem.MinMaxCurve(.19f, .27f);
                    velocity.x = new ParticleSystem.MinMaxCurve(-.045f, .045f);
                    velocity.z = new ParticleSystem.MinMaxCurve(-.045f, .045f);
                    break;
            }
            main.startColor = tint;
            emission.rateOverTime = rate;
            var colors = system.colorOverLifetime;
            colors.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                new[] { new GradientAlphaKey(0f, 0), new GradientAlphaKey(1f, .15f), new GradientAlphaKey(0f, 1) });
            colors.color = new ParticleSystem.MinMaxGradient(gradient);
            node.SetActive(true);
            system.Play();
            return system;
        }

        private Material ParticleMaterial()
        {
            if (particles != null)
                return particles;
            var shader = Resources.Load<Shader>("BrewRushParticles");
            if (shader == null || !shader.isSupported)
                return null;
            particles = new Material(shader);
            particleTexture = new Texture2D(32, 32, TextureFormat.RGBA32, false);
            var dots = new Color[32 * 32];
            for (int y = 0; y < 32; y++)
            for (int x = 0; x < 32; x++)
            {
                float distance = new Vector2(x - 15.5f, y - 15.5f).magnitude / 15.5f;
                dots[y * 32 + x] = new Color(1, 1, 1, Mathf.Pow(Mathf.Clamp01(1f - distance), 1.25f));
            }
            particleTexture.wrapMode = TextureWrapMode.Clamp;
            particleTexture.SetPixels(dots);
            particleTexture.Apply(false, true);
            particles.mainTexture = particleTexture;
            return particles;
        }

        private void OnDestroy()
        {
            if (instance == this)
                instance = null;
            if (particles != null)
                Destroy(particles);
            if (particleTexture != null)
                Destroy(particleTexture);
        }
    }
}
