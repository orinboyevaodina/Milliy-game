using UnityEngine;
using UnityEngine.SceneManagement;

public class ModeSelectMenu : MonoBehaviour
{
    public void PlayFree()
    {
        GameMode.Numbered = false;
        SceneManager.LoadScene("Game");
    }

    public void PlayNumbered()
    {
        GameMode.Numbered = true;
        SceneManager.LoadScene("Game");
    }

    public void Back()
    {
        SceneManager.LoadScene("MainMenu");
    }
}