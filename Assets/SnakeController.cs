using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class SnakeController : MonoBehaviour
{
    public float stepInterval = 0.2f;   // thoi gian giua 2 buoc
    public float cellSize = 1f;         // moi o grid = 1 don vi
    public int initialBodyLength = 1;   // so than khoi dau
    public int boundsMinX = -9;         // bien trai (wrap qua phai)
    public int boundsMaxX = 9;          // bien phai (wrap qua trai)
    public int boundsMinY = -5;         // bien duoi (wrap qua tren)
    public int boundsMaxY = 5;          // bien tren (wrap qua duoi)
    public GameObject bodyPrefab;       // prefab than ran
    public GameObject foodPrefab;       // prefab moi

    private Vector2 direction = Vector2.right;
    private Vector2 nextDirection = Vector2.right;
    private float stepTimer;

    public int Score { get; private set; }
    public delegate void ScoreChanged(int score);
    public event ScoreChanged OnScoreChanged;
    public delegate void GameOverEvent();
    public event GameOverEvent OnGameOver;

    public Vector2 CurrentDirection => direction;
    public void SetDirection(Vector2 d)
    {
        if (d != -direction) nextDirection = d;
    }
    private readonly List<Transform> body = new();
    private Transform food;

    void Start()
    {
        Debug.Log("SnakeController san sang (grid + food).");
        // Snap head ve toa do grid nguyen
        transform.position = RoundToGrid(transform.position);
        SpawnInitialBody();
        SpawnFood();
    }

    void SpawnInitialBody()
    {
        if (bodyPrefab == null || initialBodyLength <= 0) return;
        Vector2 back = -direction;
        for (int i = 1; i <= initialBodyLength; i++)
        {
            Vector3 pos = transform.position + (Vector3)(back * cellSize * i);
            Transform seg = Instantiate(bodyPrefab, pos, Quaternion.identity).transform;
            body.Add(seg);
        }
    }

    void Update()
    {
        // Doc phim (Input System)
        if (Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed)    nextDirection = Vector2.up;
        if (Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed)  nextDirection = Vector2.down;
        if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed)  nextDirection = Vector2.left;
        if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed) nextDirection = Vector2.right;
        // Khong cho quay dau 180 do
        if (nextDirection == -direction) nextDirection = direction;

        // Touch swipe (mobile)
        HandleTouch();
    }

    Vector2? touchStart;
    void HandleTouch()
    {
        if (Touchscreen.current == null) return;
        var t = Touchscreen.current.primaryTouch;
        if (t.press.wasPressedThisFrame) touchStart = t.position.ReadValue();
        if (t.press.wasReleasedThisFrame && touchStart.HasValue)
        {
            Vector2 delta = t.position.ReadValue() - touchStart.Value;
            touchStart = null;
            if (delta.sqrMagnitude < 400f) return; // ngan swipe nho
            if (Mathf.Abs(delta.x) > Mathf.Abs(delta.y))
                SetDirection(delta.x > 0 ? Vector2.right : Vector2.left);
            else
                SetDirection(delta.y > 0 ? Vector2.up : Vector2.down);
        }
    }

    void FixedUpdate()
    {
        stepTimer += Time.fixedDeltaTime;
        if (stepTimer < stepInterval) return;
        stepTimer = 0f;

        direction = nextDirection;
        Vector3 headPos = transform.position;
        Vector3 nextPos = headPos + (Vector3)(direction * cellSize);
        nextPos = Wrap(nextPos);

        // Self-collision check TRUOC khi di chuyen
        // khi chua an: cac segment se dich ra (cuoi [N-1] se bien mat) -> check [0..N-2]
        // khi an: giu cuoi, them moi o cuoi -> check [0..N-1]
        bool willEat = food != null && SameCell(nextPos, food.position);
        int lastIndexToCheck = willEat ? body.Count - 1 : body.Count - 2;
        for (int i = 0; i <= lastIndexToCheck; i++)
        {
            if (i < 0) continue;
            if (body[i] != null && SameCell(body[i].position, nextPos))
            {
                GameOver();
                return;
            }
        }

        // Luu vi tri duoi TRUOC khi dich, de an moi thi moc dung cho
        Vector3 oldTail = body.Count > 0 ? body[^1].position : headPos;

        if (body.Count > 0)
        {
            for (int i = body.Count - 1; i > 0; i--)
                body[i].position = body[i - 1].position;
            body[0].position = headPos;
        }

        transform.position = nextPos;

        if (willEat)
        {
            if (bodyPrefab != null)
            {
                Transform seg = Instantiate(bodyPrefab, oldTail, Quaternion.identity).transform;
                body.Add(seg);
            }
            Score++;
            OnScoreChanged?.Invoke(Score);
            SpawnFood();
        }
    }

    void GameOver()
    {
        Debug.Log("Game Over! Score=" + Score);
        OnGameOver?.Invoke();
        enabled = false; // dung step
    }

    // test hook - chi dung de debug UI wire-up
    public void DebugTriggerGameOver() => GameOver();

    void SpawnFood()
    {
        if (foodPrefab == null) return;
        if (food == null) food = Instantiate(foodPrefab).transform;
        for (int i = 0; i < 50; i++)
        {
            Vector3 p = new Vector3(
                Mathf.Round(Random.Range(boundsMinX, boundsMaxX + 1)),
                Mathf.Round(Random.Range(boundsMinY, boundsMaxY + 1)), 0f);
            if (!SameCell(p, transform.position) && !OnBody(p)) { food.position = p; return; }
        }
    }

    bool OnBody(Vector3 p)
    {
        foreach (var b in body) if (b != null && SameCell(b.position, p)) return true;
        return false;
    }

    static bool SameCell(Vector3 a, Vector3 b)
        => Mathf.RoundToInt(a.x) == Mathf.RoundToInt(b.x)
        && Mathf.RoundToInt(a.y) == Mathf.RoundToInt(b.y);

    Vector3 RoundToGrid(Vector3 v) => new Vector3(Mathf.Round(v.x / cellSize) * cellSize,
                                                  Mathf.Round(v.y / cellSize) * cellSize,
                                                  0f);

    // Bai 6: wrap-around - qua bien ra o doi dien
    Vector3 Wrap(Vector3 v)
    {
        if (v.x > boundsMaxX) v.x = boundsMinX;
        else if (v.x < boundsMinX) v.x = boundsMaxX;
        if (v.y > boundsMaxY) v.y = boundsMinY;
        else if (v.y < boundsMinY) v.y = boundsMaxY;
        return v;
    }
}
