using UnityEngine;

public class RingAutoPlace : MonoBehaviour
{
    [SerializeField] private SphereCollider ballCollider;
    [SerializeField] private float yOffset = 0.01f;

    private void Awake()
    {
        if (ballCollider == null) ballCollider = GetComponentInParent<SphereCollider>();
        Apply();
    }

    private void OnValidate()
    {
        Apply();
    }

    private void Apply()
    {
        if (ballCollider == null) return;

        float radiusWorld = ballCollider.radius * ballCollider.transform.lossyScale.y;

        Vector3 lp = transform.localPosition;
        lp.x = 0f;
        lp.z = 0f;
        lp.y = -radiusWorld + yOffset;
        transform.localPosition = lp;
    }
}
