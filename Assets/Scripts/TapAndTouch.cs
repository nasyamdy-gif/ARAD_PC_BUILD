using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem.EnhancedTouch;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

// Places the PC on a detected surface and handles
// rotating, zooming, tapping parts and resetting.
public class TapAndTouch : MonoBehaviour
{
    [Header("PC Model")]
    public GameObject PC;

    [Header("AR Managers")]
    public ARRaycastManager m_RaycastManager;
    public ARAnchorManager m_ReferencePointManager;
    public ARPlaneManager m_PlaneManager;

    // The anchor keeps the PC fixed to its real-world spot.
    private ARAnchor currentAnchor;
    private GameObject placedPC;
    private Vector3 startScale;
    // Current zoom level (1 = original size).
    private float zoom = 1f;
    // Stops a pinch from also counting as a tap or drag.
    private bool usedTwoFingers;
    // Handles the message box and Reset button.
    private PCUserInterface m_UI;

    static List<ARRaycastHit> s_Hits =
        new List<ARRaycastHit>();

    // Runs once at startup: finds the AR managers, checks
    // nothing is missing and turns on horizontal planes.
    void Awake()
    {
        // Get the UI script, adding it if it is not there yet.
        m_UI = GetComponent<PCUserInterface>();

        if (m_UI == null)
            m_UI = gameObject.AddComponent<PCUserInterface>();

        // Get the AR managers from this GameObject
        // if they have not been assigned in the Inspector.

        if (m_RaycastManager == null)
            m_RaycastManager = GetComponent<ARRaycastManager>();

        if (m_ReferencePointManager == null)
            m_ReferencePointManager = GetComponent<ARAnchorManager>();

        if (m_PlaneManager == null)
            m_PlaneManager = GetComponent<ARPlaneManager>();

        // Check that all required components exist.
        if (m_RaycastManager == null ||
            m_ReferencePointManager == null ||
            m_PlaneManager == null ||
            PC == null)
        {
            Debug.LogError("An AR Manager or the PC prefab is missing!");
            enabled = false;
            return;
        }

        // Enable horizontal plane detection.
        m_PlaneManager.requestedDetectionMode =
            PlaneDetectionMode.Horizontal;

        m_PlaneManager.enabled = true;
    }

    // Turn touch input on and off with this script.
    void OnEnable()
    {
        EnhancedTouchSupport.Enable();
    }

    void OnDisable()
    {
        EnhancedTouchSupport.Disable();
    }

    // Runs every frame and decides which gesture is used.
    void Update()
    {
        var touches = Touch.activeTouches;

        if (touches.Count == 0)
            return;

        // Two fingers: pinch to zoom.
        if (touches.Count >= 2)
        {
            usedTwoFingers = true;

            if (placedPC == null)
                return;

            Vector2 a = touches[0].screenPosition;
            Vector2 b = touches[1].screenPosition;
            float now = Vector2.Distance(a, b);
            float before = Vector2.Distance(
                a - touches[0].delta, b - touches[1].delta);

            if (before > 0f)
            {
                zoom = Mathf.Clamp(zoom * (now / before), 0.5f, 3f);
                placedPC.transform.localScale = startScale * zoom;
            }
            return;
        }

        Touch touch = touches[0];

        if (touch.phase == TouchPhase.Began)
            usedTwoFingers = false;

        if (usedTwoFingers)
            return;

        // One finger drag: rotate the PC.
        if (touch.phase == TouchPhase.Moved && placedPC != null)
        {
            placedPC.transform.Rotate(
                0f, -touch.delta.x * 0.3f, 0f, Space.World);
        }

        // Finger lifted without dragging: this is a tap.
        if (touch.phase == TouchPhase.Ended &&
            Vector2.Distance(touch.startScreenPosition,
                touch.screenPosition) < Screen.width * 0.03f)
        {
            Tap(touch.screenPosition);
        }
    }

    // Before placement a tap places the PC.
    // After placement it presses Reset or selects a part.
    void Tap(Vector2 position)
    {
        if (currentAnchor != null)
        {
            if (m_UI.IsOnReset(position))
                ResetPlacement();
            else
                SelectPart(position);
        }
        else
        {
            Place(position);
        }
    }

    // Casts a ray from the tap to a detected plane,
    // creates an anchor there and spawns the PC on it.
    void Place(Vector2 position)
    {
        // Check whether the tap hits a detected plane.
        if (!m_RaycastManager.Raycast(
            position,
            s_Hits,
            TrackableType.PlaneWithinPolygon))
        {
            Debug.Log("No detected plane at the tapped position.");
            m_UI.ShowMessage("No surface there. Scan a bit more.");
            return;
        }

        // Get the closest plane hit.
        var hit = s_Hits[0];

        // Get the detected plane.
        ARPlane plane = m_PlaneManager.GetPlane(hit.trackableId);

        if (plane == null)
        {
            Debug.LogWarning("Could not find the detected plane.");
            return;
        }

        // Create an anchor at the detected position.
        currentAnchor =
            m_ReferencePointManager.AttachAnchor(
                plane,
                hit.pose
            );

        if (currentAnchor == null)
        {
            Debug.LogWarning("Failed to create AR Anchor.");
            return;
        }

        // Instantiate the PC as a child of the anchor.
        placedPC = Instantiate(
            PC,
            currentAnchor.transform,
            false
        );

        // Set the PC's local position and rotation.
        placedPC.transform.localPosition = Vector3.zero;
        placedPC.transform.localRotation = Quaternion.identity;
        startScale = placedPC.transform.localScale;
        zoom = 1f;

        // Give every part a collider so it can be tapped.
        foreach (MeshFilter part in
            placedPC.GetComponentsInChildren<MeshFilter>())
        {
            if (part.GetComponent<Collider>() == null)
                part.gameObject.AddComponent<BoxCollider>();
        }

        m_UI.ShowMessage("Tap a part. Drag to rotate. Pinch to zoom.");
        m_UI.showReset = true;

        Debug.Log("PC successfully placed on detected plane!");
    }

    // Casts a ray from the camera through the tap
    // to find which PC part was touched.
    void SelectPart(Vector2 position)
    {
        Ray ray = Camera.main.ScreenPointToRay(position);
        Collider best = null;
        float bestSize = float.MaxValue;

        // Pick the smallest part under the finger,
        // so the case does not block the parts inside it.
        foreach (RaycastHit hit in Physics.RaycastAll(ray))
        {
            if (!hit.collider.transform.IsChildOf(placedPC.transform))
                continue;

            Vector3 s = hit.collider.bounds.size;
            float size = s.x * s.y * s.z;

            if (size < bestSize)
            {
                best = hit.collider;
                bestSize = size;
            }
        }

        if (best != null)
            m_UI.ShowPart(best.name);
    }

    // Removes the anchor and PC so it can be placed again.
    public void ResetPlacement()
    {
        if (currentAnchor != null)
            m_ReferencePointManager.TryRemoveAnchor(currentAnchor);

        currentAnchor = null;
        placedPC = null;
        m_UI.ShowMessage("Tap a surface to place the PC.");
        m_UI.showReset = false;
    }
}

// --- IGNORE ---