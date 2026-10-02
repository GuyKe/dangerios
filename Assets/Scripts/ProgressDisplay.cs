using UnityEngine;
using UnityEngine.UI;

namespace Dangerios
{
    /// <summary>World-space progress bar showing how close the dome is to done.</summary>
    public class ProgressDisplay : MonoBehaviour
    {
        [SerializeField] MetalDome dome;
        [SerializeField] Image fill;   // Image with Type = Filled

        void OnEnable()  { if (dome) dome.ProgressChanged += OnChanged; }
        void OnDisable() { if (dome) dome.ProgressChanged -= OnChanged; }
        void OnChanged(float p) { if (fill) fill.fillAmount = p; }
    }
}
