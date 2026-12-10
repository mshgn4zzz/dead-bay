using UnityEngine;
using UnityEngine.Rendering;

namespace DeadBay.Editor
{
    public partial class StationAuthoring
    {
        private void BuildSteamVent(Transform root, int hall)
        {
            float side = hall % 2 == 0 ? 1f : -1f;
            Transform outlet = Group("Vent vapour", root, new Vector3(side * 3.45f, 0.45f, 18f + hall * 3.4f));
            outlet.localRotation = Quaternion.Euler(-90f, 0f, side * 16f);
            ParticleSystem steam = outlet.gameObject.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = steam.main;
            main.duration = 8f;
            main.loop = true;
            main.prewarm = true;
            main.maxParticles = 14;
            main.startLifetime = new ParticleSystem.MinMaxCurve(3.1f, 4.7f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.24f, 0.55f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.45f, 1.26f);
            main.startRotation = new ParticleSystem.MinMaxCurve(-1.3f, 1.3f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.cullingMode = ParticleSystemCullingMode.Pause;
            steam.useAutoRandomSeed = false;
            steam.randomSeed = (uint)(hall + 7065);

            ParticleSystem.EmissionModule emission = steam.emission;
            emission.rateOverTime = 2.5f;
            ParticleSystem.ShapeModule shape = steam.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 12f;
            shape.radius = 0.15f;

            ParticleSystem.ColorOverLifetimeModule color = steam.colorOverLifetime;
            color.enabled = true;
            Gradient tint = new Gradient();
            tint.SetKeys(new[]
            {
                new GradientColorKey(ReadColor("aeb7af"), 0f),
                new GradientColorKey(ReadColor("709093"), 1f)
            }, new[]
            {
                new GradientAlphaKey(0f, 0f),
                new GradientAlphaKey(0.125f, 0.34f),
                new GradientAlphaKey(0f, 1f)
            });
            color.color = tint;

            ParticleSystem.SizeOverLifetimeModule size = steam.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.43f, 1f, 1.55f));
            ParticleSystemRenderer renderer = steam.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = UpdateMaterial("Mist - Vent Steam", "Dead Bay/Steam Particle");
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
        }
    }
}
