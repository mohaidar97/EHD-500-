using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using TMPro;

public class TrackedImageOverlay : MonoBehaviour
{
    [Header("References")]
    [Tooltip("Drag AR Tracked Image Manager (from XR Origin) here.")]
    public ARTrackedImageManager imageManager;

    [Header("Text prefab (TextMeshPro)")]
    [Tooltip("Prefab that contains a TextMeshPro (3D text).")]
    public GameObject labelPrefab;

    [Header("Placement")]
    [Tooltip("Offset (meters) from the tracked image center.")]
    public Vector3 localOffset = new Vector3(0f, 0.05f, 0f);

    [System.Serializable]
    public struct ImageText
    {
        [Tooltip("Must match EXACTLY the name in the XR Reference Image Library (e.g., 'Switch 1').")]
        public string imageName;

        [TextArea]
        public string text;
    }

    public List<ImageText> texts = new List<ImageText>();

    private Dictionary<string, string> nameToText = new Dictionary<string, string>();
    private Dictionary<TrackableId, GameObject> spawned = new Dictionary<TrackableId, GameObject>();

    void Awake()
    {
        BuildMap();
    }

    void OnEnable()
    {
        BuildMap();

        if (imageManager == null)
        {
            Debug.LogError("TrackedImageOverlay: imageManager is NULL. Assign ARTrackedImageManager in Inspector.");
            return;
        }

        imageManager.trackedImagesChanged += OnChanged;
    }

    void OnDisable()
    {
        if (imageManager != null)
            imageManager.trackedImagesChanged -= OnChanged;
    }

    void BuildMap()
    {
        nameToText.Clear();
        foreach (var it in texts)
        {
            if (!string.IsNullOrWhiteSpace(it.imageName))
                nameToText[it.imageName] = it.text;
        }
    }

    void OnChanged(ARTrackedImagesChangedEventArgs args)
    {
        foreach (var img in args.added) Upsert(img);
        foreach (var img in args.updated) Upsert(img);
        foreach (var img in args.removed) Remove(img);
    }

    void Upsert(ARTrackedImage img)
    {
        // Show for Tracking + Limited, hide only for None
        bool visible = img.trackingState != TrackingState.None;

        // Helpful log for debugging on device (Android Logcat)
        Debug.Log($"IMAGE: {img.referenceImage.name} state={img.trackingState}");

        if (!spawned.TryGetValue(img.trackableId, out var go) || go == null)
        {
            go = Instantiate(labelPrefab, img.transform);
            go.transform.localPosition = localOffset;
            spawned[img.trackableId] = go;
        }

        go.SetActive(visible);
        if (!visible) return;

        // Update text
        string key = img.referenceImage.name;
        string msg = nameToText.TryGetValue(key, out var t) ? t : $"Found: {key}";

        var tmp = go.GetComponentInChildren<TextMeshPro>(true);
        if (tmp != null)
            tmp.text = msg;

        // Billboard: always face the camera
        // Ensure your AR Camera tag is MainCamera for Camera.main to work.
        var cam = Camera.main;
        if (cam != null)
        {
            Vector3 dir = go.transform.position - cam.transform.position;
            if (dir.sqrMagnitude > 0.0001f)
                go.transform.rotation = Quaternion.LookRotation(dir);
        }
    }

    void Remove(ARTrackedImage img)
    {
        if (spawned.TryGetValue(img.trackableId, out var go) && go != null)
        {
            Destroy(go);
        }
        spawned.Remove(img.trackableId);
    }
}
