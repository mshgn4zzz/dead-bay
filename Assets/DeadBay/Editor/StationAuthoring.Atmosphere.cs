using UnityEngine;
using UnityEngine.Rendering;

namespace DeadBay.Editor
{
    public partial class StationAuthoring
    {
        private void BuildLeak(Transform parent, Vector3 position, float width, float rate)
        {
            Transform emitter = Group("Pipe condensation", parent, position);
            emitter.localRotation = Quaternion.Euler(90f, 0f, 0f);
            ParticleSystem drops = emitter.gameObject.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = drops.main;
            main.loop = true;
            main.duration = 4f;
            main.prewarm = true;
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.4f, 0.85f);
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.7f, 1.0f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.014f, 0.034f);
            main.startColor = new ParticleSystem.MinMaxGradient(ReadColor("bec2ba"), ReadColor("f1e4ce"));
            main.gravityModifier = new ParticleSystem.MinMaxCurve(0.74f, 0.97f);
            main.maxParticles = 48;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            ParticleSystem.EmissionModule emission = drops.emission;
            emission.rateOverTime = rate;
            ParticleSystem.ShapeModule shape = drops.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(width, 0.13f, 0.08f);

            ParticleSystemRenderer renderer = emitter.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = _condensation;
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.lengthScale = 1.65f;
            renderer.velocityScale = 0.19f;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
        }

        private void BuildIdentifyingProps(Transform root, int hall)
        {
            switch (hall)
            {
                case 0:
                    BuildSupplyHeaders(root);
                    break;
                case 1:
                    BuildTreatmentReservoir(root);
                    break;
                default:
                    BuildDischargeHeaders(root);
                    break;
            }

            BuildServiceDressing(root, hall);
            BuildLeak(root, new Vector3(1.8f, 4.65f, 13.27f), 1.28f, 6f);
            BuildLeak(root, new Vector3(-1.6f, 4.58f, 25.72f), 1.8f, 8.6f);
            AudioClip dripLoop = LoadNamedSound("Water", "basement_drips");
            Transform leak = Group("Acoustic drip point", root, new Vector3(-1.6f, 0.29f, 25.72f));
            AudioSource dripSource = AddFixtureSource(leak, dripLoop, true);
            dripSource.playOnAwake = true;
            dripSource.volume = 0.18f;
            dripSource.minDistance = 1.2f;
            dripSource.maxDistance = 9f;
        }

        private void BuildSupplyHeaders(Transform root)
        {
            Transform header = Group("Intake manifolds", root, new Vector3(0f, 0f, 11.6f));
            for (int line = -1; line <= 1; line++)
            {
                float z = line * 1.11f;
                BuildPipeWithJoints(header, new Vector3(-4.64f, 4.19f, z),
                    new Vector3(8.9f, 4.19f, z), 0.224f, _rust, 3.2f);
                BuildPipeWithJoints(header, new Vector3(8.9f, 4.19f, z),
                    new Vector3(8.9f, 0.26f, z), 0.224f, _paint, 1.40f);
                PlacePrimitive("Cast elbow", PrimitiveType.Sphere, header, new Vector3(8.9f, 4.19f, z),
                    Vector3.one * 0.47f, _steel);
            }

            BuildMaintenanceBoard(root, new Vector3(-5.3f, 2.48f, -0.13f), "ОПЕРАТОРСКАЯ",
                "СНАЧАЛА ЗАПУСТИ НАСОС");
        }

        private void BuildTreatmentReservoir(Transform root)
        {
            Transform carriage = Group("Recirculation chamber", root, new Vector3(0f, 0f, 17.63f));
            Pipe("Overhead reservoir", carriage, new Vector3(-8.95f, 4.52f, 0f),
                new Vector3(8.95f, 4.52f, 0f), 0.91f, _paint);
            for (int ring = -2; ring <= 2; ring++)
            {
                float x = 1.6f * ring;
                Pipe("Reinforcement collar", carriage, new Vector3(x - 0.064f, 4.52f, 0f),
                    new Vector3(x + 0.064f, 4.52f, 0f), 0.961f, _steel);
                Box("Hanging mount", carriage, new Vector3(x, 5.34f, 0f),
                    new Vector3(0.27f, 0.44f, 1.1f), _steel);
            }

            AddMist(carriage, new Vector3(0.35f, 2.23f, -0.19f), new Vector2(6.7f, 3.38f),
                new Vector3(-13f, -22f, 9f), _vapor);
            BuildLeak(carriage, new Vector3(-0.2f, 3.65f, -0.36f), 3.10f, 14f);
            BuildMaintenanceBoard(root, new Vector3(-5.3f, 2.48f, 0.22f), "ОТСТОЙНИК",
                "ПО БЕТОНУ ТИШЕ");
        }

        private void BuildDischargeHeaders(Transform root)
        {
            Transform condensers = Group("Three pressure vessels", root, new Vector3(0f, 0f, 17.84f));
            for (int index = -1; index <= 1; index++)
            {
                float x = 3.34f * index;
                Pipe("Suspended pressure vessel", condensers, new Vector3(x, 4.63f, -2.31f),
                    new Vector3(x, 4.63f, 2.31f), 0.77f, _steel);
                PlacePrimitive("Dished end", PrimitiveType.Sphere, condensers, new Vector3(x, 4.63f, -2.30f),
                    new Vector3(1.55f, 1.55f, 0.68f), _steel);
                Pipe("Cold bypass", condensers, new Vector3(x, 4.48f, -3.1f),
                    new Vector3(x, 4.48f, -7.51f), 0.155f, _rust);
                AddMist(condensers, new Vector3(x + 0.6f, 2.69f, -1.12f), new Vector2(3.9f, 3.2f),
                    new Vector3(12f, index * 36f, -21f), _vapor);
            }

            AddLight("Pressure relief skylight", condensers, new Vector3(-2.2f, 3.65f, 0.55f),
                ReadColor("83c2ce"), 7.3f, 9.2f);
            BuildMaintenanceBoard(root, new Vector3(-5.3f, 2.48f, 0.22f), "СВЯЗЬ",
                "ВЫХОД ЗА ТРЕТЬИМ ШЛЮЗОМ");
        }

        private void BuildMaintenanceBoard(Transform parent, Vector3 position, string title, string instruction)
        {
            Transform board = Group("Station plate", parent, position);
            Box("Embossed frame", board, Vector3.zero, new Vector3(1.88f, 0.91f, 0.077f), _steel);
            Box("Stove enamel face", board, new Vector3(0f, 0f, -0.053f),
                new Vector3(1.78f, 0.82f, 0.029f), _cable);
            Box("Red line", board, new Vector3(0f, 0.279f, -0.076f), new Vector3(1.61f, 0.019f, 0.006f), _danger);
            Label(title, board, new Vector3(0f, 0.11f, -0.082f), 0.066f, ReadColor("eac597"));
            Label(instruction, board, new Vector3(0f, -0.17f, -0.082f), 0.035f, ReadColor("d3c5a5"));
        }
    }
}
