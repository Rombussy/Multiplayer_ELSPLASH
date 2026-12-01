using Fusion;
using UnityEngine.SceneManagement;

public static class GameplayLauncher
{
    public const string GameplaySceneName = "Gameplay";

    private const string SampleMenuPath = "Assets/Scenes/SampleScene.unity";
    private const string MainMenuPath = "Assets/Scenes/MainMenu.unity";

    public static string MenuSceneName
    {
        get
        {
            if (SceneUtility.GetBuildIndexByScenePath(SampleMenuPath) >= 0)
                return "SampleScene";

            return "MainMenu";
        }
    }

    public static bool IsMenuScene(string sceneName)
    {
        return sceneName == MenuSceneName;
    }

    public static bool LoadGameplay(NetworkRunner runner)
    {
        if (runner == null || !runner.IsRunning)
        {
            SceneManager.LoadScene(GameplaySceneName);
            return true;
        }

        if (!runner.IsServer)
            return false;

        runner.LoadScene(GameplaySceneName, LoadSceneMode.Single);
        return true;
    }
}
