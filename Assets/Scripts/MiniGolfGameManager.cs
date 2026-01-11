using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class MiniGolfGameManager : MonoBehaviour
{
    [SerializeField] private GameTimer timer;
    [SerializeField] private GolfBallController ballController;
    [SerializeField] private Rigidbody ballRb;
    [SerializeField] private Transform ballSpawn;

    [SerializeField] private MiniGolfHole[] holes;
    [SerializeField] private Transform[] holeSpawnPoints;

    [SerializeField] private float ballRestSpeed = 0.12f;
    [SerializeField] private float ballRestAngular = 1.2f;
    [SerializeField] private float restHoldTime = 0.25f;

    [SerializeField] private GameObject gameOverPanel;

    private bool shotInProgress;
    private bool resolvedThisShot;
    private float restTimer;

    private bool isHolding;
    private bool gameOver;

    private void Awake()
    {
        if (ballController == null && ballRb != null) ballController = ballRb.GetComponent<GolfBallController>();
        if (ballRb == null && ballController != null) ballRb = ballController.GetComponent<Rigidbody>();

        if (timer != null)
            timer.OnTimeUp += HandleGameOver;

        if (ballController != null)
        {
            ballController.onShot.AddListener(OnShot);
            ballController.onAimStart.AddListener(OnAimStart);
            ballController.onAimEnd.AddListener(OnAimEnd);
        }

        if (holes != null)
        {
            foreach (var h in holes)
            {
                if (h == null) continue;
                h.OnCaptured += OnHoleCaptured;
            }
        }

        if (gameOverPanel != null) gameOverPanel.SetActive(false);
    }

    private void OnDestroy()
    {
        if (timer != null) timer.OnTimeUp -= HandleGameOver;

        if (holes != null)
        {
            foreach (var h in holes)
            {
                if (h == null) continue;
                h.OnCaptured -= OnHoleCaptured;
            }
        }
    }

    private void Update()
    {
        if (gameOver) return;

        if (!shotInProgress || resolvedThisShot) return;
        if (ballRb == null) return;

        float v = ballRb.linearVelocity.magnitude;
        float av = ballRb.angularVelocity.magnitude;

        bool resting = v <= ballRestSpeed && av <= ballRestAngular;

        if (resting) restTimer += Time.deltaTime;
        else restTimer = 0f;

        if (restTimer >= restHoldTime)
            ResolveShot(false);
    }

    private void OnAimStart()
    {
        isHolding = true;
    }

    private void OnAimEnd()
    {
        isHolding = false;
    }

    private void OnShot()
    {
        if (gameOver) return;

        shotInProgress = true;
        resolvedThisShot = false;
        restTimer = 0f;
    }

    private void OnHoleCaptured(MiniGolfHole hole, Rigidbody rb)
    {
        if (gameOver) return;
        if (resolvedThisShot) return;

        if (hole.State == MiniGolfHole.HoleState.Good) timer.AddTime(5f);
        else timer.AddTime(-10f);

        ResolveShot(true);
    }

    private void ResolveShot(bool madeIt)
    {
        if (gameOver) return;

        resolvedThisShot = true;
        shotInProgress = false;

        StartCoroutine(AfterShotRoutine());
    }

    private IEnumerator AfterShotRoutine()
    {
        while (isHolding)
            yield return null;

        if (gameOver) yield break;

        RepositionHoles();
        ResetBall();
    }

    private void ResetBall()
    {
        if (ballRb == null || ballSpawn == null) return;

        ballRb.linearVelocity = Vector3.zero;
        ballRb.angularVelocity = Vector3.zero;
        ballRb.position = ballSpawn.position;
        ballRb.rotation = ballSpawn.rotation;
        ballRb.Sleep();
    }

    private void RepositionHoles()
    {
        if (holes == null || holes.Length == 0) return;
        if (holeSpawnPoints == null || holeSpawnPoints.Length == 0) return;

        List<int> used = new List<int>(holes.Length);

        foreach (var h in holes)
        {
            if (h == null) continue;

            int idx = PickUnusedIndex(used, holeSpawnPoints.Length);
            used.Add(idx);

            Transform sp = holeSpawnPoints[idx];
            h.transform.position = sp.position;
            h.transform.rotation = sp.rotation;
        }
    }

    private int PickUnusedIndex(List<int> used, int count)
    {
        if (used.Count >= count) return Random.Range(0, count);

        int idx;
        int guard = 0;
        do
        {
            idx = Random.Range(0, count);
            guard++;
        }
        while (used.Contains(idx) && guard < 50);

        return idx;
    }

    private void HandleGameOver()
    {
        gameOver = true;

        if (gameOverPanel != null) gameOverPanel.SetActive(true);

        if (ballController != null) ballController.enabled = false;

        if (ballRb != null)
        {
            ballRb.linearVelocity = Vector3.zero;
            ballRb.angularVelocity = Vector3.zero;
            ballRb.Sleep();
        }
    }
}
