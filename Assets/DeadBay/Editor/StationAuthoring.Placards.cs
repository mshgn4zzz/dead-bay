using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace DeadBay.Editor
{
    public partial class StationAuthoring
    {
        private const string BadgeFolder = Root + "/Art/Hud";
        private const string AtlasPath = BadgeFolder + "/Resources/DeadBayHud/BadgeSheet.png";
        private const string CoverPath = BadgeFolder + "/Resources/DeadBayHud/Cover.png";

        private Sprite _hazardStripe;
        private Sprite _stationSeal;
        private Material _placardMaterial;

        private void PreparePlacards()
        {
            ConfigureIllustration(CoverPath, false);
            ConfigureIllustration(AtlasPath, true);
            Texture2D atlas = AssetDatabase.LoadAssetAtPath<Texture2D>(AtlasPath);
            _hazardStripe = ReadPlacard(atlas, "Sill Warning", Rect.MinMaxRect(0.005f, 0.215f, 0.497f, 0.352f));
            _stationSeal = ReadPlacard(atlas, "Pump Inspection Seal", Rect.MinMaxRect(0.546f, 0.096f, 0.950f, 0.489f));
            _placardMaterial = UpdateMaterial("Baked Enamel Placards", "Dead Bay/Station Placard");
        }

        private void BuildHallPlacards(Transform hall, int index, float entryHalfWidth)
        {
            float x = entryHalfWidth + 0.63f;
            AddPlacard(hall, _stationSeal, "Punched inspection seal", new Vector3(x, 2.48f, -0.117f), 0.57f);
            AddPlacard(hall, _hazardStripe, "Enamel hazard stripe", new Vector3(-x, 1.25f, -0.117f), 1.05f);
            AddPlacard(hall, _hazardStripe, "Service hatch edge", new Vector3(3.82f, 1.40f, 23.8f - index * 0.35f),
                0.89f).localRotation = Quaternion.Euler(0f, 90f, 0f);
        }

        private Transform AddPlacard(Transform parent, Sprite sprite, string label, Vector3 position, float width)
        {
            Transform surface = Group(label, parent, position);
            surface.localScale = Vector3.one * (width / sprite.bounds.size.x);
            SpriteRenderer renderer = surface.gameObject.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sharedMaterial = _placardMaterial;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            GameObjectUtility.SetStaticEditorFlags(surface.gameObject, StaticEditorFlags.OccludeeStatic);
            return surface;
        }

        private static Sprite ReadPlacard(Texture2D atlas, string name, Rect region)
        {
            string path = BadgeFolder + "/" + name + ".asset";
            Sprite saved = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (saved != null)
            {
                return saved;
            }

            Rect pixels = new Rect(region.x * atlas.width, region.y * atlas.height,
                region.width * atlas.width, region.height * atlas.height);
            Sprite sprite = Sprite.Create(atlas, pixels, Vector2.one * 0.5f, 100f, 0, SpriteMeshType.FullRect);
            sprite.name = name;
            AssetDatabase.CreateAsset(sprite, path);
            return sprite;
        }

        private static void ConfigureIllustration(string path, bool isAtlas)
        {
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
            {
                throw new System.InvalidOperationException("The generated station illustration is missing: " + path);
            }

            int size = 2048;
            TextureImporterNPOTScale dimensions = TextureImporterNPOTScale.ToNearest;
            if (isAtlas == false)
            {
                dimensions = TextureImporterNPOTScale.None;
            }
            if (importer.maxTextureSize == size && importer.mipmapEnabled == isAtlas
                && importer.wrapMode == TextureWrapMode.Clamp && importer.alphaIsTransparency == isAtlas
                && importer.npotScale == dimensions)
            {
                return;
            }

            importer.maxTextureSize = size;
            importer.mipmapEnabled = isAtlas;
            importer.npotScale = dimensions;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.alphaIsTransparency = isAtlas;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            importer.SaveAndReimport();
        }
    }
}
