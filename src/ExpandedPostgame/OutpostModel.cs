using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using Eremite.Buildings;
using Eremite.Model;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.VFX;
using Object = UnityEngine.Object;

namespace Reman.ExpandedPostgame
{
    internal static class OutpostModel
    {
        internal const string VisualName = "Citadel Outpost Original Model";
        private static readonly string Folder = Path.Combine(Path.GetDirectoryName(typeof(Plugin).Assembly.Location), "assets", "outpost");
        private static Mesh mesh;
        private static Material material;
        private static Sprite icon;
        private static VisualEffect fireTemplate;

        internal static bool Install(InstitutionModel model)
        {
            GameObject visual = null;
            Transform academy = null, legacy = null;
            bool academyActive = false, legacyActive = false;
            try
            {
                var content = model.prefab.transform.Find("ToRotate/Content");
                academy = content == null ? null : content.Find("Bat Academy");
                if (academy == null) throw new InvalidOperationException("Academy visual root was not found.");
                legacy = content.Find("Explorers Lodge");
                academyActive = academy.gameObject.activeSelf;
                legacyActive = legacy != null && legacy.gameObject.activeSelf;
                var source = academy.GetComponentsInChildren<MeshRenderer>(true)
                    .OrderByDescending(r => r.GetComponent<MeshFilter>()?.sharedMesh?.vertexCount ?? 0).First();
                mesh = mesh ?? ReadMesh(Path.Combine(Folder, "citadel.mesh.gz"));
                if (material == null)
                {
                    var atlas = ReadTexture("citadel-atlas.png", true);
                    material = new Material(source.sharedMaterial) { name = "Citadel Outpost Painted Atlas" };
                    foreach (var property in new[] { "_BaseMap", "_MainTex" })
                        if (material.HasProperty(property))
                        {
                            material.SetTexture(property, atlas);
                            material.SetTextureScale(property, Vector2.one);
                            material.SetTextureOffset(property, Vector2.zero);
                        }
                    foreach (var property in new[] { "_BaseColor", "_Color" })
                        if (material.HasProperty(property)) material.SetColor(property, Color.white);
                    foreach (var property in new[] { "_BumpMap", "_EmissionMap", "_SpecGlossMap" })
                        if (material.HasProperty(property)) material.SetTexture(property, null);
                    material.DisableKeyword("_NORMALMAP");
                    material.DisableKeyword("_EMISSION");
                    if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", .12f);
                }
                visual = new GameObject(VisualName);
                visual.layer = source.gameObject.layer;
                visual.transform.SetParent(content, false);
                // Solid square foundation, without the Academy's missing front corners.
                model.size = new Vector2Int(4, 4);
                model.footprintMap = new FootprintMap { width = 4, height = 4, fields = Enumerable.Repeat(FieldType.Sand, 16).ToArray() };
                model.traversable = false;
                float scale = Mathf.Min(model.size.x / 4.2171f, model.size.y / 3.9707f) * .99f;
                visual.transform.localScale = Vector3.one * scale;
                visual.transform.localPosition = new Vector3(model.size.x * .5f, 0, model.size.y * .5f + .15f);
                visual.AddComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = visual.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = source.shadowCastingMode;
                renderer.receiveShadows = source.receiveShadows;
                // Native blight anchors, entrance, scaffolding, UI and collider remain intact.
                academy.gameObject.SetActive(false);
                if (legacy != null) legacy.gameObject.SetActive(false);
                var sync = model.prefab.gameObject.AddComponent<OutpostBrazier>();
                sync.VisualRoot = visual.transform;
                try { model.icon = ReadIcon(); }
                catch (Exception ex) { Plugin.Instance.Log("Outpost icon fallback: " + ex.Message); }
                Plugin.Instance.Log("Citadel Outpost original mesh: " + mesh.GetIndexCount(0) / 3 + " triangles, one atlas; shader " + material.shader.name + ".");
                return true;
            }
            catch (Exception ex)
            {
                if (visual != null) Object.DestroyImmediate(visual);
                if (academy != null) academy.gameObject.SetActive(academyActive);
                if (legacy != null) legacy.gameObject.SetActive(legacyActive);
                Plugin.Instance.Error(ex);
                Plugin.Instance.Log("Custom Outpost assets could not load; retaining the Academy fallback.");
                return false;
            }
        }

        private static Texture2D ReadTexture(string name, bool mipmaps)
        {
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, mipmaps) { name = name, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, anisoLevel = 4 };
            if (!ImageConversion.LoadImage(texture, File.ReadAllBytes(Path.Combine(Folder, name)), false))
            { Object.Destroy(texture); throw new InvalidDataException("Invalid texture: " + name); }
            if (mipmaps) texture.Compress(false);
            texture.Apply(false, true);
            return texture;
        }

