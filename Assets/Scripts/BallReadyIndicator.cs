using UnityEngine;

public class BallReadyIndicator : MonoBehaviour
{
    [SerializeField] private GolfBallController controller;
    [SerializeField] private Renderer rend;

    private void Awake()
    {
        if (controller == null) controller = GetComponentInParent<GolfBallController>();
        if (rend == null) rend = GetComponent<Renderer>();
    }

    private void Update()
    {
        if (controller == null || rend == null) return;
        rend.enabled = !controller.IsAiming();
    }
}
