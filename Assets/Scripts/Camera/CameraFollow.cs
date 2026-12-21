using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    [Header("Follow Target")]

    [Tooltip("The player that the camera follows.")]
    [SerializeField] private Transform target;


    [Header("Camera Settings")]

    [Tooltip("Camera height above the focus plane.")]
    [SerializeField] private float cameraHeight = 12f;

    [Tooltip("Downward viewing angle of the camera.")]
    [SerializeField, Range(10f, 89f)]
    private float cameraAngle = 55f;

    [Tooltip("Fixed vertical position of the focus point.")]
    [SerializeField] private float focusHeight = 0.5f;

    [Tooltip("Time required for smooth camera following.")]
    [SerializeField] private float smoothTime = 0.12f;


    private Vector3 followVelocity;


    private void Start()
    {
        if (target == null)
        {
            Debug.LogError("Camera target is not assigned.");
            enabled = false;
            return;
        }

        transform.position = CalculateCameraPosition();
        transform.rotation = Quaternion.Euler(cameraAngle, 0f, 0f);
    }


    private void LateUpdate()
    {
        if (target == null)
            return;

        Vector3 desiredPosition = CalculateCameraPosition();

        transform.position = Vector3.SmoothDamp(
            transform.position,
            desiredPosition,
            ref followVelocity,
            smoothTime
        );

        transform.rotation = Quaternion.Euler(
            cameraAngle, 0f, 0f
        );
    }


    private Vector3 CalculateCameraPosition()
    {
        float angleRadians = cameraAngle * Mathf.Deg2Rad;

        float backwardDistance =
            cameraHeight / Mathf.Tan(angleRadians);

        return new Vector3(
            target.position.x,
            focusHeight + cameraHeight,
            target.position.z - backwardDistance
        );
    }
}