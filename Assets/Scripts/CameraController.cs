using UnityEngine;

public class CameraController : MonoBehaviour
{
    [SerializeField] private Transform ball;
    [SerializeField] private Rigidbody ballRb;
    [SerializeField] private GolfBallController ballController;
    [SerializeField] private LineRenderer trajectoryLine;

    [Header("Follow")]
    [SerializeField] private float followSmoothTime = 0.22f;
    [SerializeField] private float rotationSmoothTime = 0.18f;

    [Header("Aim framing")]
    [SerializeField] private float aimSmoothTime = 0.14f;
    [SerializeField, Range(0f, 1f)] private float aimFocus = 0.6f;
    [SerializeField] private float aimPan = 0.25f;

    [Header("Shot look-ahead")]
    [SerializeField] private float lookAheadDistance = 1.5f;

    private Vector3 offsetWorld;
    private Vector3 posVel;

    private enum Mode { Follow, Aim, Shot }
    private Mode mode = Mode.Follow;

    private void Start()
    {
        if (ball != null)
        {
            if (ballRb == null) ballRb = ball.GetComponent<Rigidbody>();
            if (ballController == null) ballController = ball.GetComponent<GolfBallController>();
        }

        offsetWorld = (ball != null) ? (transform.position - ball.position) : transform.position;

        if (ballController != null)
        {
            ballController.onAimStart.AddListener(() => mode = Mode.Aim);
            ballController.onAimEnd.AddListener(() => { if (mode != Mode.Shot) mode = Mode.Follow; });
            ballController.onShot.AddListener(() =>
            {
                mode = Mode.Shot;
                CancelInvoke(nameof(BackToFollow));
                Invoke(nameof(BackToFollow), 0.35f);
            });
        }

        if (trajectoryLine != null) trajectoryLine.useWorldSpace = true;
    }

    private void LateUpdate()
    {
        if (ball == null) return;

        bool aiming = ballController != null && ballController.IsAiming();
        bool hasLine = trajectoryLine != null && trajectoryLine.enabled && trajectoryLine.positionCount >= 2;

        Vector3 desiredPos;
        Vector3 desiredLookAt;
        float smoothTime = followSmoothTime;

        if (aiming && hasLine)
        {
            Vector3 p0 = ball.position;
            Vector3 p1 = trajectoryLine.GetPosition(1);

            if (!IsFinite(p0) || !IsFinite(p1))
                return;

            Vector3 focus = Vector3.Lerp(p0, p1, aimFocus);

            Vector3 dir = (p1 - p0);
            dir.y = 0f;
            Vector3 dirN = dir.sqrMagnitude > 0.000001f ? dir.normalized : Vector3.zero;

            desiredPos = focus + offsetWorld + dirN * (aimPan * dir.magnitude);
            desiredLookAt = focus;
            smoothTime = aimSmoothTime;
        }
        else
        {
            desiredPos = ball.position + offsetWorld;

            Vector3 lookPoint = ball.position;

            if (mode == Mode.Shot && ballRb != null)
            {
#if UNITY_6000_0_OR_NEWER
                Vector3 v = ballRb.linearVelocity;
#else
                Vector3 v = ballRb.velocity;
#endif
                Vector3 vFlat = new Vector3(v.x, 0f, v.z);
                if (vFlat.sqrMagnitude > 0.01f)
                    lookPoint = ball.position + vFlat.normalized * lookAheadDistance;
            }

            desiredLookAt = lookPoint;
        }

        if (!IsFinite(desiredPos) || !IsFinite(desiredLookAt))
            return;

        transform.position = Vector3.SmoothDamp(transform.position, desiredPos, ref posVel, smoothTime);

        Vector3 to = (desiredLookAt - transform.position);
        if (to.sqrMagnitude > 0.0001f)
        {
            Quaternion desiredRot = Quaternion.LookRotation(to.normalized, Vector3.up);
            float t = 1f - Mathf.Exp(-Time.deltaTime / Mathf.Max(0.0001f, rotationSmoothTime));
            transform.rotation = Quaternion.Slerp(transform.rotation, desiredRot, t);
        }
    }

    private void BackToFollow()
    {
        mode = Mode.Follow;
    }

    private static bool IsFinite(Vector3 v)
    {
        return !(float.IsNaN(v.x) || float.IsInfinity(v.x) ||
                 float.IsNaN(v.y) || float.IsInfinity(v.y) ||
                 float.IsNaN(v.z) || float.IsInfinity(v.z));
    }
}
