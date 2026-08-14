using UnityEngine;
using UnityEngine.SceneManagement;

public class GameUI : MonoBehaviour
{
    public SnakeController snake;
    public GameObject gameOverPanel;

    void Start()
    {
        if (gameOverPanel != null) gameOverPanel.SetActive(false);
        if (snake != null)
        {
            snake.OnScoreChanged += OnScore;
            snake.OnGameOver += OnGameOver;
        }
    }

    void OnDestroy()
    {
        if (snake != null)
        {
            snake.OnScoreChanged -= OnScore;
            snake.OnGameOver -= OnGameOver;
        }
    }

    public void OnScore(int s) { /* set by TextMeshPro binding if needed */ }

    public void OnGameOver()
    {
        if (gameOverPanel != null) gameOverPanel.SetActive(true);
        Time.timeScale = 0f;
    }

    public void Restart()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}
