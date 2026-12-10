using DeadBay.Infrastructure;
using UnityEngine;
using UnityEngine.Rendering;

namespace DeadBay.Editor
{
    public partial class StationAuthoring
    {
        private static AudioSource AddFixtureSource(Transform parent, AudioClip clip, bool isLooping)
        {
            AudioSource audio = parent.gameObject.AddComponent<AudioSource>();
            audio.playOnAwake = false;
            audio.clip = clip;
            audio.loop = isLooping;
            audio.spatialBlend = 1f;
            audio.rolloffMode = AudioRolloffMode.Linear;
            audio.minDistance = 3.2f;
            audio.maxDistance = 36f;
            audio.dopplerLevel = 0f;
            return audio;
        }

        private void BuildPump(Transform hall, int index, string number)
        {
            Transform root = Group("Pump Station " + number, hall, new Vector3(-3.1f, 0f, 1.30f));
            Transform cabinet = Group("Starter box", root, Vector3.zero);
            Box("Cast iron starter", cabinet, new Vector3(0f, 1.19f, 0.13f),
                new Vector3(0.75f, 1.04f, 0.43f), _paint, StationNavigation.SolidLayer);
            Box("Cabinet pedestal", cabinet, new Vector3(0f, 0.37f, 0.14f),
                new Vector3(0.41f, 0.73f, 0.38f), _steel, StationNavigation.SolidLayer);
            Box("Trim", cabinet, new Vector3(0f, 1.53f, -0.10f), new Vector3(0.7f, 0.22f, 0.052f), _cable);
            Label("НАСОС " + number, cabinet, new Vector3(0f, 1.535f, -0.132f), 0.040f, ReadColor("eed4a2"));
            Transform grip = BuildHandle(cabinet, new Vector3(0f, 1.30f, -0.30f));
            Light signal = BuildSignal(cabinet, "P" + number + " Signal Lamp",
                new Vector3(0.28f, 1.45f, -0.13f), "ffaa59", out Renderer lens);
            Transform machine = BuildPumpMotor(hall, new Vector3(-5.65f, 0.58f, 2.92f), number);
            AudioSource source = AddFixtureSource(machine, LoadPumpLoop(), true);

            StationDevice device = root.gameObject.AddComponent<StationDevice>();
            device.SetUp(DeviceKind.Pump, index, grip, signal, lens, machine, null, source);
            _devices.Add(device);
            AddLight("Switch rack reading light", cabinet, new Vector3(-0.2f, 2.65f, -0.85f),
                ReadColor("f9bb73"), 4.8f, 5.3f);
        }

        private Transform BuildPumpMotor(Transform parent, Vector3 position, string number)
        {
            Transform motor = Group("Pump P" + number + " • impeller and stator", parent, position);
            Box("Skid plinth", motor, new Vector3(0f, -0.47f, 0f),
                new Vector3(3.2f, 0.32f, 2.2f), _damp, StationNavigation.SolidLayer);
            Box("Mounted feet", motor, new Vector3(-0.16f, -0.21f, 0f), new Vector3(2.1f, 0.25f, 1.38f), _rust);
            Pipe("Iron impeller housing", motor, new Vector3(-1.07f, 0.16f, 0f),
                new Vector3(0.85f, 0.16f, 0f), 0.68f, _paint);
            Pipe("End flange", motor, new Vector3(0.68f, 0.16f, 0f),
                new Vector3(0.91f, 0.16f, 0f), 0.79f, _steel);
            Pipe("Nose coupling", motor, new Vector3(0.90f, 0.16f, 0f),
                new Vector3(1.44f, 0.16f, 0f), 0.37f, _rust);

            for (int fin = 0; fin < 10; fin++)
            {
                float x = -0.94f + fin * 0.15f;
                Pipe("Cooling fin", motor, new Vector3(x, 0.16f, 0f), new Vector3(x + 0.047f, 0.16f, 0f),
                    0.725f, _steel);
            }

            for (int bolt = 0; bolt < 12; bolt++)
            {
                float angle = bolt * Mathf.PI / 6f;
                Vector3 center = new(0.93f, Mathf.Sin(angle) * 0.655f + 0.16f, Mathf.Cos(angle) * 0.655f);
                Pipe("Impeller bolt", motor, center - Vector3.right * 0.03f, center + Vector3.right * 0.054f,
                    0.049f, _rust);
            }

            BuildPipeWithJoints(parent, position + new Vector3(-0.39f, 0.54f, 0f),
                position + new Vector3(-0.39f, 3.89f, 0f), 0.26f, _rust, 0.87f);
            BuildPipeWithJoints(parent, position + new Vector3(-0.39f, 3.89f, 0f),
                position + new Vector3(-3.88f, 3.89f, 0f), 0.26f, _rust, 1.72f);
            AddMist(parent, position + new Vector3(-0.4f, 1.47f, 0.62f), new Vector2(2.8f, 3.51f),
                new Vector3(14f, 36f, -22f), _vapor);
            return motor;
        }

