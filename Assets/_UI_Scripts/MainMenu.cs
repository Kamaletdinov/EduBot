using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenu : MonoBehaviour
{
    // A method for navigating to the levels menu (ind 1 in Build Settings)
    public void LoadHelpScene()
    {
        SceneManager.LoadScene(10);
    }

    // A method for exiting the game 
    public void QuitGame()
    {
        Application.Quit();
        Debug.Log("Quit game");
    }

    public void OpenSettings()
    {
        SceneManager.LoadScene(8);
        Debug.Log("Settings opened");
    }

    public void OpenResults()
    {
        SceneManager.LoadScene(9);
        Debug.Log("Results opened");
    }

    // Update is called once per frame
    void Update()
    {

    }
}