using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.Management;

public class PlaneCheck : MonoBehaviour
{
    void Start()
    {
        // Print the status every 3 seconds.
        InvokeRepeating(nameof(Check), 1f, 3f);
    }

    void Check()
    {
        ARPlaneManager planes = GetComponent<ARPlaneManager>();

        var settings = XRGeneralSettings.Instance;
        var loader = settings != null && settings.Manager != null
            ? settings.Manager.activeLoader
            : null;

        Debug.Log("CHECK - loader: " + (loader != null ? loader.name : "NONE") +
            " | session: " + ARSession.state +
            " | manager enabled: " + (planes != null && planes.enabled) +
            " | running: " + (planes != null && planes.subsystem != null &&
                              planes.subsystem.running) +
            " | planes: " + (planes != null ? planes.trackables.count : 0));
    }
}