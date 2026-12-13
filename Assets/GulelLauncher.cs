using UnityEngine;
using UnityEngine.InputSystem;

// Attach to "Gulel". Drag on screen to pull the pouch, release to shoot.
public class GulelLauncher : MonoBehaviour
{
    [Header("Parts")]
    public GameObject ballPrefab;
    public Transform pouch;
    public Transform tipLeft;
    public Transform tipRight;

    [Header("Rubber bands")]
    public Material bandMaterial;
    public float bandWidth = 0.02f;

    [Header("Shooting")]
    public float maxPull = 0.6f;      // furthest the pouch can move (world units)
    public float launchPower = 25f;   // ball speed at full pull
    public float liftAmount = 0.15f;  // how much the pouch drops when pulled (more = higher shot)

    const float dragToWorld = 1.5f;   // dragging a full screen height = 1.5 world units
    const float snapSpeed = 20f;      // how fast the pouch springs back
    const float reloadDelay = 1f;     // seconds before the next ball appears

    Vector3 restPos;                  // where the pouch sits when nobody pulls it
    Vector2 dragStart;                // screen point where the finger went down
    bool dragging;
    Rigidbody ball;                   // the ball waiting in the pouch (null if none)
    LineRenderer bandLeft, bandRight;

    void Start()
    {
        restPos = pouch.position;
        bandLeft = MakeBand("BandLeft");
        bandRight = MakeBand("BandRight");
        SpawnBall();
    }

    void Update()
    {
        Pointer pointer = Pointer.current;   // mouse or touch, whichever is active
        if (pointer == null) return;
        Vector2 screenPos = pointer.position.ReadValue();

        // Finger/mouse goes down: start a drag (only if a ball is loaded)
        if (pointer.press.wasPressedThisFrame && ball != null)
        {
            dragging = true;
            dragStart = screenPos;
        }

        if (dragging)
        {
            // How far the finger moved, as a fraction of screen height
            Vector2 drag = (screenPos - dragStart) / Screen.height * dragToWorld;
            float pullBack = Mathf.Max(0f, -drag.y);   // only dragging DOWN pulls back

            // Down = back towards camera (and a little lower, so shots go upwards)
            Vector3 offset = Vector3.right * drag.x
                           + (Vector3.back + Vector3.down * liftAmount) * pullBack;
            offset = Vector3.ClampMagnitude(offset, maxPull);
            pouch.position = restPos + offset;

            if (pointer.press.wasReleasedThisFrame) Launch();
        }
        else
        {
            // Not held: spring the pouch back to its rest spot
            pouch.position = Vector3.Lerp(pouch.position, restPos, snapSpeed * Time.deltaTime);
        }

        // The loaded ball rides in the pouch
        if (ball != null) ball.transform.position = pouch.position;

        // Stretch the bands from each tip to the pouch
        bandLeft.SetPosition(0, tipLeft.position);
        bandLeft.SetPosition(1, pouch.position);
        bandRight.SetPosition(0, tipRight.position);
        bandRight.SetPosition(1, pouch.position);
    }

    void Launch()
    {
        dragging = false;
        Vector3 toRest = restPos - pouch.position;     // points forward and up
        float pull = toRest.magnitude;
        if (pull < 0.01f) return;                      // barely pulled: keep the ball

        ball.isKinematic = false;
        ball.linearVelocity = toRest.normalized * launchPower * (pull / maxPull);
        Destroy(ball.gameObject, 10f);                 // tidy up old balls later
        ball = null;
        Invoke(nameof(SpawnBall), reloadDelay);
    }

    void SpawnBall()
    {
        GameObject b = Instantiate(ballPrefab, pouch.position, Quaternion.identity);
        ball = b.GetComponent<Rigidbody>();
        ball.isKinematic = true;                       // held still until launched

        // Stop the ball from bumping into the gulel's own parts
        Collider ballCol = b.GetComponent<Collider>();
        if (ballCol != null)
            foreach (Collider c in GetComponentsInChildren<Collider>())
                Physics.IgnoreCollision(ballCol, c);
    }

    LineRenderer MakeBand(string bandName)
    {
        LineRenderer line = new GameObject(bandName).AddComponent<LineRenderer>();
        line.transform.SetParent(transform);
        line.material = bandMaterial;
        line.startWidth = line.endWidth = bandWidth;
        line.positionCount = 2;
        line.useWorldSpace = true;
        return line;
    }
}
