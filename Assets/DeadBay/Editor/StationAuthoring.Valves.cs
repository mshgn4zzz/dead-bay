using DeadBay.Infrastructure;
using UnityEngine;

namespace DeadBay.Editor
{
    public partial class StationAuthoring
    {
        private const float ValveMountX = 7.75f;
        private const float ValveWheelHeight = 1.30f;
        private const float ValveWheelDepth = -0.45f;
        private const float ValveRimTube = 0.024f;

        private static Vector3 GetValveWheelPoint(float angle, float radius)
        {
            return new Vector3(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius, 0f);
        }

        private void BuildValveRoute(Transform root, int hall)
        {
            switch (hall)
            {
                case 0:
                    BuildInlineValve(root, hall, 0, 1, 8.20f, "Забор");
                    BuildInlineValve(root, hall, 1, -1, 27.70f, "Обратная линия");
                    break;

                case 1:
                    BuildInlineValve(root, hall, 0, 1, 26.80f, "Перелив");
                    BuildInlineValve(root, hall, 1, -1, 8.45f, "Дренаж");
                    BuildInlineValve(root, hall, 2, -1, 27.15f, "Рециркуляция");
                    break;

                case 2:
                    BuildInlineValve(root, hall, 0, -1, 24.50f, "Обратка");
                    BuildInlineValve(root, hall, 1, 1, 7.80f, "Сброс");
                    BuildInlineValve(root, hall, 2, 1, 28.70f, "Напор");
                    break;

                default:
                    throw new System.ArgumentOutOfRangeException(nameof(hall));
            }
        }

        private void BuildInlineValve(Transform root, int hall, int order, int side, float depth, string title)
        {
            string tag = $"V{hall + 1}{order + 1}";
            Vector3 position = new(side * ValveMountX, 0f, depth);
            Transform station = Group($"Isolation valve {tag} — {title}", root, position);
            station.localRotation = Quaternion.Euler(0f, 90f * side, 0f);

            BuildValveRiser(station, hall);
            Transform wheel = BuildValveWheel(station, hall, order);
            BuildValvePlaque(station, order, title);

            Box("Conduit bracket", station, new Vector3(0.27f, 1.88f, 0.18f),
                new Vector3(0.46f, 0.08f, 0.18f), _steel);
            Box("Indicator back box", station, new Vector3(0.39f, 1.88f, 0.086f),
                new Vector3(0.174f, 0.17f, 0.101f), _cable);
            Light signal = BuildSignal(station, tag + " Signal Lamp",
                new Vector3(0.39f, 1.88f, 0.022f), "ffb570", out Renderer lens);
            AddLight("Valve inspection spill", station, new Vector3(0.16f, 2.31f, -0.57f),
                ReadColor("f3bb79"), 1.25f, 3.35f);

            StationDevice device = station.gameObject.AddComponent<StationDevice>();
            string objective = $"Откройте «{title}»";
            device.SetUp(DeviceKind.Valve, hall, wheel, signal, lens, null, null, null, order, objective);
            _devices.Add(device);
        }

        private void BuildValveRiser(Transform station, int hall)
        {
            float riserRadius = 0.13f + hall * 0.025f;
            float riserHeight = 3.21f + hall * 0.17f;
            Vector3 basePoint = new(0f, 0.17f, 0.33f);
            Vector3 shoulder = new(0f, riserHeight, 0.33f);

            Box("Valve foundation", station, new Vector3(0f, 0.085f, 0.39f),
                new Vector3(0.83f, 0.17f, 0.66f), _damp, StationNavigation.SolidLayer);
            Box("Valve casting collision", station, new Vector3(0f, 1.12f, 0.41f),
                new Vector3(0.41f, 1.91f, 0.32f), _rust, StationNavigation.SolidLayer);
            Pipe("Valve standpipe", station, basePoint, shoulder, riserRadius, _rust);
            Pipe("Return into wall", station, shoulder, new Vector3(0f, riserHeight, 2.02f), riserRadius, _steel);
            PlacePrimitive("Cast return elbow", PrimitiveType.Sphere, station, shoulder,
                Vector3.one * (riserRadius * 2f), _rust);

            for (int band = 0; band < 3; band++)
            {
                Vector3 collar = new(0f, 0.47f + band * 1.03f, 0.33f);
                Pipe("Standpipe flange", station, collar - Vector3.up * 0.045f, collar + Vector3.up * 0.045f,
                    riserRadius + 0.049f, _steel);
            }

            Vector3 neck = new(0f, ValveWheelHeight, 0f);
            Pipe("Valve bonnet", station, neck + Vector3.forward * 0.34f, neck - Vector3.forward * 0.16f,
                riserRadius + 0.041f, _steel);
            Pipe("Stem packing gland", station, neck - Vector3.forward * 0.19f, neck - Vector3.forward * 0.29f,
                0.091f, _rust);
            Pipe("Stem pin", station, neck - Vector3.forward * 0.27f, neck - Vector3.forward * 0.51f,
                0.039f, _steel);

            for (int bolt = 0; bolt < 6; bolt++)
            {
                float angle = bolt * Mathf.PI / 3f;
                Vector3 point = neck + new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * (riserRadius + 0.018f);
                Pipe("Bonnet bolt", station, point - Vector3.forward * 0.19f, point - Vector3.forward * 0.148f,
                    0.021f, _cable);
            }
        }

