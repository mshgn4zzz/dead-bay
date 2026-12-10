using DeadBay.Domain;
using DeadBay.Infrastructure;
using UnityEditor;
using UnityEngine;

namespace DeadBay.Editor
{
    public partial class StationAuthoring
    {
        private const float HallWidth = 19.6f;
        private const float HallDepth = 35f;
        private const float RoofHeight = 5.6f;

        private void BuildHall(int hall)
        {
            float offset = hall * HallLength;
            string number = (hall + 1).ToString("00");
            Transform root = Group("Hall " + number, _world, Vector3.forward * offset);
            Transform shell = Group("Reinforced shell", root, Vector3.forward * (HallDepth * 0.5f));
            BuildShaft(shell, HallWidth, HallDepth, RoofHeight);
            float entryHalfWidth = 2.58f;
            if (hall == 0)
            {
                entryHalfWidth = 3.64f;
            }

            BuildBulkhead(root, 0.15f, entryHalfWidth);
            BuildHallPlacards(root, hall, entryHalfWidth);
            BuildBulkhead(root, HallDepth - 0.15f, 2.64f);
            Transform exit = BuildSluice(root, 34.8f);
            BuildPump(root, hall, number);
            BuildRelay(root, hall, number, exit);
            BuildGalleryRoutes(root, hall);
            BuildHallServices(root, hall);
            BuildValveRoute(root, hall);
            BuildIdentifyingProps(root, hall);
            BuildSteamVent(root, hall);
            BuildConnector(root, hall);
        }

        private void BuildBulkhead(Transform parent, float z, float openingHalfWidth)
        {
            float plateWidth = HallWidth * 0.5f - openingHalfWidth;
            float plateCenter = openingHalfWidth + plateWidth * 0.5f;
            for (int face = -1; face <= 1; face += 2)
            {
                Box("End wall", parent, new Vector3(face * plateCenter, RoofHeight * 0.5f, z),
                    new Vector3(plateWidth, RoofHeight, 0.51f), _damp, StationNavigation.SolidLayer);
                Box("Steel jamb", parent, new Vector3(face * openingHalfWidth, 1.65f, z),
                    new Vector3(0.23f, 3.3f, 0.82f), _steel);
            }

            Box("End wall lintel", parent, new Vector3(0f, RoofHeight - 1.08f, z),
                new Vector3(openingHalfWidth * 2f, 2.16f, 0.51f), _damp, StationNavigation.SolidLayer);
            Box("Doorway beam", parent, new Vector3(0f, 3.37f, z - 0.045f),
                new Vector3(openingHalfWidth * 2f + 0.47f, 0.36f, 0.85f), _steel);
        }

        private Transform BuildSluice(Transform parent, float z)
        {
            Transform door = Group("Counterweighted sluice", parent, new Vector3(0f, 0f, z));
            Box("Rising door collision", door, new Vector3(0f, 1.47f, 0f),
                new Vector3(5.3f, 2.98f, 0.30f), _steel, StationNavigation.SolidLayer);

            for (int panel = -2; panel <= 2; panel++)
            {
                float x = 0.99f * panel;
                Box("Embossed door panel", door, new Vector3(x, 1.51f, -0.19f),
                    new Vector3(0.85f, 2.27f, 0.09f), _paint);
                Box("Panel ridge", door, new Vector3(x - 0.46f, 1.47f, -0.21f),
                    new Vector3(0.07f, 2.64f, 0.10f), _steel);
            }

            Box("Sill warning", door, new Vector3(0f, 0.36f, -0.24f), new Vector3(5.16f, 0.31f, 0.045f), _danger);
            for (int stripe = -7; stripe <= 7; stripe++)
            {
                Transform hatch = Box("Sill chevron", door, new Vector3(stripe * 0.33f, 0.36f, -0.269f),
                    new Vector3(0.14f, 0.37f, 0.018f), _cable);
                hatch.localRotation = Quaternion.Euler(0f, 0f, -28f);
            }

            return door;
        }

