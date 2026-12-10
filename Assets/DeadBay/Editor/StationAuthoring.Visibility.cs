using DeadBay.Infrastructure;
using UnityEditor;
using UnityEngine;

namespace DeadBay.Editor
{
    public partial class StationAuthoring
    {
        private void BuildVisibilityVolume()
        {
            OcclusionArea volume = Group("Station visibility volume", _world, Vector3.zero)
                .gameObject.AddComponent<OcclusionArea>();
            volume.center = new Vector3(0f, 2.8f, 58f);
            volume.size = new Vector3(23f, 7.5f, 151f);

            foreach (MeshFilter filter in _world.GetComponentsInChildren<MeshFilter>())
            {
                string path = AssetDatabase.GetAssetPath(filter.sharedMesh);
                if (path.StartsWith(Root + "/Art/Set Dressing/", System.StringComparison.Ordinal))
                {
                    GameObjectUtility.SetStaticEditorFlags(filter.gameObject, StaticEditorFlags.OccludeeStatic);
                }
            }
        }

        private static void MarkVisibility(Transform instance, int layer)
        {
            if (layer != StationNavigation.SolidLayer && layer != StationFloor.Layer)
            {
                return;
            }

            switch (instance.name)
            {
                case "Concrete baffle":
                case "End wall":
                case "End wall lintel":
                case "Retaining wall":
                case "Soffit":
                case "Slab":
                    StaticEditorFlags flags = StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic;
                    GameObjectUtility.SetStaticEditorFlags(instance.gameObject, flags);
                    break;
            }
        }
    }
}
