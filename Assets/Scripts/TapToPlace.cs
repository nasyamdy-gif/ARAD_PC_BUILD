using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem.EnhancedTouch;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

public class TapToPlace : MonoBehaviour
{
    [Header("PC Model")]
    public GameObject PC;

    [Header("AR Managers")]
    public ARRaycastManager m_RaycastManager;
    public ARAnchorManager m_ReferencePointManager;
    public ARPlaneManager m_PlaneManager;

    private ARAnchor currentAnchor;
    private GameObject placedPC;

    public void EnablePlaneDetection()
    {
        m_PlaneManager.enabled = true;
        m_PlaneManager.requestedDetectionMode =
        UnityEngine.XR.ARSubsystems.PlaneDetectionMode.Horizontal;

        Debug.Log("EnablePlaneDetection was called");
    }

    static List<ARRaycastHit> s_Hits =
        new List<ARRaycastHit>();

    void Awake()
    {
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
            m_PlaneManager == null)
        {
            Debug.LogError("One or more AR Managers are missing!");
            enabled = false;
            return;
        }

        // Enable horizontal plane detection.
        //m_PlaneManager.requestedDetectionMode =
            //PlaneDetectionMode.Horizontal;

        //m_PlaneManager.enabled = true;
        EnablePlaneDetection();
    }

    // Turn on touch support for the new Input System.
    void OnEnable()
    {
        EnhancedTouchSupport.Enable();
    }

    void OnDisable()
    {
        EnhancedTouchSupport.Disable();
    }

    // Check whether the user has tapped the screen.
    bool TryGetTouchPosition(out Vector2 touchPosition)
    {
        if (Touch.activeTouches.Count > 0 &&
            Touch.activeTouches[0].phase == TouchPhase.Began)
        {
            touchPosition = Touch.activeTouches[0].screenPosition;
            return true;
        }

        touchPosition = default;
        return false;
    }

    void Update()
    {
        // Do nothing if the user has not tapped.
        if (!TryGetTouchPosition(out Vector2 touchPosition))
            return;

        // Check whether the tap hits a detected plane.
        if (m_RaycastManager.Raycast(
            touchPosition,
            s_Hits,
            TrackableType.PlaneWithinPolygon))
        {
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
            ARAnchor newAnchor =
                m_ReferencePointManager.AttachAnchor(
                    plane,
                    hit.pose
                );

            if (newAnchor == null)
            {
                Debug.LogWarning("Failed to create AR Anchor.");
                return;
            }

            // Remove the previous placement, if one exists.
            if (currentAnchor != null)
            {
                m_ReferencePointManager.TryRemoveAnchor(currentAnchor);
            }

            // Store the new anchor.
            currentAnchor = newAnchor;

            // Check that the PC prefab is assigned.
            if (PC == null)
            {
                Debug.LogError("PC prefab has not been assigned!");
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

            Debug.Log("PC Local Position: " +
                placedPC.transform.localPosition);

            Debug.Log("PC Local Scale: " +
                placedPC.transform.localScale);

            Debug.Log("Anchor Position: " +
                currentAnchor.transform.position);

            Debug.Log("PC successfully placed on detected plane!");
        }
        else
        {
            Debug.Log("No detected plane at the tapped position.");
        }

        if (Touch.activeTouches.Count > 0 &&
            Touch.activeTouches[0].phase == TouchPhase.Began)
        {
            Debug.Log("Tap received. Planes found: " +
                m_PlaneManager.trackables.count);
        }
    }
}