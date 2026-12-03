using UnityEngine;

public class ZoneCameraAngle : MonoBehaviour
{
    [SerializeField] private string cameraId = "CAM-01";
    [SerializeField, Range(-89f, 89f)] private float pitch = 25f;
    [SerializeField, Range(-180f, 180f)] private float yaw;

    public string CameraId => cameraId;
    public Vector3 Position => transform.position;
    public Quaternion Rotation => Quaternion.Euler(pitch, yaw, 0f);
}