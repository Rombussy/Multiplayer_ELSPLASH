using UnityEngine;
using UnityEngine.SceneManagement;
public class BootingFPS : MonoBehaviour
{
    // [SerializeField] private string firstScene = "MainMenu";
    [SerializeField] private int targetFrameRate = 60;

    private void Start()
    {
        Application.targetFrameRate = targetFrameRate;
        // SceneManager.LoadScene(1);
    }
}
