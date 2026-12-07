using UnityEngine;
using UnityEngine.Android;
using UnityEngine.SceneManagement;

public class MainMenuController : MonoBehaviour
{
    private void Awake()
    {
        //start omn main menu
        if(SceneManager.GetActiveScene().name != "MainMenuScene")
        {
            SceneManager.LoadScene("MainMenuScene");
        }
    }

    //Transfer to the main game scene
    public void startGame()
    {
        SceneManager.LoadScene("MainScene");
    }

    //End Game
    public void quitGame()
    {
        Application.Quit();
    }

    public void OnGUI()
    {
        float width = 300f;
        float height = 200f;

        float x = (Screen.width - width) / 2f;
        float y = (Screen.height - height) / 2f;

        GUILayout.BeginArea(new Rect(x, y, width, height));

        if(GUILayout.Button("Start Game"))
        {
            startGame();
        }

        if(GUILayout.Button("Quit Game"))
        {
            quitGame();
        }

        GUILayout.EndArea();
    }
}
