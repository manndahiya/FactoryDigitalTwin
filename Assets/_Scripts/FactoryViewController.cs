using UnityEngine;
using UnityEngine.Playables;

/// <summary>
/// Coordinates the factory viewpoints, roof animation, and Canvas panels.
/// Tracks camera movement separately from the roof so users can inspect
/// different parts of the facility while the roof stays open.
/// </summary>
public class FactoryViewController : MonoBehaviour
{
    [Header("Scene references")]
    [SerializeField] private PlayableDirector roofDirector;
    [SerializeField] private Transform mainCamera;
    [SerializeField] private Transform interiorView;
    [SerializeField] private Transform assemblyView;

    [Header("Canvas panels")]
    [SerializeField] private GameObject homePanel;
    [SerializeField] private GameObject interiorInfoPanel;
    [SerializeField] private GameObject zonePanel;
    [SerializeField] private GameObject cctvControls;

    [Header("Camera timing")]
    [SerializeField, Min(0.01f)] private float zoneMoveDuration = 0.65f;

    private enum View
    {
        Home,
        Interior,
        Assembly,
        Cctv
    }

    // The requested view changes on click. The camera and roof move toward it over time.
    private View requestedView = View.Home;

    private Vector3 homePosition;
    private Quaternion homeRotation;
    private double timelineDuration;

    // Normalized Timeline position: 0 is fully closed, 1 is fully open.
    private float roofProgress;

    private Vector3 cameraStartPosition;
    private Quaternion cameraStartRotation;
    private Vector3 cameraTargetPosition;
    private Quaternion cameraTargetRotation;
    private float cameraElapsed;
    private float cameraDuration;

    private bool CameraIsMoving => cameraElapsed < cameraDuration;

#if UNITY_WEBGL && !UNITY_EDITOR
    // Implemented by CameraFeed.jslib in the browser player.
    [System.Runtime.InteropServices.DllImport("__Internal")]
    private static extern void NotifyCameraFeedClick(string cameraId);
#endif

    private void Awake()
    {
        // The Main Camera's scene placement defines the starting exterior shot.
        homePosition = mainCamera.position;
        homeRotation = mainCamera.rotation;

        timelineDuration = roofDirector.duration;

        // Prepare the Timeline for manual evaluation and apply its closed pose at startup.
        roofDirector.RebuildGraph();

        ApplyRoof();
        UpdatePanels();
    }

    public void ShowInterior()
    {
        bool returningFromCloseUp =
            requestedView == View.Assembly || requestedView == View.Cctv;

        // Returning from a close-up only moves the camera. Entering from Home
        // gives the camera the same duration as the roof lift.
        float duration = returningFromCloseUp
            ? zoneMoveDuration
            : (float)timelineDuration;

        ChangeView(View.Interior, interiorView.position, interiorView.rotation, duration);
    }

    public void ShowHome()
    {
        ChangeView(View.Home, homePosition, homeRotation, (float)timelineDuration);
    }

    public void ShowAssembly()
    {
        // Enter the zone from the full-floor view once the roof and camera have settled.
        if (requestedView != View.Interior || roofProgress < 1f || CameraIsMoving)
            return;

        ChangeView(View.Assembly, assemblyView.position, assemblyView.rotation, zoneMoveDuration);
    }

    public void ShowCctv(ZoneCameraAngle cameraPoint)
    {
        // Only accept camera selections when the factory floor is exposed.
        if (cameraPoint == null || roofProgress < 1f || requestedView == View.Home)
            return;

        ChangeView(View.Cctv, cameraPoint.Position, cameraPoint.Rotation, zoneMoveDuration);

        Debug.Log($"ON_CameraFeed_CLICK · {cameraPoint.CameraId}");

#if UNITY_WEBGL && !UNITY_EDITOR
        // The host page uses the selected camera ID to identify the corresponding stream.
        NotifyCameraFeedClick(cameraPoint.CameraId);
#endif
    }

    private void ChangeView(View nextView, Vector3 position, Quaternion rotation, float duration)
    {
        // All CCTV mounts share one view state, so a repeated CCTV request can select a new mount.
        if (requestedView == nextView && nextView != View.Cctv)
            return;

        requestedView = nextView;

        // Capture the current pose so a new request can interrupt a transition
        // from the camera's actual position and rotation.
        cameraStartPosition = mainCamera.position;
        cameraStartRotation = mainCamera.rotation;
        cameraTargetPosition = position;
        cameraTargetRotation = rotation;
        cameraElapsed = 0f;
        cameraDuration = Mathf.Max(0.01f, duration);

        UpdatePanels();
    }

    private void Update()
    {
        // Home closes the roof. Interior, Assembly, and CCTV share the open pose.
        float roofTarget = requestedView == View.Home ? 0f : 1f;

        if (roofProgress == roofTarget && !CameraIsMoving)
            return;

        if (roofProgress != roofTarget)
        {
            // Convert elapsed frame time to a fraction of the full lift duration.
            // MoveTowards clamps to the target when the remaining distance is smaller than one step.
            float seconds = Mathf.Max(0.01f, (float)timelineDuration);
            roofProgress = Mathf.MoveTowards(
                roofProgress, roofTarget, Time.deltaTime / seconds
            );

            ApplyRoof();
        }

        if (CameraIsMoving)
        {
            // Ease the camera at both ends and apply the same blend to position and rotation.
            cameraElapsed = Mathf.Min(cameraElapsed + Time.deltaTime, cameraDuration);
            float blend = Mathf.SmoothStep(0f, 1f, cameraElapsed / cameraDuration);

            mainCamera.SetPositionAndRotation(
                Vector3.Lerp(cameraStartPosition, cameraTargetPosition, blend),
                Quaternion.Slerp(cameraStartRotation, cameraTargetRotation, blend)
            );
        }

        // Reveal the destination panel once both the camera and roof have arrived.
        if (roofProgress == roofTarget && !CameraIsMoving)
            UpdatePanels();
    }

    private void ApplyRoof()
    {
        // Convert normalized progress to Timeline seconds. Sampling an earlier
        // time when returning Home reverses the lift using the same animation.
        roofDirector.time = roofProgress * timelineDuration;
        roofDirector.Evaluate();
    }

    private void UpdatePanels()
    {
        bool settled = !CameraIsMoving;
        bool roofOpen = roofProgress == 1f;

        homePanel.SetActive(settled && requestedView == View.Home && roofProgress == 0f);
        interiorInfoPanel.SetActive(settled && requestedView == View.Interior && roofOpen);
        zonePanel.SetActive(settled && requestedView == View.Assembly && roofOpen);

        if (cctvControls != null)
        {
            // Keep the camera selector available during CCTV moves so another
            // mount can be selected before the current move finishes.
            bool showCameras = roofOpen &&
                (requestedView == View.Interior || requestedView == View.Cctv);

            cctvControls.SetActive(showCameras);
        }
    }
}