        private void BuildGalleryRoutes(Transform root, int hall)
        {
            float grateHalf = 2.7f;
            bool isWet = hall != 0;
            Transform bridge = Group("Direct crossing", root, Vector3.zero);
            if (isWet)
            {
                BuildStandingWater(bridge, hall, grateHalf);
            }
            else
            {
                BuildGrate(bridge, grateHalf);
            }

            for (int lane = -1; lane <= 1; lane += 2)
            {
                float x = lane * 4.1f;
                BuildPartition(root, new Vector3(x, 0f, 11.4f), 12.7f, lane);
                BuildPartition(root, new Vector3(x, 0f, 23.8f), 9.0f, lane);
                AddWalkwayMark(root, new Vector3(lane * 6.7f, 0.011f, 9.5f), lane);
                AddWalkwayMark(root, new Vector3(lane * 6.7f, 0.011f, 22.1f), lane);
                for (int bend = 0; bend < 2; bend++)
                {
                    float obstacleX = lane * (5.45f + bend * 2.65f);
                    float obstacleZ = 11.8f + bend * 10.1f;
                    BuildMachine(root, new Vector3(obstacleX, 0f, obstacleZ), hall, bend);
                }
            }

            for (int seam = 0; seam < 7; seam++)
            {
                float z = 4f + seam * 4.2f;
                Box("Floor threshold", bridge, new Vector3(0f, 0.026f, z),
                    new Vector3(6.6f, 0.039f, 0.045f), _steel);
            }

            if (isWet == false)
            {
                BakeStationDecoration(bridge, "Intake Grate");
            }

            BuildMaintenanceBoard(root, new Vector3(-4.10f, 3.09f, 4.86f),
                "ОБХОД", "БЕТОН   /   ←");
        }

        private void BuildStandingWater(Transform bridge, int hall, float halfWidth)
        {
            Transform flood = Box("Floodwater", bridge, new Vector3(0f, 0.018f, 16.8f),
                new Vector3(halfWidth * 2f, 0.042f, 25.6f), _water, StationFloor.Layer);
            flood.gameObject.AddComponent<StationFloor>().SetKind(SurfaceKind.Water);
            for (int side = -1; side <= 1; side += 2)
            {
                Box("Flood lip", bridge, new Vector3(side * (halfWidth + 0.13f), 0.065f, 16.75f),
                    new Vector3(0.18f, 0.13f, 25.75f), _damp);
                for (int mark = 0; mark < 8; mark++)
                {
                    Box("Depth gauge stripe", bridge, new Vector3(side * (halfWidth + 0.13f), 0.132f, 5f + mark * 3f),
                        new Vector3(0.165f, 0.006f, 0.95f), _danger);
                }
            }

            float tintDepth = 1.1f;
            if (hall == 2)
            {
                tintDepth = 1.55f;
            }

            for (int patch = 0; patch < 5; patch++)
            {
                AddMist(bridge, new Vector3(Mathf.Sin(patch * 5f) * 1.05f, 0.58f, 6f + patch * 5f),
                    new Vector2(6.8f, tintDepth), new Vector3(-23f - patch * 3f, patch * 11f, 0f), _mist);
            }
        }

        private void BuildGrate(Transform bridge, float halfWidth)
        {
            Transform collision = Box("Grating tread", bridge, new Vector3(0f, 0.018f, 16.8f),
                new Vector3(halfWidth * 2f, 0.042f, 25.6f), _cable, StationFloor.Layer);
            collision.GetComponent<MeshRenderer>().enabled = false;
            collision.gameObject.AddComponent<StationFloor>().SetKind(SurfaceKind.Grate);
            Box("Drain sump", bridge, new Vector3(0f, 0.003f, 16.8f),
                new Vector3(halfWidth * 2f, 0.012f, 25.6f), _water);

            for (int bar = 0; bar < 113; bar++)
            {
                Box("Transverse rib", bridge, new Vector3(0f, 0.040f, 4.15f + bar * 0.226f),
                    new Vector3(5.43f, 0.055f, 0.056f), _steel);
            }

            for (int rail = -6; rail <= 6; rail++)
            {
                float x = rail * 0.447f;
                Box("Longitudinal rib", bridge, new Vector3(x, 0.036f, 16.8f),
                    new Vector3(0.043f, 0.056f, 25.68f), _rust);
            }
        }

        private void BuildPartition(Transform root, Vector3 position, float depth, int edge)
        {
            Transform partition = Group("Acoustic baffle", root, position);
            Box("Concrete baffle", partition, new Vector3(0f, 1.51f, 0f),
                new Vector3(0.53f, 3.02f, depth), _damp, StationNavigation.SolidLayer);
            Box("Steel cap", partition, new Vector3(0f, 3.04f, 0f),
                new Vector3(0.73f, 0.12f, depth + 0.08f), _steel);
            for (int frame = -1; frame <= 1; frame++)
            {
                float z = frame * (depth * 0.5f - 0.19f);
                Box("J-channel", partition, new Vector3(edge * 0.3f, 1.49f, z),
                    new Vector3(0.12f, 2.95f, 0.28f), _paint);
            }

            Box("Kick plate", partition, new Vector3(edge * 0.32f, 0.23f, 0f),
                new Vector3(0.13f, 0.46f, depth), _cable);
        }

