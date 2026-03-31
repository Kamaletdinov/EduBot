using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenu : MonoBehaviour
{
    // A method for navigating to the levels menu (ind 1 in Build Settings)
    public void LoadLevelMenu()
    {
        SceneManager.LoadScene(1);
    }

    // A method for exiting the game 
    public void QuitGame()
    {
        Application.Quit();
        Debug.Log("Quit game");
    }

    public void OpenSettings()
    {
        // Пока просто выводим сообщение, потом заменим на открытие панели настроек
        Debug.Log("Settings opened");
    }

    // Update is called once per frame
    void Update()
    {

    }
}