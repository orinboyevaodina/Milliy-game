using UnityEngine;
using UnityEngine.SceneManagement;

public class SceneLoader : MonoBehaviour
{
    public void Load(string sceneName)
    {
        SceneManager.LoadScene(sceneName);
    }

    // "O'yinni boshlash": navbatdagi levelni tanlab, rejim tanlash sahifasiga o'tadi
    public void PlayCurrent()
    {
        GameMode.LevelName = WorldMap.SuggestedLevel();
        SceneManager.LoadScene("ModeSelect");
    }
}