using System.Collections.Generic;
using UnityEngine;

namespace Dangerios
{
    /// <summary>
    /// Sun, sky, ambient light and fog over a looping day. 0 = midnight, 0.25 = sunrise,
    /// 0.5 = noon, 0.75 = sunset. Registered lamps and window glow switch on at night.
    /// </summary>
    public class DayNightCycle : MonoBehaviour
    {
        public static DayNightCycle Instance { get; private set; }

        [SerializeField] float dayLengthSeconds = 600f;
        [SerializeField, Range(0f, 1f)] float startTime = 0.38f;
        [SerializeField] bool realtimeShadows = false;   // expensive on Quest

        public float TimeOfDay { get; private set; }
        public int Day { get; private set; } = 1;
        public bool IsNight { get; private set; }
        public event System.Action<bool> NightChanged;

        Light sun;
        Material sky;
        readonly List<Light> lamps = new();

        static readonly Color NightAmbient = new Color(0.05f, 0.07f, 0.14f);
        static readonly Color DayAmbient = new Color(0.62f, 0.68f, 0.78f);
        static readonly Color NightFog = new Color(0.03f, 0.04f, 0.08f);
        static readonly Color DayFog = new Color(0.80f, 0.87f, 0.95f);
        static readonly Color SunsetTint = new Color(0.95f, 0.55f, 0.35f);

        public string ClockString()
        {
            int minutes = Mathf.FloorToInt(TimeOfDay * 24f * 60f);
            return $"{minutes / 60:00}:{minutes % 60:00}";
        }

        void Awake()
        {
            Instance = this;
            TimeOfDay = startTime;

            var go = new GameObject("Sun");
            go.transform.SetParent(transform, false);
            sun = go.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.shadows = realtimeShadows ? LightShadows.Soft : LightShadows.None;
            RenderSettings.sun = sun;

            var skyShader = Shader.Find("Skybox/Procedural");
            if (skyShader != null)
            {
                sky = new Material(skyShader) { name = "Sky" };
                sky.SetFloat("_SunSize", 0.035f);
                sky.SetFloat("_AtmosphereThickness", 0.9f);
                sky.SetColor("_SkyTint", new Color(0.45f, 0.55f, 0.75f));
                RenderSettings.skybox = sky;
            }
            else Debug.LogWarning("Dangerios: Skybox/Procedural not found; add it to Always Included Shaders.");

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.005f;

            Apply(true);
        }

        void Update()
        {
            TimeOfDay += Time.deltaTime / dayLengthSeconds;
            if (TimeOfDay >= 1f) { TimeOfDay -= 1f; Day++; }
            Apply(false);
        }

        public void RegisterLamp(Light l)
        {
            lamps.Add(l);
            l.enabled = IsNight;
        }

        public void SkipToMorning()
        {
            if (TimeOfDay >= 0.27f) Day++;
            TimeOfDay = 0.27f;
            Apply(false);
        }

        void Apply(bool force)
        {
            float e = (TimeOfDay - 0.25f) * Mathf.PI * 2f;
            float height = Mathf.Sin(e);                       // sun elevation, -1..1
            sun.transform.rotation = Quaternion.Euler(e * Mathf.Rad2Deg, 160f, 0f);

            float daylight = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-0.1f, 0.35f, height));
            sun.intensity = 1.15f * daylight;
            sun.color = Color.Lerp(SunsetTint, new Color(1f, 0.96f, 0.88f), Mathf.InverseLerp(0f, 0.5f, height));

            RenderSettings.ambientLight = Color.Lerp(NightAmbient, DayAmbient, daylight);
            float twilight = 1f - Mathf.Abs(2f * daylight - 1f);
            RenderSettings.fogColor = Color.Lerp(Color.Lerp(NightFog, DayFog, daylight), SunsetTint, twilight * 0.3f);
            if (sky != null) sky.SetFloat("_Exposure", Mathf.Lerp(0.05f, 1.3f, daylight));

            bool night = height < 0.08f;
            if (night != IsNight || force)
            {
                IsNight = night;
                foreach (var l in lamps) l.enabled = night;
                Mats.SetGlassLit(night);
                NightChanged?.Invoke(night);
            }
        }
    }
}
