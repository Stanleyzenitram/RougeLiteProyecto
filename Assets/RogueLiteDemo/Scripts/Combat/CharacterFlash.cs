using System.Collections.Generic;
using UnityEngine;

namespace RogueLiteDemo
{
    /// <summary>
    /// Tints every MeshRenderer under a character to make hits readable without
    /// swapping materials or creating per-instance copies.
    /// </summary>
    public class CharacterFlash : MonoBehaviour
    {
        private class Entry
        {
            public MeshRenderer Renderer;
            public MaterialPropertyBlock Block;
            public Color BaseColor;
            public Color BaseEmission;
            public bool HasBaseColor;
            public bool HasColor;
            public bool HasEmission;
        }

        private readonly List<Entry> entries = new List<Entry>();
        private float flash;
        private Color flashColor = Color.white;
        private bool applied;

        public void Capture()
        {
            entries.Clear();

            foreach (MeshRenderer renderer in GetComponentsInChildren<MeshRenderer>(true))
            {
                Material material = renderer.sharedMaterial;
                if (material == null)
                    continue;

                Entry entry = new Entry
                {
                    Renderer = renderer,
                    Block = new MaterialPropertyBlock(),
                    HasBaseColor = material.HasProperty("_BaseColor"),
                    HasColor = material.HasProperty("_Color"),
                    HasEmission = material.HasProperty("_EmissionColor")
                };

                if (entry.HasBaseColor)
                    entry.BaseColor = material.GetColor("_BaseColor");
                else if (entry.HasColor)
                    entry.BaseColor = material.GetColor("_Color");

                if (entry.HasEmission)
                    entry.BaseEmission = material.GetColor("_EmissionColor");

                entries.Add(entry);
            }
        }

        public void Flash(float strength, Color color)
        {
            flash = Mathf.Max(flash, Mathf.Clamp01(strength));
            flashColor = color;
            Apply();
        }

        public void ResetFlash()
        {
            flash = 0f;
            Clear();
        }

        private void Update()
        {
            if (flash <= 0f)
            {
                if (applied)
                    Clear();
                return;
            }

            flash = Mathf.MoveTowards(flash, 0f, Time.deltaTime * 4.5f);
            Apply();
        }

        private void Apply()
        {
            applied = flash > 0.001f;

            for (int i = 0; i < entries.Count; i++)
            {
                Entry entry = entries[i];
                if (entry.Renderer == null)
                    continue;

                entry.Block.Clear();

                if (entry.HasBaseColor)
                    entry.Block.SetColor("_BaseColor", Color.Lerp(entry.BaseColor, flashColor, flash * 0.85f));
                if (entry.HasColor)
                    entry.Block.SetColor("_Color", Color.Lerp(entry.BaseColor, flashColor, flash * 0.85f));
                if (entry.HasEmission)
                    entry.Block.SetColor("_EmissionColor", entry.BaseEmission + flashColor * (flash * 4f));

                entry.Renderer.SetPropertyBlock(entry.Block);
            }
        }

        private void Clear()
        {
            applied = false;
            for (int i = 0; i < entries.Count; i++)
            {
                if (entries[i].Renderer != null)
                    entries[i].Renderer.SetPropertyBlock(null);
            }
        }
    }
}
