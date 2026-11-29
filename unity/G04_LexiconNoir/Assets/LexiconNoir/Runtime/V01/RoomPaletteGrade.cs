using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace LexiconNoir.V01
{
    // A presentation-only palette shared by the painting and its moving pieces.
    // Binding happens when a room is built/enabled, never by scanning each frame.
    [DisallowMultipleComponent]
    public sealed class RoomPaletteGrade : MonoBehaviour
    {
        const string ShaderResource = "RoomPalette/CoolRoom";
        readonly List<Graphic> graphics = new List<Graphic>();
        readonly List<Binding> bindings = new List<Binding>();
        Material gradeMaterial;

        struct Binding
        {
            public Graphic graphic;
            public Material original;
        }

        public static void Apply(RectTransform world)
        {
            if (!world) return;
            var grade = world.GetComponent<RoomPaletteGrade>();
            if (!grade)
            {
                // OnEnable performs the initial bind when this room is visible.
                world.gameObject.AddComponent<RoomPaletteGrade>();
                return;
            }
            if (grade.isActiveAndEnabled) grade.Refresh();
        }

        void OnEnable() => Refresh();
        void OnDisable() => Release();
        void OnDestroy() => Release();

        void Refresh()
        {
            if (!gradeMaterial)
            {
                var shader = Resources.Load<Shader>(ShaderResource);
                if (!shader)
                {
                    Debug.LogError("Oda renk shader'ı bulunamadı: " + ShaderResource, this);
                    return;
                }
                gradeMaterial = new Material(shader)
                {
                    name = "Lexicon Noir — Cool room palette",
                    hideFlags = HideFlags.HideAndDontSave
                };
            }

            for (int i = bindings.Count - 1; i >= 0; i--)
                if (!bindings[i].graphic) bindings.RemoveAt(i);

            GetComponentsInChildren(true, graphics);
            foreach (var graphic in graphics)
            {
                // UV semantics and world labels keep their original colours.
                // The floating HUD is outside this room subtree entirely.
                if (graphic is Text || graphic is ForensicTraceGraphic ||
                    graphic is EvidenceUvContour || graphic is SceneLightGraphic ||
                    graphic.name == "Forensic purple light") continue;

                var material = graphic.material;
                if (material == gradeMaterial) continue;
                // Do not take ownership of an unrelated custom shader.
                if (material && material.shader != graphic.defaultMaterial.shader) continue;

                bool known = false;
                for (int i = 0; i < bindings.Count; i++)
                    if (bindings[i].graphic == graphic) { known = true; break; }
                if (!known) bindings.Add(new Binding { graphic = graphic, original = material });
                graphic.material = gradeMaterial;
            }
            graphics.Clear();
        }

        void Release()
        {
            foreach (var binding in bindings)
                if (binding.graphic && binding.graphic.material == gradeMaterial)
                    binding.graphic.material = binding.original;
            bindings.Clear();
            graphics.Clear();
            if (!gradeMaterial) return;
            if (Application.isPlaying) Destroy(gradeMaterial);
            else DestroyImmediate(gradeMaterial);
            gradeMaterial = null;
        }
    }
}
