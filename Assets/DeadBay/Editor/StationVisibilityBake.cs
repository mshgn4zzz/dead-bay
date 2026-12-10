using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DeadBay.Editor
{
    public class StationVisibilityBake
    {
        private const string ScenePath = "Assets/DeadBay/Scenes/DeadBay.unity";
        private const float BakeTimeoutSeconds = 180f;

        private readonly DateTime _deadline = DateTime.UtcNow.AddSeconds(BakeTimeoutSeconds);

        [MenuItem("Dead Bay/Bake Station Visibility")]
        public static void Bake()
        {
            EditorSceneManager.OpenScene(ScenePath);
            StaticOcclusionCulling.smallestOccluder = 2f;
            StaticOcclusionCulling.smallestHole = 0.3f;
            StaticOcclusionCulling.backfaceThreshold = 100f;
            if (StaticOcclusionCulling.Compute() == false)
            {
                throw new InvalidOperationException("The station visibility bake did not start.");
            }

            StationVisibilityBake bake = new StationVisibilityBake();
            EditorApplication.update += bake.OnUpdate;
        }

        private void OnUpdate()
        {
            if (StaticOcclusionCulling.isRunning)
            {
                if (DateTime.UtcNow >= _deadline)
                {
                    StaticOcclusionCulling.Cancel();
                    Finish(false, "Station occlusion bake timed out.");
                }

                return;
            }

            bool isSaved = EditorSceneManager.SaveOpenScenes();
            const string DataPath = "Assets/DeadBay/Scenes/DeadBay/OcclusionCullingData.asset";
            System.IO.FileInfo data = new System.IO.FileInfo(DataPath);
            bool isBaked = data.Exists && data.Length > 0;
            if (isSaved == false || isBaked == false)
            {
                Finish(false, "Unity could not save the station occlusion bake.");
                return;
            }

            Finish(true, $"Station occlusion asset: {data.Length} bytes.");
        }

        private void Finish(bool isSuccessful, string message)
        {
            EditorApplication.update -= OnUpdate;
            if (isSuccessful)
            {
                Debug.Log(message);
            }
            else
            {
                Debug.LogError(message);
            }

            if (UnityEngine.Application.isBatchMode)
            {
                if (isSuccessful)
                {
                    EditorApplication.Exit(0);
                }
                else
                {
                    EditorApplication.Exit(1);
                }
            }
        }
    }
}