        private static Sprite ReadIcon()
        {
            if (icon != null) return icon;
            var texture = ReadTexture("citadel-icon.png", false);
            return icon = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(.5f, .5f), 100);
        }

        private static Mesh ReadMesh(string path)
        {
            using (var file = File.OpenRead(path))
            using (var zip = new GZipStream(file, CompressionMode.Decompress))
            using (var reader = new BinaryReader(zip))
            {
                if (reader.ReadUInt32() != 0x314D5045) throw new InvalidDataException("Unknown Outpost mesh format.");
                int count = reader.ReadInt32(), indexCount = reader.ReadInt32();
                if (count < 3 || count > 200000 || indexCount < 3 || indexCount > 600000 || indexCount % 3 != 0)
                    throw new InvalidDataException("Invalid Outpost mesh counts.");
                var positions = new Vector3[count]; var normals = new Vector3[count]; var uv = new Vector2[count];
                for (int i = 0; i < count; i++)
                {
                    positions[i] = new Vector3(ReadFloat(reader), ReadFloat(reader), ReadFloat(reader));
                    normals[i] = new Vector3(ReadFloat(reader), ReadFloat(reader), ReadFloat(reader));
                    uv[i] = new Vector2(ReadFloat(reader), ReadFloat(reader));
                }
                var indices = new int[indexCount];
                for (int i = 0; i < indexCount; i++)
                {
                    indices[i] = reader.ReadInt32();
                    if (indices[i] < 0 || indices[i] >= count) throw new InvalidDataException("Outpost mesh index out of bounds.");
                }
                if (reader.BaseStream.ReadByte() != -1) throw new InvalidDataException("Trailing Outpost mesh data.");
                var result = new Mesh { name = "Citadel Outpost (original)", indexFormat = count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
                result.vertices = positions; result.normals = normals; result.uv = uv; result.triangles = indices;
                result.RecalculateBounds(); result.RecalculateTangents(); result.UploadMeshData(true);
                return result;
            }
        }

        private static float ReadFloat(BinaryReader reader)
        {
            float value = reader.ReadSingle();
            if (float.IsNaN(value) || float.IsInfinity(value)) throw new InvalidDataException("Nonfinite mesh coordinate.");
            return value;
        }

        internal static VisualEffect CreateFire(Transform parent)
        {
            if (fireTemplate == null)
                fireTemplate = Resources.FindObjectsOfTypeAll<VisualEffect>()
                    .Where(v => v.visualEffectAsset != null && v.visualEffectAsset.name == "Fire_Hearth" && !v.name.StartsWith("Citadel Brazier"))
                    .OrderBy(v => Quaternion.Angle(v.transform.localRotation, Quaternion.identity)).FirstOrDefault();
            if (fireTemplate == null) return null;
            // Clone the native renderer, materials, event configuration and rendering layer.
            // Adding only a VisualEffect component does not preserve that serialized setup.
            var go = Object.Instantiate(fireTemplate.gameObject, parent, false);
            go.name = "Citadel Brazier | Orange and Green Fire";
            go.SetActive(false);
            foreach (var behaviour in go.GetComponents<MonoBehaviour>()) Object.Destroy(behaviour);
            go.transform.localPosition = new Vector3(1.12f, .795f, -1.32f);
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one * .24f;
            var effect = go.GetComponent<VisualEffect>();
            effect.enabled = true;
            effect.pause = false;
            effect.playRate = 1;
            foreach (var renderer in go.GetComponentsInChildren<Renderer>(true)) renderer.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] {
                new GradientColorKey(new Color(3.2f, .9f, .06f), 0),
                new GradientColorKey(new Color(2f, .48f, .025f), .28f),
                new GradientColorKey(new Color(.48f, 1.25f, .12f), .62f),
                new GradientColorKey(new Color(.04f, .28f, .085f), 1)
            }, new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, .12f), new GradientAlphaKey(.8f, .65f), new GradientAlphaKey(0, 1) });
            if (effect.HasGradient("Color")) effect.SetGradient("Color", gradient);
            if (effect.HasFloat("Second Color")) effect.SetFloat("Second Color", 0);
            if (effect.HasVector2("Circle Smoke Size")) effect.SetVector2("Circle Smoke Size", new Vector2(.4f, .4f));
            Plugin.Instance.Log("Citadel brazier: native hearth fire; orange/green gradient supported=" + effect.HasGradient("Color") + ".");
            return effect;
        }
    }

    // Poll at the same cadence as native buildings; also handles placement, reload, sleeping and removal.
    internal sealed class OutpostBrazier : MonoBehaviour
    {
        public Transform VisualRoot;
        private Institution building;
        private VisualEffect fire;
        private float nextCheck;
        private void Awake() { building = GetComponent<Institution>(); }
        private void Update()
        {
            if (Time.unscaledTime < nextCheck) return;
            nextCheck = Time.unscaledTime + .5f;
            bool burning = building != null && building.BuildingState != null && building.IsFinished() && !building.IsRemoved.Value && !building.IsSleeping.Value;
            if (burning && fire == null && VisualRoot != null) fire = OutpostModel.CreateFire(VisualRoot);
            if (fire != null && fire.gameObject.activeSelf != burning)
            {
                fire.gameObject.SetActive(burning);
                if (burning) { fire.Reinit(); fire.Play(); }
                else fire.Stop();
            }
        }
    }
}
