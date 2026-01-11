using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody))]
public class GolfBallController : MonoBehaviour
{
    [SerializeField] private Camera aimCamera;
    [SerializeField] private LineRenderer line;

    [SerializeField] private float shotForce = 8.5f;
    [SerializeField] private float maxDragDistance = 250f;
    [SerializeField] private float minDragDistance = 20f;

    [SerializeField] private float stopSpeed = 0.12f;
    [SerializeField] private float stopAngularSpeed = 1.2f;

    [SerializeField] private float rollingBrake = 8.0f;
    [SerializeField] private float angularBrake = 6.0f;

    [SerializeField] private float snapStopSpeed = 0.45f;
    [SerializeField] private float snapStopAngularSpeed = 2.2f;
    [SerializeField] private float snapStopHoldTime = 0.08f;

    [SerializeField] private float forceStopAfterSeconds = 1.2f;
    [SerializeField] private float forceStopIfBelowSpeed = 1.0f;

    [SerializeField] private float aimPlaneYOffset = 0f;
    [SerializeField] private float lineLengthScale = 0.18f;
    [SerializeField] private float lineYOffset = 0.02f;

    [SerializeField] private int curvePoints = 18;
    [SerializeField] private float curveHeight = 0.25f;

    [Header("Ground Check")]
    [SerializeField] private LayerMask groundMask = ~0;
    [SerializeField] private float groundCheckRadius = 0.05f;
    [SerializeField] private float groundCheckDistance = 0.15f;
    [SerializeField] private float groundCheckUpOffset = 0.05f;
    [SerializeField] private bool allowShootWhileNotGrounded = true;

    public UnityEvent onAimStart;
    public UnityEvent onAimEnd;
    public UnityEvent onShot;

    private Rigidbody rb;

    private bool isAiming;
    private Vector2 aimStartScreen;
    private Vector3 cachedDir;
    private float cachedPower;

    private float nearStopTimer;
    private float lastShotTime = -999f;

    private int groundedGrace;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();

        if (aimCamera == null) aimCamera = Camera.main;

