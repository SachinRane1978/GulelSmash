using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// Attach to an empty "LevelManager" object. Keeps the level rules:
// knock every block off the table before the balls run out.
public class LevelManager : MonoBehaviour
{
    public int ballsPerLevel = 5;     // shots the player gets
    public float fallHeight = 1.0f;   // a block below this Y has fallen off the table
    public float endDelay = 3f;       // wait after the last ball before saying "out of balls"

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
    }

    void Update()
    {
        // R = restart the level (handy for testing)
        if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);

        if (levelOver) return;

        // Check each block; go backwards so removing one doesn't skip the next
        for (int i = blocks.Count - 1; i >= 0; i--)
        {
            if (blocks[i].transform.position.y < fallHeight)
            {
                Destroy(blocks[i]);                 // fallen off: make it vanish
                blocks.RemoveAt(i);
                Debug.Log("Blocks left: " + blocks.Count);
            }
        }

        if (blocks.Count == 0)
        {
            levelOver = true;
            CancelInvoke(nameof(CheckOutOfBalls)); // a win beats "out of balls"
            Debug.Log("LEVEL CLEARED!");
        }
    }

    // The gulel asks this before loading or firing a ball
    public bool CanShoot()
    {
        return !levelOver && ballsLeft > 0;
    }

    // The gulel calls this each time it fires a ball
    public void UseBall()
    {
        ballsLeft--;
        Debug.Log("Balls left: " + ballsLeft);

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
        }
    }
}
