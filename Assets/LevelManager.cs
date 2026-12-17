using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Attach to an empty "LevelManager" object. Keeps the level rules:
// knock every block off the table before the balls run out.
public class LevelManager : MonoBehaviour
{
    public int ballsPerLevel = 5;     // shots the player gets
    public float fallHeight = 1.0f;   // a block below this Y has fallen off the table
    public float endDelay = 3f;       // wait after the last ball before saying "out of balls"

    [Header("UI")]
    public TextMeshProUGUI ballsText;     // shows "Balls : N"
    public TextMeshProUGUI blocksText;    // shows "Blocks : N"
    public GameObject endPanel;           // pops up when the level ends
    public TextMeshProUGUI messageText;   // the message on the end panel
    public Button restartButton;          // restarts the level

    List<GameObject> blocks = new List<GameObject>();   // blocks still on the table
    int ballsLeft;
    bool levelOver;                   // true once the level is cleared or lost

    void Awake()
    {
        // Set in Awake so the gulel can already ask "can I shoot?" in its Start
        ballsLeft = ballsPerLevel;
    }

    void Start()
    {
        blocks.AddRange(GameObject.FindGameObjectsWithTag("Block"));
        Debug.Log("Blocks: " + blocks.Count + "   Balls: " + ballsLeft);

        if (endPanel != null) endPanel.SetActive(false);            // hidden until the end
        if (restartButton != null) restartButton.onClick.AddListener(Restart);
        UpdateUI();
    }

    void Update()
    {
        // R = restart the level (handy for testing)
        if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
            Restart();

        if (levelOver) return;

        // Check each block; go backwards so removing one doesn't skip the next
        for (int i = blocks.Count - 1; i >= 0; i--)
        {
            if (blocks[i].transform.position.y < fallHeight)
            {
                Destroy(blocks[i]);                 // fallen off: make it vanish
                blocks.RemoveAt(i);
                Debug.Log("Blocks left: " + blocks.Count);
                UpdateUI();
            }
        }

        if (blocks.Count == 0)
        {
            levelOver = true;
            CancelInvoke(nameof(CheckOutOfBalls)); // a win beats "out of balls"
            Debug.Log("LEVEL CLEARED!");
            ShowEnd("Level Cleared!");
        }
    }

    // The gulel asks this before loading or firing a ball
    public bool CanShoot()
    {
        bool panelShowing = endPanel != null && endPanel.activeSelf;
        return !levelOver && ballsLeft > 0 && !panelShowing;
    }

    // Reload the scene = start the level again (used by the R key and the button)
    public void Restart()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    // Write the current numbers into the on-screen texts
    void UpdateUI()
    {
        if (ballsText != null) ballsText.text = "Balls : " + ballsLeft;
        if (blocksText != null) blocksText.text = "Blocks : " + blocks.Count;
    }

    // Pop up the end panel with a message
    void ShowEnd(string message)
    {
        if (messageText != null) messageText.text = message;
        if (endPanel != null) endPanel.SetActive(true);
    }

    // The gulel calls this each time it fires a ball
    public void UseBall()
    {
        ballsLeft--;
        Debug.Log("Balls left: " + ballsLeft);
        UpdateUI();

        // Last ball gone: give the blocks time to finish falling, then check
        if (ballsLeft == 0 && blocks.Count > 0)
            Invoke(nameof(CheckOutOfBalls), endDelay);
    }

    void CheckOutOfBalls()
    {
        if (!levelOver && blocks.Count > 0)
        {
            levelOver = true;
            Debug.Log("OUT OF BALLS");
            ShowEnd("Out of balls!");
        }
    }
}
