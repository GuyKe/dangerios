using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Haptics;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Dangerios
{
    /// <summary>Grab it and bring it to your mouth to eat or drink.</summary>
    [RequireComponent(typeof(XRGrabInteractable))]
    public class Consumable : MonoBehaviour
    {
        public enum Kind { Food, Water }

        public Kind kind;
        public float amount = 0.3f;
        public Pantry pantry;
        public int slot;

        XRGrabInteractable grab;
        Transform head;

        void Awake() => grab = GetComponent<XRGrabInteractable>();

        void Update()
        {
            if (transform.position.y < -20f)
            {
                pantry?.Respawn(slot, 1f);
                Destroy(gameObject);
                return;
            }

            if (!grab.isSelected) return;
            if (head == null) { head = Camera.main != null ? Camera.main.transform : null; if (head == null) return; }

            Vector3 mouth = head.position + Vector3.down * 0.12f + head.forward * 0.08f;
            if ((transform.position - mouth).sqrMagnitude > 0.22f * 0.22f) return;

            var needs = PlayerNeeds.Instance;
            if (needs != null)
            {
                if (kind == Kind.Food) needs.Eat(amount); else needs.Drink(amount);
            }
            (grab.firstInteractorSelecting as Component)?.GetComponentInParent<HapticImpulsePlayer>()?.SendHapticImpulse(0.4f, 0.15f);
            pantry?.Respawn(slot, 45f);
            Destroy(gameObject);
        }
    }
}
