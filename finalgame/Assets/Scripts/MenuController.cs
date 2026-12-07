using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace BrewRush
{
    [DefaultExecutionOrder(-150)]
    public sealed class MenuController : MonoBehaviour
    {
        private enum Page { Hidden, Main, HowToPlay, Pause, Settings, Confirm, Results }
        private const float MusicLevel = .18f;
        private const float MusicFadeIn = 1.8f;
        private const float MusicFadeOut = .6f;
        [SerializeField] private TMP_FontAsset font;
        [SerializeField] private AudioClip musicClip;
        [SerializeField] private ItemDefinition[] recipeProducts;
        [SerializeField] private Sprite ratingStar;
        private static bool restartOnLoad;
        private GameManager game;
        private AudioSource music;
        private float musicEnvelope;
        private MenuView view;
        private Page page;
        private Page returnPage;
        private Action cancelConfirmation;
        private bool loading;

        private void Awake()
        {
            game = GetComponent<GameManager>();
            GameSettings.Apply();
            music = gameObject.AddComponent<AudioSource>();
            music.playOnAwake = false;
            music.ignoreListenerPause = true;
            music.loop = true;
            music.spatialBlend = 0;
            music.clip = Resources.Load<AudioClip>("BrewRushAudio/Jazz Brunch");
            if (music.clip == null)
                music.clip = musicClip;
            SetMusicVolume();
            if (music.clip != null)
                music.Play();
            if (game == null && FindAnyObjectByType<AudioListener>() == null)
                gameObject.AddComponent<AudioListener>();
            var events = FindAnyObjectByType<EventSystem>();
            if (events == null)
            {
                var eventObject = new GameObject("Menu Event System");
                eventObject.transform.SetParent(transform, false);
                events = eventObject.AddComponent<EventSystem>();
                eventObject.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();
            }
            view = new MenuView(font, events);
            Time.timeScale = 1f;
            AudioListener.pause = false;
            if (game == null)
            {
                UnlockCursor();
                ShowMain();
            }
        }

        private void Update()
        {
            float fadeDuration = loading ? MusicFadeOut : MusicFadeIn;
            musicEnvelope = Mathf.MoveTowards(musicEnvelope, loading ? 0f : 1f, Time.unscaledDeltaTime / fadeDuration);
            SetMusicVolume();
            if (loading || Keyboard.current?.escapeKey.wasPressedThisFrame != true)
                return;
            switch (page)
            {
                case Page.Hidden when game != null && game.State == GameManager.ShiftState.Working:
                    game.Pause();
                    UnlockCursor();
                    ShowPause();
                    break;
                case Page.Pause: Resume(); break;
                case Page.Confirm: cancelConfirmation?.Invoke(); break;
                case Page.Settings: BackFromSettings(); break;
                case Page.HowToPlay: ShowMain(); break;
            }
        }

        private void ShowMain()
        {
            Open(Page.Main, "BREW RUSH", "Coffee Truck Simulator", true);
            view.Button("Start Shift", () => Load("FoodTruck"), true);
            view.Button("How to Play", ShowHowToPlay);
            view.Button("Settings", () => ShowSettings(Page.Main));
            view.Button("Exit Game", () => ConfirmExit(ShowMain));
        }

        private void ShowHowToPlay()
        {
            Open(Page.HowToPlay, "How to Play", "Serve as many customers as you can before the six-minute shift ends.", true);
            view.Copy("WASD to move · Mouse to look · Esc to pause\nE to use a station or serve · Hold E to grind\nHold left-click to pick up · Aim at a mark and release", 89);
            Recipe(0, "Espresso", "Grind → Brew");
            Recipe(1, "Latte", "Grind → Brew → Milk → Stir");
            Recipe(2, "Americano", "Grind → Brew → Water → Stir");
            Recipe(3, "Toast", "Heat → Plate");
            Recipe(4, "Croissant", "Heat → Plate");
            view.Copy("Match the customer's order bubble. Place each finished item on their tray and press E to serve.", 57);
            view.Button("Back", ShowMain, true);
        }

        private void Recipe(int index, string title, string steps)
        {
            var product = recipeProducts != null && index < recipeProducts.Length ? recipeProducts[index] : null;
            view.Recipe(title, steps, product != null ? product.Icon : null);
        }

        private void ShowPause()
        {
            Open(Page.Pause, "Shift paused", "");
            view.Button("Resume", Resume, true);
            view.Button("Restart Shift", () => Confirm("Restart this shift?", "This will clear your current shift progress.",
                "Restart Shift", ShowPause, () => Load("FoodTruck", true)));
            view.Button("Settings", () => ShowSettings(Page.Pause));
            view.Button("Main Menu", () => Confirm("Return to the main menu?", "This will end your current shift.",
                "Main Menu", ShowPause, () => Load("MainMenu")));
            view.Button("Exit Game", () => ConfirmExit(ShowPause));
        }

        private void Resume()
        {
            page = Page.Hidden;
            view.Hide();
            game.Resume();
        }

        private void ShowSettings(Page previous)
        {
            returnPage = previous;
            Open(Page.Settings, "Settings", "", game == null);
            view.Slider("Master volume", 0, 1, GameSettings.Master, GameSettings.SetMaster);
            view.Slider("Music volume", 0, 1, GameSettings.Music, value =>
            {
                GameSettings.SetMusic(value);
                SetMusicVolume();
            });
            view.Slider("Sound effects volume", 0, 1, GameSettings.EffectsVolume, GameSettings.SetEffects);
            view.Slider("Mouse sensitivity", .4f, 2.5f, GameSettings.MouseSensitivity, GameSettings.SetSensitivity);
            view.Toggle("Fullscreen", GameSettings.Fullscreen, GameSettings.SetFullscreen);
            view.Button("Restore Defaults", () =>
            {
                GameSettings.RestoreDefaults();
                SetMusicVolume();
                ShowSettings(previous);
            });
            view.Button("Back", BackFromSettings, true);
        }

        private void BackFromSettings()
        {
            GameSettings.Save();
            if (returnPage == Page.Pause)
                ShowPause();
            else
                ShowMain();
        }

        private void ConfirmExit(Action cancel) => Confirm("Closing already?", "Are you sure you want to exit the game?",
            "Exit", cancel, Exit);

        private void Confirm(string title, string message, string action, Action cancel, Action accept)
        {
            cancelConfirmation = cancel;
            Open(Page.Confirm, title, message, game == null);
            view.Button("Cancel", cancel);
            view.Button(action, accept, true);
        }

        internal void ShowResults(ServingLedger ledger)
        {
            UnlockCursor();
            GameSettings.SaveBest(ledger.TotalEarningsCents);
            int stars = ledger.CustomersServed == 0 ? 0 : Mathf.Clamp(Mathf.CeilToInt(ledger.SatisfactionPercentage / 20f), 1, 5);
            Open(Page.Results, "Shift complete", "");
            view.Rating(stars, ratingStar);
            view.Stat("Total earnings", ServingLedger.Money(ledger.TotalEarningsCents), true);
            view.Stat("Total tips", ServingLedger.Money(ledger.TotalTipsCents));
            view.Stat("Customers served", ledger.CustomersServed.ToString());
            view.Stat("Customers lost", ledger.CustomersLost.ToString());
            view.Stat("Incorrect serving attempts", ledger.IncorrectServingAttempts.ToString());
            view.Stat("Customer satisfaction", $"{ledger.SatisfactionPercentage:0.#}%");
            view.Stat("Personal best earnings", ServingLedger.Money(GameSettings.BestEarnings), true);
            view.Button("Play Again", () => Load("FoodTruck", true), true);
            view.Button("Main Menu", () => Load("MainMenu"));
        }

        private void Open(Page target, string title, string subtitle, bool standalone = false)
        {
            page = target;
            view.Open(title, subtitle, standalone, target == Page.Main);
        }

        private void Load(string scene, bool restart = false)
        {
            BeginTransition(() =>
            {
                restartOnLoad = restart;
                SceneManager.LoadScene(scene);
            });
        }

        private void BeginTransition(Action complete)
        {
            if (loading)
                return;

            loading = true;
            GameSettings.Save();
            StartCoroutine(FinishTransition(complete));
        }

        private IEnumerator FinishTransition(Action complete)
        {
            while (music.clip != null && music.volume > 0f)
                yield return null;
            complete();
        }

        internal static bool ConsumeRestart()
        {
            bool value = restartOnLoad;
            restartOnLoad = false;
            return value;
        }

        private void SetMusicVolume()
        {
            float loopEnvelope = 1f;
            if (music.clip != null)
            {
                float time = music.time;
                loopEnvelope = Mathf.Clamp01(Mathf.Min(time / .45f, (music.clip.length - time) / 1.2f));
            }
            music.volume = GameSettings.Music * MusicLevel * musicEnvelope * loopEnvelope;
        }
        private static void UnlockCursor()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private void Exit() => BeginTransition(() =>
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        });

        private void OnApplicationQuit() => GameSettings.Save();
        private void OnDestroy()
        {
            view?.Dispose();
            if (game != null && game.State == GameManager.ShiftState.Paused)
            {
                Time.timeScale = 1f;
                AudioListener.pause = false;
            }
        }
    }
}