        private void BuildRelay(Transform parent, int hall, string number, Transform door)
        {
            Transform pedestal = Group("Relay Cabinet " + number, parent, new Vector3(0f, 0f, 32.35f));
            Box("Relay enclosure", pedestal, new Vector3(0f, 1.06f, 0.08f),
                new Vector3(0.97f, 1.9f, 0.49f), _paint, StationNavigation.SolidLayer);
            Box("Printed oxide panel", pedestal, new Vector3(0f, 1.72f, -0.189f),
                new Vector3(0.88f, 0.29f, 0.07f), _cable);
            Label("КОНТУР " + number, pedestal, new Vector3(0f, 1.72f, -0.231f),
                0.048f, ReadColor("e5d2ac"));

            Transform handle = BuildHandle(pedestal, new Vector3(0f, 1.30f, -0.35f));
            Light signal = BuildSignal(pedestal, "R" + number + " Signal Lamp",
                new Vector3(0.31f, 1.51f, -0.20f), "add19e", out Renderer lens);

            StationDevice device = pedestal.gameObject.AddComponent<StationDevice>();
            device.SetUp(DeviceKind.Relay, hall, handle, signal, lens, null, door, null);
            _devices.Add(device);

            Label("ШЛЮЗ  /  " + number, parent, new Vector3(0f, 3.53f, 34.21f),
                0.11f, ReadColor("cbb792"));
            AddLight("Relay station bounce", pedestal, new Vector3(-0.15f, 3.6f, -0.93f),
                ReadColor("c8dbe0"), 5.8f, 7.6f);
        }

        private Transform BuildHandle(Transform pedestal, Vector3 contact)
        {
            Transform anchor = Group("Lever spindle", pedestal, contact);
            Box("Lever mounting shoe", anchor, new Vector3(0f, -0.17f, 0.15f),
                new Vector3(0.26f, 0.41f, 0.058f), _steel);
            Pipe("Forged lever", anchor, new Vector3(0f, -0.17f, 0.12f),
                new Vector3(0f, 0.08f, -0.08f), 0.033f, _rust);
            Pipe("Insulated handle", anchor, new Vector3(-0.11f, 0.072f, -0.075f),
                new Vector3(0.11f, 0.072f, -0.075f), 0.045f, _danger);
            return anchor;
        }

        private Light BuildSignal(Transform parent, string name, Vector3 position, string hex, out Renderer lens)
        {
            Transform rim = PlacePrimitive("Indicator bezel", PrimitiveType.Sphere, parent,
                position, new Vector3(0.128f, 0.128f, 0.076f), _steel);
            Transform lensShape = PlacePrimitive("Signal glass", PrimitiveType.Sphere, rim,
                new Vector3(0f, 0f, -0.36f), new Vector3(0.76f, 0.76f, 0.78f), _lens);
            lens = lensShape.GetComponent<MeshRenderer>();
            lens.shadowCastingMode = ShadowCastingMode.Off;
            return AddLight(name, parent, position + Vector3.back * 0.11f, ReadColor(hex), 0.014f, 1.8f);
        }

