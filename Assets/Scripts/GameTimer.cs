using UnityEngine;
using TMPro;
using System;
using System.Collections;

public class GameTimer : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI timerText;
    [SerializeField] private TextMeshProUGUI deltaText;

    [SerializeField] private float startTime = 30f;

    [SerializeField] private float deltaShowTime = 0.9f;
    [SerializeField] private float deltaRisePixels = 28f;

    public event Action OnTimeUp;

    private float timeLeft;
    private bool running = true;

    private Coroutine deltaCo;
    private Vector2 deltaStartPos;

    private void Awake()
    {
        timeLeft = startTime;
        UpdateUI();

        if (deltaText != null)
        {
            deltaStartPos = deltaText.rectTransform.anchoredPosition;
            deltaText.text = "";
        }
    }

    private void Update()
    {
        if (!running) return;

        timeLeft -= Time.deltaTime;

        if (timeLeft <= 0f)
        {
            timeLeft = 0f;
            running = false;
            UpdateUI();
            OnTimeUp?.Invoke();
            return;
        }

        UpdateUI();
    }

    private void UpdateUI()
    {
        if (timerText == null) return;
        timerText.text = Mathf.CeilToInt(timeLeft).ToString();
    }

    public void AddTime(float seconds)
    {
        int delta = Mathf.RoundToInt(seconds);
        if (delta == 0) return;

        timeLeft = Mathf.Clamp(timeLeft + seconds, 0f, 999f);
        if (timeLeft > 0f) running = true;

        UpdateUI();
        ShowDelta(delta);
    }

    private void ShowDelta(int delta)
    {
        if (deltaText == null) return;

        if (deltaCo != null) StopCoroutine(deltaCo);
        deltaCo = StartCoroutine(DeltaRoutine(delta));
    }

    private IEnumerator DeltaRoutine(int delta)
    {
        deltaText.rectTransform.anchoredPosition = deltaStartPos;

        string sign = delta > 0 ? "+" : "";
        deltaText.text = sign + delta.ToString();

        Color c = deltaText.color;
        c.a = 1f;
        deltaText.color = c;

        float t = 0f;
        while (t < deltaShowTime)
        {
            t += Time.deltaTime;
            float p = Mathf.Clamp01(t / deltaShowTime);

            deltaText.rectTransform.anchoredPosition = deltaStartPos + Vector2.up * (deltaRisePixels * p);

            c.a = 1f - p;
            deltaText.color = c;

            yield return null;
        }

        deltaText.text = "";
        deltaText.rectTransform.anchoredPosition = deltaStartPos;
        deltaCo = null;
    }

    public bool IsRunning() => running;
}
