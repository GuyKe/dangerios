using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Haptics;

namespace Dangerios
{
    /// <summary>
    /// Put on the hammer (Rigidbody + XRGrabInteractable) with a collider on the head.
    /// Detects hits on MetalDome, plays a clang and buzzes the controller.
    /// </summary>
    [RequireComponent(typeof(Rigidbody), typeof(XRGrabInteractable))]
    public class Hammer : MonoBehaviour
    {
        [SerializeField] AudioSource audioSource;
        [SerializeField] AudioClip[] clangs;
        [SerializeField] float minHitSpeed = 0.8f;
        [SerializeField] float hitCooldown = 0.1f;

        XRGrabInteractable grab;
        float lastHitTime;

        void Awake() => grab = GetComponent<XRGrabInteractable>();

        /// <summary>For code-built hammers (see Props.Hammer).</summary>
        public void Configure(AudioSource source, AudioClip[] clips)
        {
            audioSource = source;
            clangs = clips;
        }

        void OnCollisionEnter(Collision c)
        {
            if (Time.time - lastHitTime < hitCooldown) return;
            float speed = c.relativeVelocity.magnitude;
            if (speed < minHitSpeed) return;

            var dome = c.collider.GetComponent<MetalDome>();
            if (dome == null) return;

            lastHitTime = Time.time;
            dome.Hit(c.GetContact(0).point, speed);

            if (audioSource != null && clangs != null && clangs.Length > 0)
            {
                audioSource.pitch = Random.Range(0.92f, 1.08f);
                audioSource.PlayOneShot(clangs[Random.Range(0, clangs.Length)], Mathf.Clamp01(speed / 4f));
            }

            if (grab.isSelected)
                (grab.firstInteractorSelecting as Component)?.GetComponentInParent<HapticImpulsePlayer>()
                    ?.SendHapticImpulse(Mathf.Clamp01(speed / 4f), 0.08f);
        }
    }
}
