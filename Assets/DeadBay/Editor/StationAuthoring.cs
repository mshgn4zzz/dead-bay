using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using DeadBay.Infrastructure;
using DeadBay.Presentation.Hud;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace DeadBay.Editor
{
    public partial class StationAuthoring
    {
        private const string Root = "Assets/DeadBay";
        private const string MaterialFolder = Root + "/Art/Materials";
        private const string ScenePath = Root + "/Scenes/DeadBay.unity";
        private const float HallLength = 44f;

        private readonly List<StationDevice> _devices = new();
        private Transform _world;
        private Material _concrete;
        private Material _damp;
        private Material _steel;
        private Material _paint;
        private Material _rust;
        private Material _cable;
        private Material _danger;
        private Material _water;
        private Material _bright;
        private Material _cold;
        private Material _lens;
        private Material _mist;
        private Material _vapor;
        private Material _condensation;
        private Material _cloth;
        private Material _flesh;

        [MenuItem("Dead Bay/Regenerate Authored Station")]
        public static void Generate()
        {
            StationAuthoring author = new();
            author.WriteScene();
        }

        private static Color ReadColor(string hex)
        {
            if (ColorUtility.TryParseHtmlString("#" + hex, out Color color) == false)
            {
                throw new System.ArgumentException("Invalid swatch.", nameof(hex));
            }

            return color;
        }

        private static Transform Group(string name, Transform parent, Vector3 position)
        {
            Transform child = new GameObject(name).transform;
            child.SetParent(parent, false);
            child.localPosition = position;
            return child;
        }

        private static Transform PlacePrimitive(string name, PrimitiveType shape, Transform parent,
            Vector3 position, Vector3 scale, Material material, int layer = 0)
        {
            GameObject item = GameObject.CreatePrimitive(shape);
            item.name = name;
            item.layer = layer;
            Transform transform = item.transform;
            transform.SetParent(parent, false);
            transform.localPosition = position;
            transform.localScale = scale;
            item.GetComponent<MeshRenderer>().sharedMaterial = material;
            if (layer == 0)
            {
                Object.DestroyImmediate(item.GetComponent<Collider>());
            }

            return transform;
        }

        private static Transform Box(string name, Transform parent, Vector3 position,
            Vector3 size, Material material, int layer = 0)
        {
            return PlacePrimitive(name, PrimitiveType.Cube, parent, position, size, material, layer);
        }

        private static Transform Pipe(string name, Transform parent, Vector3 start, Vector3 end,
            float radius, Material material)
        {
            Vector3 delta = end - start;
            Vector3 scale = new(radius * 2f, delta.magnitude * 0.5f, radius * 2f);
            Transform body = PlacePrimitive(name, PrimitiveType.Cylinder, parent,
                start + delta * 0.5f, scale, material);
            body.localRotation = Quaternion.FromToRotation(Vector3.up, delta.normalized);
            return body;
        }

        private static Light AddLight(string name, Transform parent, Vector3 position, Color color,
            float intensity, float range)
        {
            Light light = Group(name, parent, position).gameObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.range = range;
            light.intensity = intensity;
            return light;
        }

        private static Transform AddMist(Transform parent, Vector3 position, Vector2 size,
            Vector3 angle, Material material)
        {
            Transform mist = PlacePrimitive("Depth-soft mist", PrimitiveType.Quad, parent,
                position, new Vector3(size.x, size.y, 1f), material);
            mist.localRotation = Quaternion.Euler(angle);
            return mist;
        }

        private static Material UpdateMaterial(string name, string shaderName)
        {
            Shader shader = Shader.Find(shaderName);
            if (shader == null)
            {
                throw new System.InvalidOperationException("Missing shader " + shaderName);
            }

            string path = MaterialFolder + "/" + name + ".mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }

            material.shader = shader;
            EditorUtility.SetDirty(material);
            return material;
        }

        private void WriteScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            _world = new GameObject("Port 17 • Pumping Station").transform;
            BuildMaterials();
            ConfigureLighting();
            BuildEntry();
            for (int hall = 0; hall < 3; hall++)
            {
                BuildHall(hall);
            }

            BuildRadioRoom();
            FieldPlayer player = BuildPlayer();
            StationListener creature = BuildCreature();
            StationAudio audio = BuildSound(player);
            GameObject composition = new("Dead Bay");
            StationHud hud = composition.AddComponent<StationHud>();
            StationScope scope = composition.AddComponent<StationScope>();
            scope.SetUp(player, creature, audio, hud, _devices.ToArray());
            EditorSceneManager.MarkSceneDirty(scene);
            if (EditorSceneManager.SaveScene(scene, ScenePath) == false)
            {
                throw new System.InvalidOperationException("Unable to save the station scene.");
            }

            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            Debug.Log("Dead Bay station authored successfully.");
        }

        private void BuildMaterials()
        {
            _concrete = MakeSurface("Concrete / Graphite", "636966", "5a554a", 0f, 0.14f, 0.91f);
            _damp = MakeSurface("Concrete / Wet Silt", "565e5b", "50483d", 0f, 0.73f, 0.71f);
            _steel = MakeSurface("Steel / Blued", "627274", "674538", 0.69f, 0.34f, 0.59f);
            _paint = MakeSurface("Enamel / Lead Green", "5f665a", "52382d", 0.41f, 0.42f, 0.56f);
            _rust = MakeSurface("Iron / Oxide", "72463a", "603626", 0.52f, 0.46f, 0.68f);
            _cable = MakeSurface("Rubber / Carbon", "242928", "38392f", 0f, 0.3f, 0.68f);
            _danger = MakeSurface("Markings / Ochre", "bc914c", "634e30", 0.17f, 0.25f, 0.65f);
            _water = MakeSurface("Water / Drainage", "353e3c", "27312d", 0f, 1f, 0.08f);
            _water.SetFloat("_Water", 1f);
            _cloth = MakeSurface("Cloth / Oilskin", "42483e", "35342d", 0f, 0.05f, 0.97f);
            _cloth.SetFloat("_Fabric", 1f);
            _condensation = UpdateMaterial("Water - Pipe Condensation", "Dead Bay/Condensation");
            _flesh = MakeSurface("Creature / Saturated Tissue", "555953", "584238", 0f, 0.7f, 0.79f);
            _bright = MakeEmitter("Luminaire / Sodium", "f9be70", 3.2f);
            _cold = MakeEmitter("Luminaire / Fluorescent", "b6d2d3", 1.65f);
            _lens = MakeEmitter("Luminaire / Signal Glass", "a37946", 0.2f);
            _mist = MakeFog("Mist / Low", "929b93", 0.19f, new Vector4(0.13f, 0.06f, 0.08f, 0f));
            _vapor = MakeFog("Mist / Exhaust", "b8af97", 0.32f, new Vector4(0.14f, 0.36f, 0.07f, 0f));
        }

        private Material MakeSurface(string name, string tint, string corrosion,
            float metal, float humidity, float roughness)
        {
            Material material = UpdateMaterial(name.Replace(" / ", " - "), "Dead Bay/Station Surface");
            material.SetColor("_BaseColor", ReadColor(tint));
            material.SetColor("_StainColor", ReadColor(corrosion));
            material.SetFloat("_Metal", metal);
            material.SetFloat("_Wetness", humidity);
            material.SetFloat("_Roughness", roughness);
            material.SetFloat("_Water", 0f);
            return material;
        }

        private Material MakeFog(string name, string tint, float opacity, Vector4 flow)
        {
            Material material = UpdateMaterial(name.Replace(" / ", " - "), "Dead Bay/Drifting Mist");
            Color color = ReadColor(tint);
            color.a = opacity;
            material.SetColor("_Tint", color);
            material.SetVector("_Flow", flow);
            return material;
        }

        private Material MakeEmitter(string name, string tint, float brightness)
        {
            Material material = UpdateMaterial(name.Replace(" / ", " - "), "Universal Render Pipeline/Lit");
            Color color = ReadColor(tint);
            material.SetColor("_BaseColor", color);
            material.SetColor("_EmissionColor", color.linear * brightness);
            material.SetFloat("_Smoothness", 0.34f);
            material.EnableKeyword("_EMISSION");
            return material;
        }

        private void ConfigureLighting()
        {
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = ReadColor("555e62");
            RenderSettings.ambientIntensity = 0.72f;
            RenderSettings.reflectionIntensity = 0.42f;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = ReadColor("303631");
            RenderSettings.fogDensity = 0.025f;

            string path = Root + "/Art/Station Grade.asset";
            VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, path);

                Bloom bloom = profile.Add<Bloom>(true);
                bloom.threshold.Override(0.88f);
                bloom.intensity.Override(0.28f);
                bloom.scatter.Override(0.52f);

                Vignette vignette = profile.Add<Vignette>(true);
                vignette.intensity.Override(0.17f);
                vignette.smoothness.Override(0.46f);

                ColorAdjustments grade = profile.Add<ColorAdjustments>(true);
                grade.postExposure.Override(0.35f);
                grade.contrast.Override(11f);
                grade.saturation.Override(-21f);

                FilmGrain grain = profile.Add<FilmGrain>(true);
                grain.type.Override(FilmGrainLookup.Thin1);
                grain.intensity.Override(0.17f);
                grain.response.Override(0.68f);

                Tonemapping tonemapping = profile.Add<Tonemapping>(true);
                tonemapping.mode.Override(TonemappingMode.Neutral);
            }

            Volume volume = Group("Global Grade", _world, Vector3.zero).gameObject.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = profile;
        }

        private void Label(string copy, Transform parent, Vector3 position, float size, Color color,
            float yaw = 0f)
        {
            using SHA256 digest = SHA256.Create();
            byte[] identifier = digest.ComputeHash(Encoding.UTF8.GetBytes(copy));
            string key = System.BitConverter.ToString(identifier, 0, 6).Replace("-", "").ToLowerInvariant();
            Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Art/Signs/" + key + ".png");
            if (texture == null)
            {
                throw new System.InvalidOperationException("Missing station lettering: " + copy);
            }

            Material material = UpdateMaterial("Lettering - " + key, "Dead Bay/Enamel Text");
            material.SetTexture("_MainTex", texture);
            material.SetColor("_Ink", color);
            float height = size * 1.57f;
            float width = height * texture.width / texture.height;
            Transform panel = PlacePrimitive(copy, PrimitiveType.Quad, parent, position,
                new Vector3(width, height, 1f), material);
            panel.localRotation = Quaternion.Euler(0f, yaw, 0f);
            panel.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
        }

        private void BuildEntry()
        {
            Transform entry = Group("Service access", _world, new Vector3(0f, 0f, -7.5f));
            BuildShaft(entry, 7.6f, 15f, 4.0f);
            Box("Blast bulkhead", entry, new Vector3(0f, 1.8f, -7.4f),
                new Vector3(7.7f, 4f, 0.4f), _damp, StationNavigation.SolidLayer);
            for (int rib = 0; rib < 5; rib++)
            {
                BuildPortal(entry, -6.5f + rib * 3f, 3.54f, 3.55f);
            }

            for (int line = 0; line < 3; line++)
            {
                float y = 2.67f + line * 0.27f;
                BuildPipeWithJoints(entry, new Vector3(-3.33f, y, -7.35f),
                    new Vector3(-3.33f, y, 7.5f), 0.08f + line * 0.037f, _rust, 3.1f);
            }

            InstallLamp(entry, new Vector3(0.6f, 3.42f, -2f), false);
            InstallLamp(entry, new Vector3(-0.2f, 3.4f, 5.2f), false);
            AddLight("Cold return from stair", entry, new Vector3(1.7f, 2.6f, -6.6f),
                ReadColor("a7c7d6"), 8f, 8f);
            Transform entryPlate = Group("Facility identification", entry, new Vector3(2.90f, 2.15f, 2.3f));
            entryPlate.localRotation = Quaternion.Euler(0f, 34f, 0f);
            Box("Enamel plate", entryPlate, Vector3.zero, new Vector3(1.82f, 0.49f, 0.07f), _cable);
            Pipe("Overhead plate hanger", entryPlate, new Vector3(0.61f, 0.18f, 0f),
                new Vector3(0.61f, 1.86f, 0f), 0.028f, _steel);
            Pipe("Overhead plate hanger", entryPlate, new Vector3(-0.61f, 0.18f, 0f),
                new Vector3(-0.61f, 1.86f, 0f), 0.028f, _steel);
            Label("ПОРТ 17   /   ПОДЗЕМНЫЙ УРОВЕНЬ", entryPlate, new Vector3(0f, 0.095f, -0.042f),
                0.025f, ReadColor("c2a678"));
            Label("НАСОСНАЯ СТАНЦИЯ", entryPlate, new Vector3(0f, -0.06f, -0.042f),
                0.058f, ReadColor("d9c5a3"));
            BuildLeak(entry, new Vector3(-1.37f, 3.37f, 4.05f), 1.29f, 7.4f);
            AddMist(entry, new Vector3(0.5f, 0.47f, 5f), new Vector2(6f, 1.4f),
                new Vector3(-14f, 9f, 0f), _mist);
        }

        private void BuildShaft(Transform parent, float width, float length, float height)
        {
            float edge = width * 0.5f;
            Box("Slab", parent, new Vector3(0f, -0.24f, 0f), new Vector3(width, 0.48f, length),
                _concrete, StationFloor.Layer);
            for (int side = -1; side <= 1; side += 2)
            {
                Box("Retaining wall", parent, new Vector3(side * edge, height * 0.5f, 0f),
                    new Vector3(0.42f, height, length), _damp, StationNavigation.SolidLayer);
                Box("Wall foot", parent, new Vector3(side * (edge - 0.25f), 0.195f, 0f),
                    new Vector3(0.33f, 0.39f, length), _concrete);
            }

            Box("Soffit", parent, new Vector3(0f, height + 0.14f, 0f),
                new Vector3(width, 0.5f, length), _concrete, StationNavigation.SolidLayer);
        }

        private void BuildPortal(Transform parent, float z, float side, float height)
        {
            Box("Lintel", parent, new Vector3(0f, height, z),
                new Vector3(side * 2f, 0.27f, 0.5f), _steel);
            for (int flip = -1; flip <= 1; flip += 2)
            {
                float x = side * flip;
                Box("Stanchion", parent, new Vector3(x, height * 0.5f, z),
                    new Vector3(0.32f, height, 0.48f), _concrete);
                Box("Base plate", parent, new Vector3(x, 0.13f, z),
                    new Vector3(0.55f, 0.26f, 0.71f), _steel);
            }
        }

        private void InstallLamp(Transform parent, Vector3 position, bool isBlue)
        {
            Transform cradle = Group("Caged work light", parent, position);
            Material emitter = _bright;
            Color color = ReadColor("ffbb71");
            if (isBlue)
            {
                emitter = _cold;
                color = ReadColor("b1d5e0");
            }

            Box("Cast back", cradle, Vector3.zero, new Vector3(1.08f, 0.21f, 0.30f), _steel);
            Box("Diffuser", cradle, new Vector3(0f, -0.125f, 0f), new Vector3(0.96f, 0.085f, 0.24f), emitter);
            for (int bar = -3; bar <= 3; bar++)
            {
                Box("Wire guard", cradle, new Vector3(bar * 0.138f, -0.18f, 0f),
                    new Vector3(0.018f, 0.019f, 0.34f), _cable);
            }

            Light spot = AddLight("Work light spill", cradle, new Vector3(0f, -0.22f, 0f), color, 19.5f, 13f);
            spot.type = LightType.Spot;
            spot.spotAngle = 129f;
            spot.innerSpotAngle = 87f;
            spot.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            spot.shadows = LightShadows.Soft;
            SerializedObject spotSettings = new(spot.GetUniversalAdditionalLightData());
            spotSettings.FindProperty("m_AdditionalLightsShadowResolutionTier").intValue = 0;
            spotSettings.ApplyModifiedPropertiesWithoutUndo();
            AddLight("Warm bounce", cradle, new Vector3(0f, -0.30f, 0f), color, 2.3f, 5.8f);
        }

        private void BuildPipeWithJoints(Transform parent, Vector3 start, Vector3 end,
            float radius, Material material, float spacing)
        {
            Pipe("Pressure line", parent, start, end, radius, material);
            float length = Vector3.Distance(start, end);
            Vector3 direction = (end - start).normalized;
            for (float distance = 0.55f; distance < length; distance += spacing)
            {
                Vector3 joint = start + direction * distance;
                Pipe("Bolted collar", parent, joint - direction * 0.08f, joint + direction * 0.08f,
                    radius * 1.22f, _steel);
                Pipe("Gasket", parent, joint - direction * 0.017f, joint + direction * 0.017f,
                    radius * 1.25f, _cable);
            }
        }
    }
}
