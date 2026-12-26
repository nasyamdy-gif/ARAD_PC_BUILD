
using UnityEngine;
using UnityEngine.XR.ARFoundation;

public class PlaneDetectionManager : MonoBehaviour
{
    [SerializeField]
    private ARPlaneManager planeManager;

    

    public void EnablePlaneDetection()
    {
        planeManager.enabled = true;
        planeManager.requestedDetectionMode =
            UnityEngine.XR.ARSubsystems.PlaneDetectionMode.Horizontal;
    }

   

    
}
