using UnityEngine;

public class FlagFloat : MonoBehaviour
{
    [SerializeField] private float bobHeight = 0.12f;
    [SerializeField] private float bobSpeed = 1.6f;
    [SerializeField] private float rotateSpeed = 35f;
    [SerializeField] private bool rotate = true;

    private Vector3 startLocalPos;

    private void Awake()
    {
        startLocalPos = transform.localPosition;
    }

    private void Update()
    {
        float y = Mathf.Sin(Time.time * bobSpeed) * bobHeight;
        transform.localPosition = startLocalPos + new Vector3(0f, y, 0f);

        if (rotate)
            transform.Rotate(0f, rotateSpeed * Time.deltaTime, 0f, Space.Self);
    }
}