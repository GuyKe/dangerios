using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Dangerios
{
    /// <summary>Select the bed (ray or grab button) to sleep until morning.</summary>
    [RequireComponent(typeof(XRSimpleInteractable))]
    public class Bed : MonoBehaviour
    {
        void Awake()
        {
            GetComponent<XRSimpleInteractable>().selectEntered.AddListener(_ => PlayerNeeds.Instance?.TrySleep());
        }
    }
}
