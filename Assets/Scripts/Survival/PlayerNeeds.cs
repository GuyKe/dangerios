using System.Collections;
using UnityEngine;

namespace Dangerios
{
    /// <summary>Hunger, thirst and energy (1 = full), a glance-down HUD, toasts and sleeping.</summary>
    public class PlayerNeeds : MonoBehaviour
    {
        public static PlayerNeeds Instance { get; private set; }

        [Range(0f, 1f)] public float hunger = 1f;
        [Range(0f, 1f)] public float thirst = 1f;
        [Range(0f, 1f)] public float energy = 1f;

        [SerializeField] float hungerSeconds = 1200f;   // full -> empty
        [SerializeField] float thirstSeconds = 800f;
        [SerializeField] float energySeconds = 1500f;

        Transform head;
        TextMesh hud, toastText;
        MeshRenderer hudRenderer;
        Renderer fade;
        float toastUntil;
        bool sleeping;

        void Awake() => Instance = this;

        void Update()
        {
            if (head == null) { TryBuildHud(); return; }

            if (!sleeping)
            {
                hunger = Mathf.Max(0f, hunger - Time.deltaTime / hungerSeconds);
                thirst = Mathf.Max(0f, thirst - Time.deltaTime / thirstSeconds);
                energy = Mathf.Max(0f, energy - Time.deltaTime / energySeconds);
                if (energy <= 0f)
                {
                    Toast("You collapse from exhaustion...");
                    StartCoroutine(SleepRoutine());
                }
            }

            // Show the stats only when looking down.
            bool lookingDown = Vector3.Dot(head.forward, Vector3.down) > 0.45f;
            hudRenderer.enabled = lookingDown;
            if (lookingDown) hud.text = BuildHudText();
            toastText.gameObject.SetActive(Time.time < toastUntil);
        }

        string BuildHudText()
        {
            var c = DayNightCycle.Instance;
            string clock = c != null ? $"Day {c.Day}  {c.ClockString()}" : "";
            return $"Food   {Bar(hunger)}\nWater  {Bar(thirst)}\nEnergy {Bar(energy)}\n{clock}";
        }

        static string Bar(float v)
        {
            int n = Mathf.RoundToInt(v * 10f);
            return "[" + new string('=', n) + new string('-', 10 - n) + "]";
        }

        public void Eat(float amount) { hunger = Mathf.Clamp01(hunger + amount); Toast("Tasty."); }
        public void Drink(float amount) { thirst = Mathf.Clamp01(thirst + amount); Toast("Refreshing."); }

        public void Toast(string message, float seconds = 3f)
        {
            if (toastText == null) return;
            toastText.text = message;
            toastUntil = Time.time + seconds;
        }

        public void TrySleep()
        {
            if (sleeping) return;
            var c = DayNightCycle.Instance;
            if (energy < 0.7f || (c != null && c.IsNight)) StartCoroutine(SleepRoutine());
            else Toast("You're not tired. Wait for night.");
        }

        IEnumerator SleepRoutine()
        {
            sleeping = true;
            yield return Fade(1f, 1.2f);
            DayNightCycle.Instance?.SkipToMorning();
            energy = 1f;
            hunger = Mathf.Max(0.1f, hunger - 0.15f);
            thirst = Mathf.Max(0.1f, thirst - 0.15f);
            yield return new WaitForSeconds(0.8f);
            yield return Fade(0f, 1.5f);
            sleeping = false;
            Toast("Good morning.");
        }

        IEnumerator Fade(float to, float seconds)
        {
            var mat = fade.material;
            Color c = mat.color;
            float from = c.a;
            fade.enabled = true;
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                c.a = Mathf.Lerp(from, to, t / seconds);
                mat.color = c;
                yield return null;
            }
            c.a = to;
            mat.color = c;
            fade.enabled = to > 0f;
        }

        void TryBuildHud()
        {
            var cam = Camera.main;
            if (cam == null) return;
            head = cam.transform;

            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            hud = MakeText("NeedsHud", font, new Vector3(0f, -0.38f, 0.6f), Quaternion.Euler(35f, 0f, 0f), TextAnchor.MiddleLeft);
            hudRenderer = hud.GetComponent<MeshRenderer>();
            hudRenderer.enabled = false;
            toastText = MakeText("Toast", font, new Vector3(0f, -0.12f, 0.9f), Quaternion.identity, TextAnchor.MiddleCenter);
            toastText.gameObject.SetActive(false);

            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = "ScreenFade";
            Destroy(quad.GetComponent<Collider>());
            quad.transform.SetParent(head, false);
            quad.transform.localPosition = new Vector3(0f, 0f, 0.25f);
            quad.transform.localScale = new Vector3(3f, 3f, 1f);
            fade = quad.GetComponent<Renderer>();
            fade.material = new Material(Shader.Find("Sprites/Default")) { color = new Color(0f, 0f, 0f, 0f) };
            fade.enabled = false;
        }

        TextMesh MakeText(string name, Font font, Vector3 localPos, Quaternion localRot, TextAnchor anchor)
        {
            var go = new GameObject(name);
            go.transform.SetParent(head, false);
            go.transform.SetLocalPositionAndRotation(localPos, localRot);
            var tm = go.AddComponent<TextMesh>();
            tm.font = font;
            tm.fontSize = 100;
            tm.characterSize = 0.0025f;   // tune in headset
            tm.anchor = anchor;
            tm.color = Color.white;
            go.GetComponent<MeshRenderer>().sharedMaterial = font.material;
            return tm;
        }
    }
}