        if (line == null) line = GetComponentInChildren<LineRenderer>();
        if (line != null)
        {
            line.positionCount = 0;
            line.enabled = false;
            line.useWorldSpace = true;
        }
    }

    private void FixedUpdate()
    {
        if (IsGroundedNow()) groundedGrace = 2;
        else groundedGrace = Mathf.Max(0, groundedGrace - 1);

        Vector3 v = rb.linearVelocity;
        Vector3 av = rb.angularVelocity;

        if (v.sqrMagnitude > 0.000001f)
            rb.AddForce(-v * rollingBrake, ForceMode.Acceleration);

        if (av.sqrMagnitude > 0.000001f)
            rb.AddTorque(-av * angularBrake, ForceMode.Acceleration);

        bool grounded = groundedGrace > 0;

        if (!grounded) return;

        v = rb.linearVelocity;
        av = rb.angularVelocity;

        bool nearStop = v.magnitude <= snapStopSpeed && av.magnitude <= snapStopAngularSpeed;

        if (nearStop) nearStopTimer += Time.fixedDeltaTime;
        else nearStopTimer = 0f;

        if (nearStopTimer >= snapStopHoldTime)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            rb.Sleep();
            nearStopTimer = 0f;
            return;
        }

        float sinceShot = Time.time - lastShotTime;
        if (sinceShot >= forceStopAfterSeconds && v.magnitude <= forceStopIfBelowSpeed)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            rb.Sleep();
        }
    }

    private void Update()
    {
        if (!CanAimNow())
        {
            if (isAiming) CancelAim();
            return;
        }

        if (Touchscreen.current != null)
        {
            var t = Touchscreen.current.primaryTouch;
            if (t.press.isPressed || t.press.wasPressedThisFrame || t.press.wasReleasedThisFrame)
            {
                Vector2 pos = t.position.ReadValue();
                if (IsFinite(pos))
                {
                    if (t.press.wasPressedThisFrame) BeginAim(pos);
                    if (t.press.isPressed) UpdateAim(pos);
                    if (t.press.wasReleasedThisFrame) ReleaseShot();
                }
                return;
            }
        }

        var mouse = Mouse.current;
        if (mouse == null) return;

        Vector2 mpos = mouse.position.ReadValue();
        if (!IsFinite(mpos)) return;

        if (mouse.leftButton.wasPressedThisFrame) BeginAim(mpos);
        if (mouse.leftButton.isPressed) UpdateAim(mpos);
        if (mouse.leftButton.wasReleasedThisFrame) ReleaseShot();
    }

    private void BeginAim(Vector2 screenPos)
    {
        if (isAiming) return;

        isAiming = true;
        aimStartScreen = screenPos;
        cachedDir = transform.forward;
        cachedPower = 0f;

        ShowLine(true);
        onAimStart?.Invoke();
    }

    private void UpdateAim(Vector2 currentScreenPos)
    {
        if (!isAiming) return;

        Vector2 drag = currentScreenPos - aimStartScreen;
        float dragMag = drag.magnitude;

        Vector3 worldStart = ScreenToWorldOnAimPlane(aimStartScreen);
        Vector3 worldNow = ScreenToWorldOnAimPlane(currentScreenPos);

        Vector3 worldDrag = (worldNow - worldStart);
        worldDrag.y = 0f;

        Vector3 dir = (worldDrag.sqrMagnitude > 0.000001f) ? (-worldDrag.normalized) : cachedDir;

        float power01 = Mathf.Clamp01(dragMag / maxDragDistance);
        if (dragMag < minDragDistance) power01 = 0f;

        cachedDir = dir;
        cachedPower = power01;

        DrawTrajectoryLine(dir, power01);
    }

    private void ReleaseShot()
    {
        if (!isAiming) return;

        isAiming = false;
        ShowLine(false);
        onAimEnd?.Invoke();

        if (cachedPower <= 0.001f) return;

        if (!allowShootWhileNotGrounded && groundedGrace <= 0) return;

        lastShotTime = Time.time;
        nearStopTimer = 0f;

        rb.WakeUp();
        rb.AddForce(cachedDir * (shotForce * cachedPower), ForceMode.Impulse);
        onShot?.Invoke();
    }

    private void CancelAim()
    {
        isAiming = false;
        ShowLine(false);
        onAimEnd?.Invoke();
    }

    private bool CanAimNow()
    {
        if (rb.IsSleeping()) return true;

        return rb.linearVelocity.sqrMagnitude <= (stopSpeed * stopSpeed) &&
               rb.angularVelocity.sqrMagnitude <= (stopAngularSpeed * stopAngularSpeed);
    }

    private bool IsGroundedNow()
    {
        Vector3 origin = transform.position + Vector3.up * groundCheckUpOffset;
        return Physics.SphereCast(origin, groundCheckRadius, Vector3.down, out _,
            groundCheckDistance, groundMask, QueryTriggerInteraction.Collide);
    }

    private void ShowLine(bool show)
    {
        if (line == null) return;
        line.enabled = show;
        if (!show) line.positionCount = 0;
    }

  private void DrawTrajectoryLine(Vector3 dir, float power01)
  {
      if (line == null) return;

      Vector3 start = transform.position + Vector3.up * lineYOffset;

      float len = Mathf.Lerp(1.0f, 6.0f, power01);
      Vector3 end = start + dir * len;

      if (!IsFinite(start) || !IsFinite(end)) return;

      int n = Mathf.Max(2, curvePoints);
      line.positionCount = n;

      for (int i = 0; i < n; i++)
      {
          float t = i / (float)(n - 1);

          Vector3 p = Vector3.Lerp(start, end, t);

          float arc = 4f * t * (1f - t);
          p.y += curveHeight * arc;

          line.SetPosition(i, p);
      }
  }

    private Vector3 ScreenToWorldOnAimPlane(Vector2 screenPos)
    {
        if (aimCamera == null) return transform.position;
        if (!IsFinite(screenPos)) return transform.position;

        Plane plane = new Plane(Vector3.up, new Vector3(0f, transform.position.y + aimPlaneYOffset, 0f));
        Ray ray = aimCamera.ScreenPointToRay(screenPos);

        if (plane.Raycast(ray, out float enter))
        {
            Vector3 p = ray.GetPoint(enter);
            return IsFinite(p) ? p : transform.position;
        }

        return transform.position;
    }

    private static bool IsFinite(Vector2 v)
    {
        return !(float.IsNaN(v.x) || float.IsInfinity(v.x) || float.IsNaN(v.y) || float.IsInfinity(v.y));
    }

    private static bool IsFinite(Vector3 v)
    {
        return !(float.IsNaN(v.x) || float.IsInfinity(v.x) ||
                 float.IsNaN(v.y) || float.IsInfinity(v.y) ||
                 float.IsNaN(v.z) || float.IsInfinity(v.z));
    }

    public bool IsAiming() => isAiming;
}
