using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Dangerios
{
    /// <summary>A table that keeps its food and water stocked; eaten items come back after a while.</summary>
    public class Pantry : MonoBehaviour
    {
        public struct Slot
        {
            public Vector3 localPos;
            public Consumable.Kind kind;
            public int variant;
        }

        readonly List<Slot> slots = new();

        public void Init(IEnumerable<Slot> s)
        {
            slots.AddRange(s);
            for (int i = 0; i < slots.Count; i++) Spawn(i);
        }

        public void Respawn(int index, float delay) => StartCoroutine(RespawnRoutine(index, delay));

        IEnumerator RespawnRoutine(int index, float delay)
        {
            yield return new WaitForSeconds(delay);
            Spawn(index);
        }

        void Spawn(int index)
        {
            var s = slots[index];
            Props.CreateConsumable(s.kind, s.variant, transform.TransformPoint(s.localPos), this, index);
        }
    }
}
