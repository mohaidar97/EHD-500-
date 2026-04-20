using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using TMPro;

public class TrackedImageOverlay : MonoBehaviour
{
    [Header("References")]
    public ARTrackedImageManager imageManager;
    public TextMeshPro textPrefab;
    public GameObject labelPrefab;
    public PortRaycaster portRaycaster;

    [Header("Template Placement")]
    public GameObject switchTemplateRoot;
    public Vector3 templateLocalOffset = Vector3.zero;
    public Vector3 templateLocalEulerOffset = Vector3.zero;
    public bool hideTemplateWhenTrackingLost = false;
    public bool lockTemplateAfterFirstTracking = true;
    public bool allowSwitchToNewTrackedImage = true;
    public bool faceCameraOnPlacement = true;

    [Header("Label Placement")]
    public Vector3 localOffset = new Vector3(0f, 0.01f, 0f);

    [Header("Texts")]
    public List<string> texts = new List<string>();

    private readonly Dictionary<string, GameObject> spawnedLabels = new Dictionary<string, GameObject>();

    private ARTrackedImage currentAnchor;
    private Transform runtimeTemplateAnchor;
    private bool templatePlaced = false;
    private string currentTrackedImageName = null;

    private void OnEnable()
    {
        if (imageManager != null)
            imageManager.trackedImagesChanged += OnTrackedImagesChanged;
    }

    private void OnDisable()
    {
        if (imageManager != null)
            imageManager.trackedImagesChanged -= OnTrackedImagesChanged;
    }

    private void OnTrackedImagesChanged(ARTrackedImagesChangedEventArgs args)
    {
        foreach (var trackedImage in args.added)
        {
            UpdateOrCreateLabel(trackedImage);
            UpdateTemplatePlacement(trackedImage);
        }

        foreach (var trackedImage in args.updated)
        {
            UpdateOrCreateLabel(trackedImage);
            UpdateTemplatePlacement(trackedImage);
        }

        foreach (var trackedImage in args.removed)
        {
            string key = trackedImage.referenceImage.name;

            if (spawnedLabels.ContainsKey(key))
            {
                Destroy(spawnedLabels[key]);
                spawnedLabels.Remove(key);
            }

            if (currentAnchor == trackedImage)
            {
                currentAnchor = null;

                if (switchTemplateRoot != null && hideTemplateWhenTrackingLost && !templatePlaced)
                {
                    switchTemplateRoot.SetActive(false);
                }
            }
        }
    }

    private void UpdateOrCreateLabel(ARTrackedImage trackedImage)
    {
        string key = trackedImage.referenceImage.name;

        if (trackedImage.trackingState != TrackingState.Tracking)
        {
            if (spawnedLabels.ContainsKey(key))
                spawnedLabels[key].SetActive(false);

            return;
        }

        GameObject label;

        if (!spawnedLabels.TryGetValue(key, out label))
        {
            if (labelPrefab != null)
            {
                label = Instantiate(labelPrefab, trackedImage.transform);
            }
            else if (textPrefab != null)
            {
                TextMeshPro tmp = Instantiate(textPrefab, trackedImage.transform);
                label = tmp.gameObject;
            }
            else
            {
                return;
            }

            spawnedLabels[key] = label;
        }

        label.SetActive(true);
        label.transform.SetParent(trackedImage.transform);
        label.transform.localPosition = localOffset;
        label.transform.localRotation = Quaternion.identity;

        TextMeshPro tmpText = label.GetComponentInChildren<TextMeshPro>();
        if (tmpText != null)
        {
            tmpText.text = key;
        }
    }

    private void UpdateTemplatePlacement(ARTrackedImage trackedImage)
    {
        if (switchTemplateRoot == null)
            return;

        if (trackedImage.trackingState != TrackingState.Tracking)
        {
            if (!templatePlaced && currentAnchor == trackedImage && hideTemplateWhenTrackingLost)
            {
                switchTemplateRoot.SetActive(false);
            }

            return;
        }

        string newTrackedImageName = trackedImage.referenceImage.name;
        if (portRaycaster != null)
        {
            portRaycaster.SetCurrentSwitchId(newTrackedImageName);
        }

        bool switchingToDifferentTrackedImage =
            templatePlaced &&
            allowSwitchToNewTrackedImage &&
            !string.IsNullOrEmpty(currentTrackedImageName) &&
            currentTrackedImageName != newTrackedImageName;

        currentAnchor = trackedImage;

        EnsureRuntimeTemplateAnchor();

        Vector3 targetWorldPosition = trackedImage.transform.TransformPoint(templateLocalOffset);
        Quaternion targetWorldRotation;

        if (faceCameraOnPlacement && Camera.main != null)
        {
            Vector3 toCamera = Camera.main.transform.position - targetWorldPosition;
            toCamera.y = 0f;

            if (toCamera.sqrMagnitude < 0.0001f)
            {
                toCamera = -Camera.main.transform.forward;
                toCamera.y = 0f;
            }

            targetWorldRotation = Quaternion.LookRotation(toCamera.normalized, Vector3.up) * Quaternion.Euler(templateLocalEulerOffset);
        }
        else
        {
            targetWorldRotation = trackedImage.transform.rotation * Quaternion.Euler(templateLocalEulerOffset);
        }

        if (!templatePlaced || switchingToDifferentTrackedImage)
        {
            runtimeTemplateAnchor.SetPositionAndRotation(targetWorldPosition, targetWorldRotation);

            if (switchTemplateRoot.transform.parent != runtimeTemplateAnchor)
            {
                switchTemplateRoot.transform.SetParent(runtimeTemplateAnchor, false);
            }

            switchTemplateRoot.transform.localPosition = Vector3.zero;
            switchTemplateRoot.transform.localRotation = Quaternion.identity;
            switchTemplateRoot.transform.localScale = Vector3.one;
            switchTemplateRoot.SetActive(true);

            templatePlaced = true;
            currentTrackedImageName = newTrackedImageName;
            return;
        }

        if (!lockTemplateAfterFirstTracking)
        {
            runtimeTemplateAnchor.position = Vector3.Lerp(runtimeTemplateAnchor.position, targetWorldPosition, 0.2f);
            runtimeTemplateAnchor.rotation = Quaternion.Slerp(runtimeTemplateAnchor.rotation, targetWorldRotation, 0.2f);
        }

        switchTemplateRoot.SetActive(true);
    }

    private void EnsureRuntimeTemplateAnchor()
    {
        if (runtimeTemplateAnchor != null)
            return;

        GameObject anchorObject = new GameObject("TrackedTemplateAnchor_Runtime");
        runtimeTemplateAnchor = anchorObject.transform;
    }
}