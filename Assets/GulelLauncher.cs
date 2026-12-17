using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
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
    public float shotSpeed = 18f;     // ball speed, the same for every shot
    public float minAngle = 5f;       // upward angle at a tiny pull (degrees)
    public float maxAngle = 35f;      // upward angle at full pull (degrees)
    public float maxSideAngle = 25f;  // furthest the shot can turn left or right (degrees)

    [Header("Aim dots")]
    public int dotCount = 20;           // how many dots in the aim line
    public float dotTimeStep = 0.05f;   // seconds of flight between two dots
    public float dotSize = 0.08f;       // diameter of each dot
    public Material dotMaterial;        // material for the dots (e.g. a white URP Lit or Unlit material)

    const float dragToWorld = 1.5f;   // dragging a full screen height = 1.5 world units
    const float snapSpeed = 20f;      // how fast the pouch springs back
    const float reloadDelay = 1f;     // seconds before the next ball appears

    Vector3 restPos;                  // where the pouch sits when nobody pulls it
    Vector2 dragStart;                // screen point where the finger went down
    bool dragging;
    Rigidbody ball;                   // the ball waiting in the pouch (null if none)
    LineRenderer bandLeft, bandRight;
    GameObject[] dots;                // aim dots, made once and reused
    readonly RaycastHit[] rayHits = new RaycastHit[16];   // reused list for raycast results
    LevelManager level;               // keeps the level rules (balls left, win/lose)
    readonly List<RaycastResult> uiHits = new List<RaycastResult>();   // reused list for UI checks

    void Start()
    {
        level = FindAnyObjectByType<LevelManager>();
        restPos = pouch.position;
        bandLeft = MakeBand("BandLeft");
        bandRight = MakeBand("BandRight");
        MakeDots();
        SpawnBall();
    }

    void Update()
    {
        Pointer pointer = Pointer.current;   // mouse or touch, whichever is active
        if (pointer == null) return;
        Vector2 screenPos = pointer.position.ReadValue();

        // Finger/mouse goes down: start a drag (only if a ball is loaded)
        // (not when the press lands on a button or other UI)
        if (pointer.press.wasPressedThisFrame && ball != null && CanShoot() && !IsOverUI(screenPos))
        {
            dragging = true;
            dragStart = screenPos;
        }

        if (dragging)
        {
            // How far the finger moved, as a fraction of screen height
            Vector2 drag = (screenPos - dragStart) / Screen.height * dragToWorld;
            float pullBack = Mathf.Max(0f, -drag.y);   // only dragging DOWN pulls back

            // Down = back towards camera, left/right = sideways (the bands stretch with it)
            Vector3 offset = Vector3.right * drag.x + Vector3.back * pullBack;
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

        UpdateAimDots();
    }

    // The ONE place the shot's velocity is worked out (used by the shot and the aim dots).
    // The pull sets the DIRECTION only; the speed is always shotSpeed.
    Vector3 CalculateLaunchVelocity()
    {
        Vector3 offset = pouch.position - restPos;     // how far the pouch is pulled

        // Pulled further back = aim higher (0 = no pull, 1 = full pull)
        float backAmount = Mathf.Clamp01(-offset.z / maxPull);
        float upAngle = Mathf.Lerp(minAngle, maxAngle, backAmount);

        // Pouch pulled right = aim left, and the other way round (-1 to 1)
        float sideAmount = Mathf.Clamp(-offset.x / maxPull, -1f, 1f);
        float sideAngle = sideAmount * maxSideAngle;

        // Turn "straight ahead" (+Z) up by upAngle and sideways by sideAngle
        Vector3 direction = Quaternion.Euler(-upAngle, sideAngle, 0f) * Vector3.forward;
        return shotSpeed * direction;
    }

    void UpdateAimDots()
    {
        // Only show dots while pulling a loaded ball
        bool show = dragging && ball != null;
        Vector3 velocity = CalculateLaunchVelocity();
        Vector3 start = pouch.position;
        Vector3 previous = start;
        bool blocked = false;

        for (int i = 0; i < dots.Length; i++)
        {
            // Where the ball will be after time t: start + v*t + 1/2*g*t^2
            float t = (i + 1) * dotTimeStep;
            Vector3 point = start + velocity * t + 0.5f * t * t * Physics.gravity;

            // Does the path hit something real between the last dot and this one?
            if (show && !blocked && PathBlocked(previous, point))
                blocked = true;                           // dots stop here

            dots[i].SetActive(show && !blocked);
            dots[i].transform.position = point;
            previous = point;
        }
    }

    // True if the segment from -> to hits anything EXCEPT the loaded ball or the gulel's parts.
    bool PathBlocked(Vector3 from, Vector3 to)
    {
        Vector3 dir = to - from;
        // Get EVERY collider along the segment, not just the first one
        int count = Physics.RaycastNonAlloc(from, dir.normalized, rayHits, dir.magnitude,
                        Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
        {
            Collider c = rayHits[i].collider;
            if (c.transform.IsChildOf(transform)) continue;          // a gulel part: skip
            if (ball != null && c.attachedRigidbody == ball) continue; // the loaded ball: skip
            return true;                                             // something real
        }
        return false;
    }

    void Launch()
    {
        dragging = false;
        if ((restPos - pouch.position).magnitude < 0.01f) return;   // barely pulled: keep the ball
        if (!CanShoot()) return;                       // level over: keep the ball

        ball.isKinematic = false;
        ball.linearVelocity = CalculateLaunchVelocity();
        Destroy(ball.gameObject, 10f);                 // tidy up old balls later
        ball = null;
        if (level != null) level.UseBall();            // tell the level a ball was used
        Invoke(nameof(SpawnBall), reloadDelay);
    }

    // True if this screen point is on top of any UI (button, panel, text).
    // We ask the UI directly at this exact point, so it works for mouse AND touch.
    bool IsOverUI(Vector2 screenPos)
    {
        if (EventSystem.current == null) return false;      // no UI in the scene
        PointerEventData data = new PointerEventData(EventSystem.current) { position = screenPos };
        EventSystem.current.RaycastAll(data, uiHits);
        return uiHits.Count > 0;
    }

    // Ask the LevelManager if shooting is allowed (always yes if there isn't one)
    bool CanShoot()
    {
        return level == null || level.CanShoot();
    }

    void SpawnBall()
    {
        if (!CanShoot()) return;                       // no balls left or level over: no new ball

        GameObject b = Instantiate(ballPrefab, pouch.position, Quaternion.identity);
        ball = b.GetComponent<Rigidbody>();
        ball.isKinematic = true;                       // held still until launched

        // Stop the ball from bumping into the gulel's own parts
        Collider ballCol = b.GetComponent<Collider>();
        if (ballCol != null)
            foreach (Collider c in GetComponentsInChildren<Collider>())
                Physics.IgnoreCollision(ballCol, c);
    }

    void MakeDots()
    {
        dots = new GameObject[dotCount];
        for (int i = 0; i < dotCount; i++)
        {
            GameObject dot = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            dot.name = "AimDot" + i;
            Destroy(dot.GetComponent<Collider>());        // dots must not block anything
            dot.transform.SetParent(transform);
            dot.transform.localScale = Vector3.one * dotSize;
            Renderer r = dot.GetComponent<Renderer>();
            r.sharedMaterial = dotMaterial;               // use the material set in the Inspector
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            dot.SetActive(false);                         // hidden until pulling
            dots[i] = dot;                                // remember it so we can move it later
        }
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
