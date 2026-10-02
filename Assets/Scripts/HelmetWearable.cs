using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Dangerios
{
    /// <summary>
    /// The finished helmet. Becomes grabbable once the dome is complete; if you bring it
    /// near your head (the camera) and release it, it snaps on.
    /// </summary>
    [RequireComponent(typeof(XRGrabInteractable))]
    public class HelmetWearable : MonoBehaviour
    {
        [SerializeField] MetalDome dome;
        [SerializeField] Transform head;              // main camera
        [SerializeField] float wearDistance = 0.25f;
        [SerializeField] Vector3 wornOffset = new Vector3(0f, 0.08f, 0f);

        XRGrabInteractable grab;
        bool worn;

        void Awake()
        {
            grab = GetComponent<XRGrabInteractable>();
            grab.enabled = false;                     // can't pick up until finished
            if (dome != null) dome.Completed += () => grab.enabled = true;
            grab.selectExited.AddListener(OnReleased);
        }

        void OnReleased(UnityEngine.XR.Interaction.Toolkit.SelectExitEventArgs _)
        {
            if (head == null) return;
            if (Vector3.Distance(transform.position, head.position) > wearDistance) return;
            worn = true;
            grab.enabled = false;
            var rb = GetComponent<Rigidbody>();
            if (rb != null) rb.isKinematic = true;
        }

        void LateUpdate()
        {
            if (!worn) return;
            transform.SetPositionAndRotation(
                head.TransformPoint(wornOffset),
                Quaternion.Euler(0f, head.eulerAngles.y, 0f));
        }
    }
}
