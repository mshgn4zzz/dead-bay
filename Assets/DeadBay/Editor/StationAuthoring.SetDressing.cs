using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace DeadBay.Editor
{
    public partial class StationAuthoring
    {
        private const string DressingFolderName = "Set Dressing";
        private const string DressingFolder = Root + "/Art/" + DressingFolderName;
        private const float BaffleInnerFace = 3.835f;
        private const float ConduitHeight = 2.45f;
        private const float TrayHeight = 4.34f;
        private const float TrayHalfWidth = 0.26f;

        private void BuildServiceDressing(Transform hall, int hallIndex)
        {
            string hallName = "Hall " + (hallIndex + 1);
            Transform near = Group("Dressed gallery / Near", hall, Vector3.zero);
            BuildBaffleDressing(near, 11.4f, 12.7f, hallIndex == 0);
            BuildCableTray(near, hallIndex, 6.05f, 10.1f);
            BakeStationDecoration(near, hallName + " Near", ShadowCastingMode.Off);

            Transform far = Group("Dressed gallery / Far", hall, Vector3.zero);
            BuildBaffleDressing(far, 23.8f, 9.0f, false);
            BuildCableTray(far, hallIndex, 24.7f, 28.7f);
            BakeStationDecoration(far, hallName + " Far", ShadowCastingMode.Off);
        }

        private void BuildBaffleDressing(Transform root, float center, float length, bool isDry)
        {
            float start = center - length * 0.5f + 0.52f;
            float end = center + length * 0.5f - 0.56f;
            for (int side = -1; side <= 1; side += 2)
            {
                float cableX = side * (BaffleInnerFace - 0.09f);
                Vector3 feed = new Vector3(cableX, ConduitHeight, start);
                Vector3 outlet = new Vector3(cableX, ConduitHeight, end);
                Pipe("Wall service conduit", root, feed, outlet, 0.046f, _rust);
                Pipe("Insulated return", root, feed + Vector3.up * 0.145f, outlet + Vector3.up * 0.145f,
                    0.026f, _cable);

                for (float z = start + 0.24f; z < end; z += 2.64f)
                {
                    Vector3 grip = new Vector3(cableX, ConduitHeight + 0.02f, z);
                    Box("Conduit clamp", root, grip, new Vector3(0.23f, 0.17f, 0.13f), _steel);
                }

                float branch = start + (end - start) * (0.32f + side * 0.05f);
                BuildBafflePanel(root, side, branch, isDry);
            }
        }

        private void BuildBafflePanel(Transform root, int side, float z, bool isDry)
        {
            float face = side * (BaffleInnerFace - 0.065f);
            float front = face - side * 0.094f;
            Vector3 cableEnd = new Vector3(face, 1.53f, z);
            Pipe("Meter conduit drop", root, cableEnd, new Vector3(face, ConduitHeight, z), 0.035f, _rust);
            Box("Flanged junction box", root, new Vector3(face, 1.3f, z),
                new Vector3(0.20f, 0.57f, 0.84f), _steel);
            Box("Sealed inspection cover", root, new Vector3(front, 1.31f, z),
                new Vector3(0.095f, 0.46f, 0.72f), _paint);
            for (int row = -1; row <= 1; row++)
            {
                Box("Cooling louvre", root, new Vector3(front - side * 0.052f, 1.27f + 0.085f * row, z - 0.09f),
                    new Vector3(0.035f, 0.034f, 0.43f), _cable);
            }

            Box("Identification inset", root, new Vector3(front - side * 0.052f, 1.44f, z + 0.16f),
                new Vector3(0.025f, 0.047f, 0.23f), _danger);
            if (isDry)
            {
                return;
            }

            float gaugeZ = z + 1.07f;
            Box("Water gauge plate", root, new Vector3(face, 0.72f, gaugeZ),
                new Vector3(0.16f, 1.24f, 0.23f), _steel);
            for (int notch = 0; notch < 5; notch++)
            {
                Box("Water gauge mark", root, new Vector3(front, 0.25f + notch * 0.235f, gaugeZ),
                    new Vector3(0.027f, 0.051f, 0.18f), _danger);
            }
        }

        private void BuildCableTray(Transform root, int hallIndex, float start, float end)
        {
            float x = 1.92f - (hallIndex % 2) * 3.84f;
            float center = 0.5f * (start + end);
            float length = end - start;
            for (int side = -1; side <= 1; side += 2)
            {
                float rail = x + side * TrayHalfWidth;
                Box("Cable tray side rail", root, new Vector3(rail, TrayHeight, center),
                    new Vector3(0.078f, 0.13f, length), _steel);
                Pipe("Ceiling feed cable", root,
                    new Vector3(rail - side * 0.12f, TrayHeight + 0.06f, start - 0.17f),
                    new Vector3(rail - side * 0.12f, TrayHeight + 0.06f, end + 0.17f), 0.048f, _cable);
            }

            for (float z = start + 0.26f; z < end; z += 0.67f)
            {
                Box("Cable tray rung", root, new Vector3(x, TrayHeight - 0.037f, z),
                    new Vector3(0.60f, 0.072f, 0.085f), _steel);
            }

            for (int side = -1; side <= 1; side += 2)
            {
                float hanger = center + side * (length * 0.5f - 0.46f);
                Box("Cable tray cross bracket", root, new Vector3(x, TrayHeight - 0.07f, hanger),
                    new Vector3(0.89f, 0.092f, 0.18f), _paint);
                for (int rod = -1; rod <= 1; rod += 2)
                {
                    float rail = x + 0.35f * rod;
                    Pipe("Galvanized hanger rod", root, new Vector3(rail, TrayHeight - 0.09f, hanger),
                        new Vector3(rail, RoofHeight - 0.10f, hanger), 0.027f, _steel);
                }
            }
        }

        private static void BakeStationDecoration(Transform root, string assetPrefix,
            ShadowCastingMode shadows = ShadowCastingMode.On)
        {
            if (AssetDatabase.IsValidFolder(DressingFolder) == false)
            {
                AssetDatabase.CreateFolder(Root + "/Art", DressingFolderName);
            }

            Dictionary<Material, List<MeshFilter>> byMaterial = new();
            foreach (MeshFilter filter in root.GetComponentsInChildren<MeshFilter>())
            {
                if (filter.TryGetComponent<Collider>(out _) ||
                    filter.TryGetComponent(out MeshRenderer renderer) == false || renderer.enabled == false)
                {
                    continue;
                }

                Material material = renderer.sharedMaterial;
                if (byMaterial.TryGetValue(material, out List<MeshFilter> filters) == false)
                {
                    filters = new List<MeshFilter>();
                    byMaterial.Add(material, filters);
                }

                filters.Add(filter);
            }

            foreach (KeyValuePair<Material, List<MeshFilter>> group in byMaterial)
            {
                if (group.Value.Count > 1)
                {
                    BakeDecorationMaterial(root, group.Key, group.Value, assetPrefix, shadows);
                }
            }
        }

        private static void BakeDecorationMaterial(Transform root, Material material, List<MeshFilter> pieces,
            string assetPrefix, ShadowCastingMode shadows)
        {
            CombineInstance[] geometry = new CombineInstance[pieces.Count];
            Matrix4x4 toLocal = root.worldToLocalMatrix;
            for (int index = 0; index < pieces.Count; index++)
            {
                MeshFilter filter = pieces[index];
                geometry[index].mesh = filter.sharedMesh;
                geometry[index].transform = toLocal * filter.transform.localToWorldMatrix;
            }

            string swatch = Path.GetFileNameWithoutExtension(AssetDatabase.GetAssetPath(material));
            string assetName = assetPrefix + " - " + swatch;
            Mesh combined = new Mesh { name = assetName };
            combined.CombineMeshes(geometry);
            string path = DressingFolder + "/" + assetName + ".asset";
            Mesh saved = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (saved == null)
            {
                saved = combined;
                AssetDatabase.CreateAsset(saved, path);
            }
            else
            {
                EditorUtility.CopySerialized(combined, saved);
                EditorUtility.SetDirty(saved);
                Object.DestroyImmediate(combined);
            }

            Transform batch = Group(swatch, root, Vector3.zero);
            batch.gameObject.AddComponent<MeshFilter>().sharedMesh = saved;
            MeshRenderer renderer = batch.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = shadows;
            foreach (MeshFilter piece in pieces)
            {
                Object.DestroyImmediate(piece.gameObject);
            }
        }
    }
}
