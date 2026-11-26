using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    public Transform target;
    public float height = 2f;
    public float smoothSpeed = 8f;

    private void LateUpdate()
    {
        if (target == null)
        {
            return;
        }

        Vector3 desiredPosition = new Vector3(target.position.x, height, transform.position.z);
        transform.position = Vector3.Lerp(transform.position, desiredPosition, smoothSpeed * Time.deltaTime);
    }
}
