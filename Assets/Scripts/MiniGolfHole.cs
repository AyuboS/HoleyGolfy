using UnityEngine;
using System;
using System.Collections;

[RequireComponent(typeof(Collider))]
public class MiniGolfHole : MonoBehaviour
{
    public enum HoleState { Good, Bad }

    [Header("State")]
    [SerializeField] private HoleState startState = HoleState.Good;
    [SerializeField] private bool canSwitchState = true;

    [SerializeField] private float minSwitchTime = 4f;
    [SerializeField] private float maxSwitchTime = 9f;
    [SerializeField] private float warningDuration = 1.0f;
    [SerializeField] private float warningBlinkRate = 10f;

    [Header("Capture")]
    [SerializeField] private string ballTag = "Ball";

    [Header("Visual")]
    [SerializeField] private Renderer holeRenderer;
    [SerializeField] private Color goodColor = new Color(0.2f, 0.6f, 1f, 1f);
    [SerializeField] private Color badColor = new Color(1f, 0.2f, 0.2f, 1f);
    [SerializeField] private Color warningColor = Color.white;

    [Header("Tags")]
    [SerializeField] private string goodTag = "Blue";
    [SerializeField] private string badTag = "Red";

    public HoleState State { get; private set; }
    public event Action<MiniGolfHole, Rigidbody> OnCaptured;

    private Material mat;
    private int baseColorId = -1;
    private bool capturedThisStay;

    private void Awake()
    {
        var c = GetComponent<Collider>();
        c.isTrigger = true;

        if (holeRenderer == null) holeRenderer = GetComponentInChildren<Renderer>();
        if (holeRenderer != null)
        {
            mat = holeRenderer.material;
            baseColorId = mat.HasProperty("_BaseColor") ? Shader.PropertyToID("_BaseColor") : -1;
        }

        SetState(startState);
    }

    private void OnEnable()
    {
        capturedThisStay = false;
        if (canSwitchState) StartCoroutine(SwitchLoop());
    }

    private void OnDisable()
    {
        StopAllCoroutines();
    }

    private IEnumerator SwitchLoop()
    {
        while (true)
        {
            yield return new WaitForSeconds(UnityEngine.Random.Range(minSwitchTime, maxSwitchTime));
            if (!canSwitchState) continue;

            yield return FlashWarning();
            SetState(State == HoleState.Good ? HoleState.Bad : HoleState.Good);
        }
    }

    private IEnumerator FlashWarning()
    {
        if (mat == null) yield break;

        float endTime = Time.time + warningDuration;
        bool on = false;

        while (Time.time < endTime)
        {
            on = !on;
            ApplyColor(on ? warningColor : GetStateColor(State));
            yield return new WaitForSeconds(1f / Mathf.Max(1f, warningBlinkRate));
        }

        ApplyColor(GetStateColor(State));
    }

    private void SetState(HoleState s)
    {
        State = s;
        ApplyColor(GetStateColor(State));

        if (State == HoleState.Good && !string.IsNullOrEmpty(goodTag)) gameObject.tag = goodTag;
        if (State == HoleState.Bad && !string.IsNullOrEmpty(badTag)) gameObject.tag = badTag;
    }

    private Color GetStateColor(HoleState s) => s == HoleState.Good ? goodColor : badColor;

    private void ApplyColor(Color c)
    {
        if (mat == null) return;
        if (baseColorId != -1) mat.SetColor(baseColorId, c);
        else mat.color = c;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (capturedThisStay) return;

        var rb = other.attachedRigidbody;
        if (rb == null) return;

        if (!string.IsNullOrEmpty(ballTag) && !other.CompareTag(ballTag) && !rb.CompareTag(ballTag)) return;

        capturedThisStay = true;

        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
        rb.Sleep();

        OnCaptured?.Invoke(this, rb);
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.attachedRigidbody == null) return;
        capturedThisStay = false;
    }
}
