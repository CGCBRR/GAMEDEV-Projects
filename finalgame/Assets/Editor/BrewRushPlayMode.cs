using UnityEditor;
using UnityEditor.SceneManagement;

namespace BrewRush
{
    internal static class BrewRushPlayMode
    {
        [InitializeOnLoadMethod]
        private static void SetStartupScene()
        {
            // Wait for the Asset Database to finish importing after a domain reload.
            EditorApplication.delayCall += UseMainMenu;
            EditorApplication.playModeStateChanged += SetBeforePlay;
        }

        private static void SetBeforePlay(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.ExitingEditMode)
            {
                UseMainMenu();
            }
        }

        private static void UseMainMenu()
        {
            var mainMenu = AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/Scenes/MainMenu.unity");
            if (mainMenu != null)
            {
                EditorSceneManager.playModeStartScene = mainMenu;
            }
        }
    }
}