        private void BuildRadioRoom()
        {
            Transform room = Group("Emergency broadcast", _world, new Vector3(0f, 0f, 131.5f));
            BuildShaft(room, 8.8f, 12.0f, 4.8f);
            for (int face = -1; face <= 1; face += 2)
            {
                Box("Entry return wall", room, new Vector3(face * 3.47f, 2.42f, -5.88f),
                    new Vector3(1.86f, 4.84f, 0.42f), _damp, StationNavigation.SolidLayer);
            }

            Box("Receiving wall", room, new Vector3(0f, 2.42f, 5.90f),
                new Vector3(8.76f, 4.84f, 0.46f), _damp, StationNavigation.SolidLayer);
            InstallLamp(room, new Vector3(-2.2f, 4.22f, 1.42f), true);
            InstallLamp(room, new Vector3(2.13f, 4.22f, 3f), false);
            Transform transmitter = Group("Emergency Transmitter", room, new Vector3(0f, 0f, 0.85f));
            Box("Broadcast console", transmitter, new Vector3(0f, 0.93f, 0.1f),
                new Vector3(2.72f, 1.88f, 0.85f), _steel, StationNavigation.SolidLayer);
            Box("Face plate", transmitter, new Vector3(0f, 1.38f, -0.359f),
                new Vector3(2.53f, 0.69f, 0.10f), _paint);
            Box("Carrier screen", transmitter, new Vector3(0f, 1.72f, -0.412f),
                new Vector3(1.47f, 0.29f, 0.053f), _cable);
            Label("АВАРИЙНАЯ СВЯЗЬ", transmitter, new Vector3(0f, 1.72f, -0.445f),
                0.065f, ReadColor("bdcda7"));
            Transform handle = BuildHandle(transmitter, new Vector3(0f, 1.30f, -0.46f));
            Light signal = BuildSignal(transmitter, "Carrier Lamp",
                new Vector3(0.69f, 1.41f, -0.43f), "abd8a4", out Renderer lens);
            StationDevice device = transmitter.gameObject.AddComponent<StationDevice>();
            device.SetUp(DeviceKind.Transmitter, 2, handle, signal, lens, null, null, null);
            _devices.Add(device);

            for (int rack = -1; rack <= 1; rack += 2)
            {
                Transform terminal = Group("Line amplifiers", room, new Vector3(rack * 2.6f, 0f, 4.21f));
                Box("Black equipment rack", terminal, new Vector3(0f, 1.69f, 0f),
                    new Vector3(1.52f, 3.34f, 1.18f), _cable, StationNavigation.SolidLayer);
                for (int unit = 0; unit < 8; unit++)
                {
                    float y = 0.57f + unit * 0.315f;
                    Box("Rack faceplate", terminal, new Vector3(0f, y, -0.61f),
                        new Vector3(1.39f, 0.28f, 0.06f), _steel);
                    Box("Line status", terminal, new Vector3(rack * 0.48f, y, -0.652f),
                        new Vector3(0.053f, 0.029f, 0.027f), _cold);
                }
            }

            Label("ПОРТ 17", room, new Vector3(0f, 3.42f, 5.63f), 0.19f, ReadColor("c8bb91"));
            Label("ПЕРЕДАТЧИК АВАРИЙНОЙ СМЕНЫ", room, new Vector3(0f, 2.94f, 5.62f),
                0.063f, ReadColor("c8bb91"));
            AddMist(room, new Vector3(0f, 0.68f, 3.9f), new Vector2(8.1f, 1.44f), new Vector3(-19f, 0f, 0f), _mist);
        }
    }
}
