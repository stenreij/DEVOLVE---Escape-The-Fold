using UnityEngine;

[DefaultExecutionOrder(200)]
public sealed class FloorFill : MonoBehaviour
{
    private Camera levelCamera;

    private void LateUpdate()
    {
        if (levelCamera == null) levelCamera = Camera.main;
        if (levelCamera == null) return;
        float height = levelCamera.orthographicSize * 2f;
        transform.localScale = new Vector3(height * levelCamera.aspect + 1f, height + 1f, 1f);
    }
}
