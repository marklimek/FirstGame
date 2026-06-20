using UnityEngine;
using TMPro;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;

public class SumoGameManager : MonoBehaviour
{
    public static SumoGameManager Instance { get; private set; }

    [Header("Players")]
    public RobotVacuumController player1;
    public RobotVacuumController player2;

    [Header("Game Bounds")]
    public float fallThreshold = -2f;

    [Header("UI Elements")]
    public GameObject winPanel;
    public TextMeshProUGUI winText;
    public TextMeshProUGUI restartPromptText;

    private bool isGameOver = false;

    void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    void Start()
    {
        if (winPanel != null) winPanel.SetActive(false);
    }

    void Update()
    {
        if (isGameOver)
        {
            if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
            {
                RestartGame();
            }
            if (Gamepad.current != null && Gamepad.current.buttonSouth.wasPressedThisFrame)
            {
                RestartGame();
            }
            return;
        }

        CheckPositions();
    }

    void CheckPositions()
    {
        if (player1 == null || player2 == null) return;

        if (player1.transform.position.y < fallThreshold)
        {
            GameOver(2); // Player 2 wins!
        }
        else if (player2.transform.position.y < fallThreshold)
        {
            GameOver(1); // Player 1 wins!
        }
    }

    void GameOver(int winnerIndex)
    {
        isGameOver = true;
        
        if (winPanel != null) winPanel.SetActive(true);

        if (winText != null)
        {
            winText.text = $"PLAYER {winnerIndex} WINS!";
            winText.color = winnerIndex == 1 ? Color.red : Color.blue;
        }

        if (restartPromptText != null)
        {
            restartPromptText.text = "Press 'R' or Gamepad (A) to Restart";
        }

        // Disable players
        if (player1 != null) player1.enabled = false;
        if (player2 != null) player2.enabled = false;
    }

    public void RestartGame()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }
}
