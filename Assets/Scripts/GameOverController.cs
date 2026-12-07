using UnityEngine;
using UnityEngine.SceneManagement;

public class GameOverController : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }
    
    //Restart game from game over
    public void restartGame ()
    {
        SceneManager.LoadScene("MainScene");
    }

    //Return to main menu
    public void returnToMenu()
    {
        SceneManager.LoadScene("MainMenuScene");
    }

    //End game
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

        if (GUILayout.Button("Retry Game"))
        {
            restartGame();
        }

        if (GUILayout.Button("Return to Menu"))
        {
            returnToMenu();
        }

        if (GUILayout.Button("Quit Game"))
        {
            quitGame();
        }

        GUILayout.EndArea();
    }
}
