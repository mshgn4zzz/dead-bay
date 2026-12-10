using System;
using System.Collections.Generic;
using DeadBay.Infrastructure;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace DeadBay.Editor
{
    public partial class StationAuthoring
    {
        private const string CastAssetFolder = Root + "/Art/Cast";
        private const string AudioAssetFolder = Root + "/Audio";
        private const int SkinSides = 14;
        private const float PlayerEyeLevel = 1.64f;
        private const float ListenerHipLevel = 1.26f;

        private static AudioSource MakeAudioSource(string name, Transform parent, float blend, float maxDistance)
        {
            AudioSource source = Group(name, parent, Vector3.zero).gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = blend;
            source.minDistance = 1.3f;
            source.maxDistance = maxDistance;
            source.dopplerLevel = 0f;
            source.rolloffMode = AudioRolloffMode.Logarithmic;
            return source;
        }

        private static AudioClip LoadPumpLoop()
        {
            return LoadNamedSound("Mechanical", "pump");
        }

        private static AudioClip LoadNamedSound(string family, string prefix)
        {
            AudioClip[] clips = LoadSoundSet(family, prefix);
            if (clips.Length > 0)
            {
                return clips[0];
            }

            return null;
        }

        private static AudioClip[] LoadSoundSet(string family, string prefix)
        {
            string folder = AudioAssetFolder + "/" + family;
            if (AssetDatabase.IsValidFolder(folder) == false)
            {
                return Array.Empty<AudioClip>();
            }

            string[] guids = AssetDatabase.FindAssets("t:AudioClip", new[] { folder });
            List<AudioClip> clips = new(guids.Length);
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                string name = System.IO.Path.GetFileNameWithoutExtension(path);
                if (name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) == false)
                {
                    continue;
                }

                AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                if (clip != null)
                {
                    clips.Add(clip);
                }
            }

            clips.Sort(CompareClips);
            return clips.ToArray();
        }

        private static int CompareClips(AudioClip left, AudioClip right)
        {
            return string.CompareOrdinal(left.name, right.name);
        }

        private static Transform Sculpt(string name, Transform parent, Vector3 position,
            Vector3 scale, Vector3 euler, Material material)
        {
            Transform shape = PlacePrimitive(name, PrimitiveType.Sphere, parent, position, scale, material);
            shape.localRotation = Quaternion.Euler(euler);
            return shape;
        }

        private static Mesh MakeRingMesh(string name, Vector3[] spine, Vector2[] crossSections, float asymmetry)
        {
            Vector3[] vertices = new Vector3[spine.Length * SkinSides + 2];
            int[] triangles = new int[(spine.Length - 1) * SkinSides * 6 + SkinSides * 6];
            Vector3 direction = (spine[spine.Length - 1] - spine[0]).normalized;
            Vector3 right = Vector3.Cross(direction, Vector3.forward).normalized;
            Vector3 front = Vector3.Cross(right, direction);
            for (int ring = 0; ring < spine.Length; ring++)
            {
                Vector3 center = spine[ring];
                Vector2 radius = crossSections[ring];
                for (int side = 0; side < SkinSides; side++)
                {
                    float angle = side * Mathf.PI * 2f / SkinSides;
                    float warp = 1f + Mathf.Sin(side * 1.91f + ring * 0.9f) * asymmetry;
                    Vector3 radial = right * (radius.x * Mathf.Cos(angle)) + front * (radius.y * Mathf.Sin(angle));
                    vertices[ring * SkinSides + side] = center + radial * warp;
                }
            }

            int triangle = 0;
            for (int ring = 0; ring < spine.Length - 1; ring++)
            {
                for (int side = 0; side < SkinSides; side++)
                {
                    int next = (side + 1) % SkinSides;
                    int first = ring * SkinSides + side;
                    int second = ring * SkinSides + next;
                    triangles[triangle++] = first;
                    triangles[triangle++] = first + SkinSides;
                    triangles[triangle++] = second;
                    triangles[triangle++] = second;
                    triangles[triangle++] = first + SkinSides;
                    triangles[triangle++] = second + SkinSides;
                }
            }

            int start = vertices.Length - 2;
            int end = vertices.Length - 1;
            vertices[start] = spine[0];
            vertices[end] = spine[spine.Length - 1];
            int lastRing = (spine.Length - 1) * SkinSides;
            for (int side = 0; side < SkinSides; side++)
            {
                int next = (side + 1) % SkinSides;
                triangles[triangle++] = start;
                triangles[triangle++] = side;
                triangles[triangle++] = next;
                triangles[triangle++] = end;
                triangles[triangle++] = lastRing + next;
                triangles[triangle++] = lastRing + side;
            }

            Mesh mesh = new()
            {
                name = name,
                vertices = vertices,
                triangles = triangles
            };

            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private FieldPlayer BuildPlayer()
        {
            Transform operatorRoot = Group("Field Operator", _world, new Vector3(0f, 0.05f, -12f));
            CharacterController controller = operatorRoot.gameObject.AddComponent<CharacterController>();
            controller.radius = 0.29f;
            controller.height = 1.78f;
            controller.center = Vector3.up * (controller.height * 0.5f);
            controller.skinWidth = 0.03f;
            controller.stepOffset = 0.22f;
            controller.minMoveDistance = 0f;
            FieldPlayer player = operatorRoot.gameObject.AddComponent<FieldPlayer>();

            Transform eye = Group("Operator Camera", operatorRoot, Vector3.up * PlayerEyeLevel);
            eye.gameObject.tag = "MainCamera";
            Camera camera = eye.gameObject.AddComponent<Camera>();
            camera.stereoTargetEye = StereoTargetEyeMask.None;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = ReadColor("171a19");
            camera.nearClipPlane = 0.04f;
            camera.farClipPlane = 75f;
            camera.fieldOfView = 64f;
            camera.allowHDR = true;
            UniversalAdditionalCameraData cameraData = camera.GetUniversalAdditionalCameraData();
            cameraData.renderPostProcessing = true;
            cameraData.requiresDepthTexture = true;
            cameraData.antialiasing = AntialiasingMode.FastApproximateAntialiasing;
            eye.gameObject.AddComponent<AudioListener>();

            Light lantern = AddLight("Field Lantern", eye, new Vector3(0.10f, -0.02f, 0.04f),
                ReadColor("eaddc1"), 8.6f, 21f);
            lantern.type = LightType.Spot;
            lantern.spotAngle = 63f;
            lantern.innerSpotAngle = 36f;
            lantern.shadows = LightShadows.Soft;
            lantern.shadowStrength = 0.76f;
            lantern.shadowNormalBias = 0.34f;

            Transform gear = Group("Equipment Sway", eye, Vector3.zero);
            BuildHandheldLantern(gear);
            PoseableSleeve sleeve = BuildOperatorSleeve(eye);
            player.SetUp(camera, lantern, gear, sleeve);
            return player;
        }

        private void BuildHandheldLantern(Transform gear)
        {
            Transform torch = Group("Handheld Lamp", gear, new Vector3(0.39f, -0.32f, 0.52f));
            torch.localRotation = Quaternion.Euler(-14f, -14f, -7f);
            torch.localScale = Vector3.one * 0.82f;
            Pipe("Rubber handgrip", torch, new Vector3(0f, 0f, -0.154f), new Vector3(0f, 0f, 0.036f),
                0.057f, _cable);
            Pipe("Enamel body", torch, new Vector3(0f, 0f, 0.023f), new Vector3(0f, 0f, 0.112f),
                0.068f, _paint);
            Pipe("Serrated bezel", torch, new Vector3(0f, 0f, 0.104f), new Vector3(0f, 0f, 0.168f),
                0.090f, _steel);
            Pipe("Convex glass", torch, new Vector3(0f, 0f, 0.155f), new Vector3(0f, 0f, 0.166f),
                0.073f, _lens);
            Pipe("End cap", torch, new Vector3(0f, 0f, -0.151f), new Vector3(0f, 0f, -0.130f),
                0.062f, _steel);
            Box("Tactile switch", torch, new Vector3(0f, 0.066f, 0.026f), new Vector3(0.038f, 0.017f, 0.046f), _cable);
            for (int ridge = 0; ridge < 7; ridge++)
            {
                Vector3 line = new(0f, 0f, -0.12f + ridge * 0.021f);
                Pipe("Grip rib", torch, line, line + Vector3.forward * 0.006f, 0.059f, _paint);
            }

            Sculpt("Holding palm", torch, new Vector3(0.042f, -0.056f, -0.065f),
                new Vector3(0.144f, 0.098f, 0.171f), new Vector3(9f, -5f, 0f), _cloth);
            for (int finger = 0; finger < 3; finger++)
            {
                float depth = -0.087f + finger * 0.033f;
                Sculpt("Grip knuckle", torch, new Vector3(0.053f, -0.011f, depth),
                    new Vector3(0.054f, 0.084f, 0.035f), new Vector3(0f, 0f, 22f), _cloth);
            }

            DisableGearShadows(torch);
        }

        private PoseableSleeve BuildOperatorSleeve(Transform eye)
        {
            Transform handRig = Group("Interaction Arm", eye, Vector3.zero);
            PoseableSleeve sleeve = handRig.gameObject.AddComponent<PoseableSleeve>();
            Transform forearm = Group("Oilskin forearm", handRig, Vector3.zero);
            AddSkin("Operator sleeve", forearm,
                new[] { Vector3.down, Vector3.down * 0.63f, Vector3.down * 0.18f,
                    Vector3.up * 0.32f, Vector3.up * 0.71f, Vector3.up * 0.97f },
                new[] { new Vector2(0.55f, 0.56f), new Vector2(0.53f, 0.54f), new Vector2(0.52f, 0.46f),
                    new Vector2(0.435f, 0.45f), new Vector2(0.34f, 0.37f), new Vector2(0.32f, 0.36f) }, _cloth);
            Pipe("Cuff reinforcement", forearm, Vector3.up * 0.79f, Vector3.up * 0.99f, 0.37f, _cable);
            Transform glove = Group("Work glove", handRig, Vector3.zero);
            Sculpt("Padded back", glove, Vector3.zero, new Vector3(0.119f, 0.058f, 0.125f),
                Vector3.zero, _cloth);
            Pipe("Cuff seam", glove, new Vector3(0f, 0f, -0.088f), new Vector3(0f, 0f, -0.044f),
                0.057f, _cable);
            for (int finger = 0; finger < 4; finger++)
            {
                float x = -0.046f + 0.029f * finger;
                float length = 0.050f - Mathf.Abs(finger - 1) * 0.005f;
                Sculpt("Proximal finger", glove, new Vector3(x, 0.007f, 0.070f),
                    new Vector3(0.027f, 0.028f, length), new Vector3(-12f, 0f, 0f), _cloth);
                Sculpt("Finger tip", glove, new Vector3(x, -0.009f, 0.092f),
                    new Vector3(0.024f, 0.025f, 0.038f), new Vector3(-42f, 0f, 0f), _cloth);
            }

            Sculpt("Thumb", glove, new Vector3(0.066f, -0.016f, 0.018f),
                new Vector3(0.034f, 0.034f, 0.076f), new Vector3(-16f, 32f, 0f), _cloth);
            DisableGearShadows(handRig);
            sleeve.SetUp(forearm, glove, eye);
            handRig.gameObject.SetActive(false);
            return sleeve;
        }

        private static void DisableGearShadows(Transform group)
        {
            foreach (MeshRenderer renderer in group.GetComponentsInChildren<MeshRenderer>())
            {
                renderer.shadowCastingMode = ShadowCastingMode.Off;
            }
        }

        private StationListener BuildCreature()
        {
            if (AssetDatabase.IsValidFolder(CastAssetFolder) == false)
            {
                AssetDatabase.CreateFolder(Root + "/Art", "Cast");
            }

            Vector3[] patrol = new Vector3[9];
            for (int hall = 0; hall < patrol.Length / 3; hall++)
            {
                float offset = hall * HallLength;
                int point = hall * 3;
                patrol[point] = new Vector3(6.7f, 0f, 9.2f + offset);
                patrol[point + 1] = new Vector3(2f, 0f, 22f + offset);
                patrol[point + 2] = new Vector3(-1f, 0f, 27f + offset);
            }

            Transform body = Group("The Listener", _world, patrol[0]);
            body.localRotation = Quaternion.Euler(0f, 175f, 0f);
            Transform spine = Group("Flexed Spine", body, Vector3.up * ListenerHipLevel);
            BuildCreatureTrunk(spine);

            Transform leftArm = BuildCreatureArm(spine, -1f, "Left");
            Transform rightArm = BuildCreatureArm(spine, 1f, "Right");
            Transform leftLeg = BuildCreatureLeg(body, -1f, "Left");
            Transform rightLeg = BuildCreatureLeg(body, 1f, "Right");
            StationListener creature = body.gameObject.AddComponent<StationListener>();
            creature.SetUp(spine, leftArm, rightArm, leftLeg, rightLeg, patrol);
            return creature;
        }

        private void BuildCreatureTrunk(Transform spine)
        {
            AddSkin("Collapsed rib cage", spine,
                new[] { new Vector3(0f, -0.13f, -0.03f), new Vector3(-0.023f, 0.10f, 0f),
                    new Vector3(0.04f, 0.28f, 0.024f), new Vector3(0.02f, 0.49f, 0.04f),
                    new Vector3(0.04f, 0.64f, 0.13f) },
                new[] { new Vector2(0.12f, 0.09f), new Vector2(0.16f, 0.11f), new Vector2(0.19f, 0.16f),
                    new Vector2(0.30f, 0.162f), new Vector2(0.10f, 0.088f) }, _flesh);
            Sculpt("Pelvic plate", spine, new Vector3(0f, -0.114f, -0.051f), new Vector3(0.36f, 0.26f, 0.23f),
                new Vector3(-4f, 0f, 9f), _flesh);
            for (int rib = 0; rib < 5; rib++)
            {
                float height = 0.201f + rib * 0.070f;
                float width = 0.15f + rib * 0.017f;
                Sculpt("Rib under skin", spine, new Vector3(-0.033f, height, 0.151f),
                    new Vector3(width, 0.038f, 0.061f), new Vector3(0f, -15f, 17f), _flesh);
                Sculpt("Spinal knot", spine, new Vector3(0.03f, height, -0.12f),
                    new Vector3(0.10f, 0.062f, 0.104f), new Vector3(4f, 0f, rib * 9f), _flesh);
            }

            Pipe("Inclined neck", spine, new Vector3(0.045f, 0.49f, 0.08f),
                new Vector3(0.097f, 0.735f, 0.246f), 0.085f, _flesh);
            Transform head = Group("Inclined Head", spine, new Vector3(0.104f, 0.720f, 0.233f));
            head.localRotation = Quaternion.Euler(21f, -16f, -13f);
            AddSkin("Cranium", head,
                new[] { new Vector3(0.014f, -0.109f, 0.012f), new Vector3(-0.012f, -0.03f, 0f),
                    new Vector3(0f, 0.092f, -0.037f), new Vector3(0.009f, 0.17f, -0.052f) },
                new[] { new Vector2(0.055f, 0.061f), new Vector2(0.10f, 0.107f),
                    new Vector2(0.116f, 0.123f), new Vector2(0.051f, 0.076f) }, _flesh);
            Sculpt("Folded eye socket", head, new Vector3(-0.028f, 0.031f, 0.096f),
                new Vector3(0.135f, 0.034f, 0.027f), new Vector3(0f, -5f, -18f), _cable);
            Sculpt("Dropped jaw", head, new Vector3(0.025f, -0.119f, 0.035f),
                new Vector3(0.13f, 0.10f, 0.16f), new Vector3(35f, 11f, 8f), _flesh);
            Sculpt("Jaw split", head, new Vector3(0.022f, -0.097f, 0.102f),
                new Vector3(0.098f, 0.035f, 0.024f), new Vector3(14f, 3f, 9f), _cable);
        }

        private Transform BuildCreatureArm(Transform spine, float side, string label)
        {
            float reach = 1.28f + side * 0.11f;
            Transform arm = Group(label + " Shoulder", spine, new Vector3(side * 0.245f, 0.438f, 0.03f));
            AddSkin(label + " arm skin", arm,
                new[] { new Vector3(0f, 0.048f, 0f), new Vector3(side * 0.071f, -0.20f, -0.01f),
                    new Vector3(side * 0.147f, -0.52f, 0.054f), new Vector3(side * 0.151f, -0.70f, 0.14f),
                    new Vector3(side * 0.051f, -reach + 0.15f, 0.11f) },
                new[] { new Vector2(0.130f, 0.104f), new Vector2(0.093f, 0.084f), new Vector2(0.064f, 0.062f),
                    new Vector2(0.080f, 0.064f), new Vector2(0.040f, 0.033f) }, _flesh);

            Vector3 wrist = new(side * 0.061f, -reach + 0.17f, 0.108f);
            Vector3 palm = wrist + new Vector3(-side * 0.03f, -0.113f, 0.028f);
            Sculpt("Pared palm", arm, palm, new Vector3(0.119f, 0.21f, 0.089f),
                new Vector3(-11f, -side * 21f, -side * 16f), _flesh);
            for (int finger = 0; finger < 4; finger++)
            {
                float offset = side * (finger - 1.5f) * 0.032f;
                Vector3 baseJoint = palm + new Vector3(offset, -0.070f, 0.016f);
                Vector3 middleJoint = baseJoint + new Vector3(offset * 0.36f, -0.14f, 0.016f);
                Vector3 tip = middleJoint + new Vector3(offset * 0.29f, -0.09f, 0.075f);
                Pipe("First phalanx", arm, baseJoint, middleJoint, 0.016f, _flesh);
                Pipe("Curved fingertip", arm, middleJoint, tip, 0.0105f, _flesh);
            }

            BuildHangingTendon(arm, side, new Vector3(side * 0.10f, -0.37f, -0.05f), palm);
            BuildHangingTendon(arm, side, new Vector3(side * 0.13f, -0.55f, -0.09f), palm);
            return arm;
        }

        private void BuildHangingTendon(Transform arm, float side, Vector3 start, Vector3 end)
        {
            Vector3 first = start + new Vector3(side * 0.080f, -0.17f, -0.086f);
            Vector3 second = Vector3.Lerp(start, end, 0.77f) + new Vector3(side * 0.06f, -0.022f, -0.094f);
            Pipe("Tendon root", arm, start, first, 0.016f, _flesh);
            Pipe("Tendon slack", arm, first, second, 0.012f, _flesh);
            Pipe("Tendon tip", arm, second, end, 0.009f, _flesh);
        }

        private Transform BuildCreatureLeg(Transform body, float side, string label)
        {
            Transform leg = Group(label + " Hip", body, new Vector3(side * 0.112f, ListenerHipLevel, -0.065f));
            AddSkin(label + " leg skin", leg,
                new[] { new Vector3(0f, 0.06f, 0f), new Vector3(side * 0.03f, -0.23f, -0.015f),
                    new Vector3(side * 0.078f, -0.58f, 0.071f), new Vector3(side * 0.01f, -0.80f, -0.13f),
                    new Vector3(side * 0.035f, -1.17f, -0.046f) },
                new[] { new Vector2(0.124f, 0.120f), new Vector2(0.098f, 0.088f), new Vector2(0.071f, 0.080f),
                    new Vector2(0.077f, 0.061f), new Vector2(0.034f, 0.041f) }, _flesh);
            Sculpt("Overgrown foot", leg, new Vector3(side * 0.038f, -1.209f, 0.053f),
                new Vector3(0.123f, 0.104f, 0.294f), new Vector3(3f, side * 11f, 0f), _flesh);
            return leg;
        }

        private void AddSkin(string name, Transform parent, Vector3[] spine, Vector2[] sections, Material material)
        {
            Mesh authored = MakeRingMesh(name, spine, sections, 0.11f);
            string path = CastAssetFolder + "/" + name + ".asset";
            Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh == null)
            {
                AssetDatabase.CreateAsset(authored, path);
                mesh = authored;
            }
            else
            {
                EditorUtility.CopySerialized(authored, mesh);
                UnityEngine.Object.DestroyImmediate(authored);
            }

            Transform part = Group(name, parent, Vector3.zero);
            part.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            part.gameObject.AddComponent<MeshRenderer>().sharedMaterial = material;
        }

        private StationAudio BuildSound(FieldPlayer player)
        {
            Transform stage = Group("Acoustic Stage", _world, Vector3.zero);
            AudioSource operatorSource = MakeAudioSource("Operator footsteps", player.transform, 0f, 10f);
            AudioSource echo = MakeAudioSource("Imitated footsteps", stage, 0.96f, 22f);
            AudioLowPassFilter echoFilter = echo.gameObject.AddComponent<AudioLowPassFilter>();
            echoFilter.cutoffFrequency = 1780f;
            AudioSource foley = MakeAudioSource("Local controls", stage, 0.87f, 13f);
            AudioSource roomTone = MakeAudioSource("Continuous station ambience", stage, 0f, 20f);
            roomTone.loop = true;
            roomTone.volume = 0.36f;
            roomTone.clip = LoadNamedSound("Ambience", "station_ambience");

            AudioClip[] concrete = LoadSoundSet("Footsteps", "concrete");
            AudioClip[] grating = LoadSoundSet("Footsteps", "grate_");
            AudioClip[] water = LoadSoundSet("Footsteps", "splash_");
            AudioClip lever = LoadNamedSound("Mechanical", "lever");
            AudioClip door = LoadNamedSound("Mechanical", "door");
            AudioClip signal = LoadNamedSound("Mechanical", "signal");

            StationAudio audio = stage.gameObject.AddComponent<StationAudio>();
            audio.SetUp(operatorSource, echo, foley, roomTone, concrete, grating, water, lever, door, signal);
            return audio;
        }
    }
}
