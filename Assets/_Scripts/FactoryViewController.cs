using UnityEngine;
using UnityEngine.Playables;

public class FactoryViewController : MonoBehaviour
{
    [SerializeField] private PlayableDirector roofDirector;
    [SerializeField] private Transform mainCamera;
    [SerializeField] private Transform interiorView;
    [SerializeField] private GameObject lightSwitch;
    [SerializeField] private GameObject interiorInfoPanel;

    private Vector3 homePosition;
    private Quaternion homeRotation;
    private double timelineDuration;
    private float progress;
    private bool wantsInterior;

    private void Awake()
    {
        homePosition = mainCamera.position;
        homeRotation = mainCamera.rotation;

        timelineDuration = roofDirector.duration;
        roofDirector.RebuildGraph();
        ApplyView();
    }

    public void ShowInterior()
    {
        wantsInterior = true;
    }

    public void ShowHome()
    {
        wantsInterior = false;
       // interiorInfoPanel.SetActive(false);
    }

    private void Update()
    {
        float target = wantsInterior ? 1f : 0f;

        if (progress == target)
            return;

        float step = (float)(Time.deltaTime / timelineDuration);
        progress = Mathf.MoveTowards(progress, target, step);

        ApplyView();
    }

    private void ApplyView()
    {
        roofDirector.time = progress * timelineDuration;
        roofDirector.Evaluate();

        float cameraBlend = Mathf.SmoothStep(0f, 1f, progress);
        mainCamera.SetPositionAndRotation(
            Vector3.Lerp(homePosition, interiorView.position, cameraBlend),
            Quaternion.Slerp(homeRotation, interiorView.rotation, cameraBlend)
        );

       // lightSwitch.SetActive(progress >= 0.5f);
       // interiorInfoPanel.SetActive(wantsInterior && progress == 1f);
    }
}