        private Transform BuildValveWheel(Transform station, int hall, int order)
        {
            Transform wheel = Group("Valve wheel", station, new Vector3(0f, ValveWheelHeight, ValveWheelDepth));
            float radius = 0.236f + order * 0.022f + hall * 0.028f;
            int edgeCount = 18 - 2 * ((hall + order) % 3);
            int spokeCount = 3 + (hall * 2 + order) % 3;
            float angleStep = Mathf.PI * 2f / edgeCount;
            float spokeStep = Mathf.PI * 2f / spokeCount;

            for (int edge = 0; edge < edgeCount; edge++)
            {
                Vector3 start = GetValveWheelPoint(edge * angleStep, radius);
                Vector3 end = GetValveWheelPoint((edge + 1) * angleStep, radius);
                Pipe("Handwheel rim", wheel, start, end, ValveRimTube, _danger);
            }

            for (int spoke = 0; spoke < spokeCount; spoke++)
            {
                float angle = spoke * spokeStep + order * 0.18f;
                Pipe("Handwheel spoke", wheel, Vector3.zero, GetValveWheelPoint(angle, radius),
                    0.018f + hall * 0.003f, _rust);
            }

            Pipe("Handwheel hub", wheel, Vector3.back * 0.071f, Vector3.forward * 0.049f, 0.072f, _steel);
            Pipe("Lock nut", wheel, Vector3.back * 0.095f, Vector3.back * 0.061f, 0.048f, _cable);
            Vector3 witness = GetValveWheelPoint(0.8f, radius - 0.008f) + Vector3.back * 0.021f;
            Transform mark = Box("Handwheel index mark", wheel, witness, new Vector3(0.04f, 0.058f, 0.014f), _steel);
            mark.localRotation = Quaternion.Euler(0f, 0f, -45f);
            return wheel;
        }

        private void BuildValvePlaque(Transform station, int order, string title)
        {
            Transform plaque = Group("Valve sequence plate", station, new Vector3(-0.15f, 1.88f, 0.14f));
            Box("Plate bracket", plaque, new Vector3(0f, 0f, 0.18f), new Vector3(0.57f, 0.13f, 0.37f), _steel);
            Box("Enamel number plate", plaque, Vector3.zero, new Vector3(0.69f, 0.40f, 0.061f), _cable);

            for (int edge = -1; edge <= 1; edge += 2)
            {
                float x = edge * 0.244f;
                Vector3 bolt = new(x, 0f, -0.031f);
                Pipe("Plate rivet", plaque, bolt, bolt + Vector3.back * 0.021f, 0.018f, _steel);
            }

            Label(title, plaque, new Vector3(0f, 0.139f, -0.037f), 0.021f, ReadColor("e9cf9e"));
            Transform digit = Group("Raised sequence numeral", plaque, new Vector3(-0.06f, -0.031f, -0.04f));
            BuildValveNumeral(digit, order);
            for (int stripe = 0; stripe <= order; stripe++)
            {
                Box("Valve order tally", plaque, new Vector3(0.12f + stripe * 0.027f, -0.028f, -0.039f),
                    new Vector3(0.014f, 0.12f, 0.009f), _danger);
            }
        }

        private void BuildValveNumeral(Transform digit, int order)
        {
            const int Upper = 1 << 0;
            const int UpperRight = 1 << 1;
            const int LowerRight = 1 << 2;
            const int Lower = 1 << 3;
            const int LowerLeft = 1 << 4;
            const int Middle = 1 << 5;

            int mask;
            switch (order)
            {
                case 0:
                    mask = UpperRight | LowerRight;
                    digit.localPosition += Vector3.left * 0.055f;
                    break;

                case 1:
                    mask = Upper | UpperRight | Middle | LowerLeft | Lower;
                    break;

                case 2:
                    mask = Upper | UpperRight | Middle | LowerRight | Lower;
                    break;

                default:
                    throw new System.ArgumentOutOfRangeException(nameof(order));
            }

            if ((mask & Upper) != 0)
            {
                Box("Upper stroke", digit, Vector3.up * 0.112f, new Vector3(0.108f, 0.021f, 0.01f), _danger);
            }

            if ((mask & Middle) != 0)
            {
                Box("Middle stroke", digit, Vector3.zero, new Vector3(0.108f, 0.021f, 0.01f), _danger);
            }

            if ((mask & Lower) != 0)
            {
                Box("Lower stroke", digit, Vector3.down * 0.112f, new Vector3(0.108f, 0.021f, 0.01f), _danger);
            }

            Vector3 upright = new(0.021f, 0.096f, 0.01f);
            if ((mask & UpperRight) != 0)
            {
                Box("Upper right stroke", digit, new Vector3(0.062f, 0.057f, 0f), upright, _danger);
            }

            if ((mask & LowerRight) != 0)
            {
                Box("Lower right stroke", digit, new Vector3(0.062f, -0.057f, 0f), upright, _danger);
            }

            if ((mask & LowerLeft) != 0)
            {
                Box("Lower left stroke", digit, new Vector3(-0.062f, -0.057f, 0f), upright, _danger);
            }
        }
    }
}
