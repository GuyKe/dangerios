using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Dangerios
{
    /// <summary>Builders for furniture and interactive items, all generated from primitives.</summary>
    public static class Props
    {
        public static GameObject MakeBed(Transform parent, Vector3 localPos)
        {
            var go = new GameObject("Bed");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;

            var mb = new MultiBatch();
            mb[Mats.Wood].AddBox(new Vector3(0f, 0.2f, 0f), new Vector3(1.05f, 0.2f, 2.05f));
            mb[Mats.Wood].AddBox(new Vector3(0f, 0.5f, 1.0f), new Vector3(1.05f, 0.8f, 0.08f));
            mb[Mats.Fabric].AddBox(new Vector3(0f, 0.38f, -0.05f), new Vector3(0.95f, 0.16f, 1.85f));
            mb[Mats.Pillow].AddBox(new Vector3(0f, 0.5f, 0.72f), new Vector3(0.6f, 0.1f, 0.35f));
            mb[Mats.Blanket].AddBox(new Vector3(0f, 0.47f, -0.3f), new Vector3(0.97f, 0.06f, 1.2f));
            mb.Build(go.transform);

            var col = go.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.275f, 0f);
            col.size = new Vector3(1.05f, 0.55f, 2.05f);
            go.AddComponent<Bed>();
            return go;
        }

        public static GameObject MakePantry(Transform parent, Vector3 localPos)
        {
            var go = new GameObject("Pantry Table");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;

            var mb = new MultiBatch();
            var wood = Mats.Wood;
            mb[wood].AddBox(new Vector3(0f, 0.775f, 0f), new Vector3(1.3f, 0.05f, 0.6f));
            foreach (float x in new[] { -0.6f, 0.6f })
            foreach (float z in new[] { -0.25f, 0.25f })
                mb[wood].AddBox(new Vector3(x, 0.375f, z), new Vector3(0.06f, 0.75f, 0.06f));
            mb.Build(go.transform, new[] { wood });

            var pantry = go.AddComponent<Pantry>();
            pantry.Init(new[]
            {
                new Pantry.Slot { localPos = new Vector3(-0.45f, 0.9f, 0f), kind = Consumable.Kind.Food, variant = 0 },
                new Pantry.Slot { localPos = new Vector3(-0.15f, 0.9f, 0f), kind = Consumable.Kind.Food, variant = 1 },
                new Pantry.Slot { localPos = new Vector3(0.2f, 0.9f, 0f), kind = Consumable.Kind.Water, variant = 0 },
                new Pantry.Slot { localPos = new Vector3(0.45f, 0.9f, 0f), kind = Consumable.Kind.Water, variant = 0 },
            });
            return go;
        }

        public static GameObject CreateConsumable(Consumable.Kind kind, int variant, Vector3 worldPos, Pantry pantry, int slot)
        {
            GameObject go;
            if (kind == Consumable.Kind.Water)
            {
                go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                go.name = "Water Bottle";
                go.transform.localScale = new Vector3(0.07f, 0.07f, 0.07f);
                go.GetComponent<Renderer>().sharedMaterial = Mats.Water;
            }
            else if (variant == 0)
            {
                go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                go.name = "Apple";
                go.transform.localScale = Vector3.one * 0.08f;
                go.GetComponent<Renderer>().sharedMaterial = Mats.Apple;
            }
            else
            {
                go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.name = "Bread";
                go.transform.localScale = new Vector3(0.18f, 0.07f, 0.08f);
                go.GetComponent<Renderer>().sharedMaterial = Mats.Bread;
            }

            go.transform.position = worldPos;
            var rb = go.AddComponent<Rigidbody>();
            rb.mass = 0.2f;
            go.AddComponent<XRGrabInteractable>();
            var c = go.AddComponent<Consumable>();
            c.kind = kind;
            c.amount = kind == Consumable.Kind.Water ? 0.35f : (variant == 0 ? 0.2f : 0.35f);
            c.pantry = pantry;
            c.slot = slot;
            return go;
        }

        /// <summary>A workbench with a metal sheet to hammer and a hammer lying beside it.</summary>
        public static GameObject MakeWorkbench(Transform parent, Vector3 localPos)
        {
            var go = new GameObject("Workbench");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;

            var mb = new MultiBatch();
            var wood = Mats.Wood;
            mb[wood].AddBox(new Vector3(0f, 0.87f, 0f), new Vector3(0.8f, 0.06f, 1.8f));
            foreach (float x in new[] { -0.35f, 0.35f })
            foreach (float z in new[] { -0.8f, 0.8f })
                mb[wood].AddBox(new Vector3(x, 0.42f, z), new Vector3(0.08f, 0.84f, 0.08f));
            mb.Build(go.transform, new[] { wood });

            var sheet = new GameObject("Metal Sheet");
            sheet.transform.SetParent(go.transform, false);
            sheet.transform.localPosition = new Vector3(0f, 0.9f, -0.1f);
            sheet.AddComponent<MeshRenderer>().sharedMaterial = Mats.Metal;
            var dome = sheet.AddComponent<MetalDome>();
            dome.Completed += () => PlayerNeeds.Instance?.Toast("The helmet is finished!", 5f);

            MakeHammer(go.transform.TransformPoint(new Vector3(0f, 0.95f, 0.6f)));
            return go;
        }

        public static GameObject MakeHammer(Vector3 worldPos)
        {
            var go = new GameObject("Hammer");
            go.transform.SetPositionAndRotation(worldPos, Quaternion.identity);

            var mb = new MultiBatch();
            mb[Mats.Wood].AddBox(new Vector3(0f, 0f, 0f), new Vector3(0.035f, 0.035f, 0.34f));
            mb[Mats.Metal].AddBox(new Vector3(0f, 0f, 0.16f), new Vector3(0.16f, 0.06f, 0.07f));
            mb.Build(go.transform);

            var handle = new GameObject("Handle Collider");
            handle.transform.SetParent(go.transform, false);
            var hc = handle.AddComponent<BoxCollider>();
            hc.size = new Vector3(0.04f, 0.04f, 0.34f);

            var head = new GameObject("Head Collider");
            head.transform.SetParent(go.transform, false);
            var headCol = head.AddComponent<BoxCollider>();
            headCol.center = new Vector3(0f, 0f, 0.16f);
            headCol.size = new Vector3(0.16f, 0.06f, 0.07f);

            var attach = new GameObject("Attach");
            attach.transform.SetParent(go.transform, false);
            attach.transform.localPosition = new Vector3(0f, 0f, -0.1f);

            var rb = go.AddComponent<Rigidbody>();
            rb.mass = 1.2f;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

            var hammer = go.AddComponent<Hammer>();
            go.GetComponent<XRGrabInteractable>().attachTransform = attach.transform;

            var audio = go.AddComponent<AudioSource>();
            audio.spatialBlend = 1f;
            audio.playOnAwake = false;
            hammer.Configure(audio, new[] { MakeClang(520f), MakeClang(610f) });
            return go;
        }

        static AudioClip MakeClang(float freq)
        {
            const int rate = 44100;
            int n = (int)(rate * 0.5f);
            var data = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)rate;
                float env = Mathf.Exp(-t * 9f);
                float s = Mathf.Sin(2f * Mathf.PI * freq * t)
                        + 0.6f * Mathf.Sin(2f * Mathf.PI * freq * 2.76f * t)
                        + 0.4f * Mathf.Sin(2f * Mathf.PI * freq * 5.4f * t);
                data[i] = s * env * 0.25f;
            }
            var clip = AudioClip.Create("clang", n, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