        private void AddWalkwayMark(Transform root, Vector3 position, int side)
        {
            Transform mark = Group("Walkway chevron", root, position);
            for (int wing = -1; wing <= 1; wing += 2)
            {
                Transform stripe = Box("Faded arrow", mark, new Vector3(wing * 0.19f, 0f, 0f),
                    new Vector3(0.085f, 0.006f, 0.60f), _danger);
                stripe.localRotation = Quaternion.Euler(0f, side * wing * 43f, 0f);
            }
        }

        private void BuildMachine(Transform root, Vector3 position, int hall, int bend)
        {
            Transform plant = Group("Process equipment", root, position);
            Box("Foundation", plant, new Vector3(0f, 0.22f, 0f), new Vector3(1.7f, 0.44f, 3.2f),
                _damp, StationNavigation.SolidLayer);
            if (hall == 0)
            {
                Box("Pressure cabinet", plant, new Vector3(0f, 1.26f, 0f),
                    new Vector3(1.34f, 1.72f, 2.52f), _paint, StationNavigation.SolidLayer);
                for (int vent = -4; vent <= 4; vent++)
                {
                    Box("Vent", plant, new Vector3(0.69f, 1.39f, vent * 0.24f),
                        new Vector3(0.042f, 0.39f, 0.087f), _cable);
                }
            }
            else
            {
                float height = 2.15f + bend * 0.62f;
                PlacePrimitive("Filter tank", PrimitiveType.Cylinder, plant, new Vector3(0f, height * 0.5f, 0f),
                    new Vector3(1.39f, height * 0.5f, 1.39f), _paint, StationNavigation.SolidLayer);
                for (int band = 1; band < 4; band++)
                {
                    float y = height * band * 0.25f;
                    Pipe("Welded tank band", plant, new Vector3(0f, y - 0.035f, 0f),
                        new Vector3(0f, y + 0.035f, 0f), 0.72f, _steel);
                }

                BuildPipeWithJoints(plant, new Vector3(0f, height, 0f), new Vector3(0f, 4.71f, 0f),
                    0.18f, _rust, 1.2f);
                AddMist(plant, new Vector3(0.6f, height + 0.23f, 0f), new Vector2(2.4f, 3f),
                    new Vector3(-8f, 29f, -21f), _vapor);
            }
        }

        private void BuildHallServices(Transform root, int hall)
        {
            string number = (hall + 1).ToString("00");
            string label;
            switch (hall)
            {
                case 0:
                    label = "ВОДОЗАБОР";
                    break;
                case 1:
                    label = "ОТСТОЙНИК";
                    break;
                default:
                    label = "НАПОРНЫЙ КОЛЛЕКТОР";
                    break;
            }

            Box("Hall sign backplate", root, new Vector3(0f, 3.52f, -0.19f),
                new Vector3(5.32f, 0.47f, 0.12f), _steel);
            Label(number + "   " + label, root, new Vector3(0f, 3.52f, -0.256f), 0.12f, ReadColor("dfc297"));
            for (int bay = 0; bay < 5; bay++)
            {
                float z = 3.9f + 6.3f * bay;
                BuildPortal(root, z, 9.44f, 5.08f);
                InstallLamp(root, new Vector3(0.58f * (bay % 2), 4.94f, z + 0.15f), hall == 2 && bay % 3 == 2);
            }

            for (int side = -1; side <= 1; side += 2)
            {
                Transform pipes = Group("Wall service pipes", root, Vector3.zero);
                for (int line = 0; line < 3; line++)
                {
                    float x = side * (8.96f - line * 0.36f);
                    float y = 4.74f - line * 0.365f;
                    BuildPipeWithJoints(pipes, new Vector3(x, y, 0.42f), new Vector3(x, y, 34.67f),
                        0.10f + line * 0.038f, _rust, 3.85f);
                }

                BakeStationDecoration(pipes, $"Hall {hall + 1} Service {side}");
                AddLight("Maintenance alcove bounce", root, new Vector3(side * 7.5f, 2.60f, 15.6f),
                    ReadColor("d4a36a"), 4.6f, 9.4f);
                AddLight("Distant valve spill", root, new Vector3(side * 7.65f, 2.76f, 27.1f),
                    ReadColor("94b5aa"), 3.2f, 8.2f);
            }
        }

        private void BuildConnector(Transform root, int hall)
        {
            float length = HallLength - HallDepth;
            if (hall == 2)
            {
                length = 2.6f;
            }

            Transform connector = Group("Isolation passage", root, Vector3.forward * (HallDepth + length * 0.5f));
            BuildShaft(connector, 5.2f, length, 3.35f);
            InstallLamp(connector, new Vector3(0.35f, 3.02f, 0.28f), true);
            AddMist(connector, new Vector3(-0.15f, 0.48f, -0.16f), new Vector2(5.1f, 1.4f),
                new Vector3(-31f, 4f, 0f), _mist);
        }
    }
}
