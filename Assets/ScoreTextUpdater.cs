using UnityEngine;
using TMPro;

public class ScoreTextUpdater : MonoBehaviour
{
    public SnakeController snake;
    public TextMeshProUGUI target;

    void Start()
    {
        if (snake != null && target != null)
        {
            snake.OnScoreChanged += UpdateText;
            UpdateText(snake.Score);
        }
    }

    void OnDestroy()
    {
        if (snake != null) snake.OnScoreChanged -= UpdateText;
    }

    void UpdateText(int s)
    {
        if (target != null) target.text = $"Score: {s}";
    }
}
