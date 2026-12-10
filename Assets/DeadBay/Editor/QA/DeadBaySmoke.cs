using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using EngineApplication = UnityEngine.Application;

namespace DeadBay.Editor.QA
{
    public static class DeadBaySmoke
    {
        public const string ScenePath = "Assets/DeadBay/Scenes/DeadBay.unity";
        public const string ArmedSessionKey = "DeadBay.QA.Armed";
        public const string CaptureSessionKey = "DeadBay.QA.CaptureDirectory";

        public static void Run()
        {
            if (EngineApplication.isBatchMode == false)
            {
                throw new InvalidOperationException("Launch the smoke scenario in a separate batch-mode editor.");
            }

            try
            {
                EditorSceneManager.OpenScene(ScenePath);
                SessionState.SetString(CaptureSessionKey, ReadCaptureDirectory(Environment.GetCommandLineArgs()));
                SessionState.SetBool(ArmedSessionKey, true);
                Resume();
                EditorApplication.EnterPlaymode();
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                EditorApplication.Exit(1);
            }
        }

        [InitializeOnLoadMethod]
        private static void Resume()
        {
            if (EngineApplication.isBatchMode && SessionState.GetBool(ArmedSessionKey, false))
            {
                DeadBaySmokeRun scenario = new DeadBaySmokeRun(SessionState.GetString(CaptureSessionKey, ""));
                scenario.Start();
            }
        }

        private static string ReadCaptureDirectory(string[] arguments)
        {
            int optionIndex = Array.IndexOf(arguments, "-deadBayCaptures");
            if (optionIndex < 0)
            {
                return "";
            }

            if (optionIndex + 1 == arguments.Length)
            {
                throw new ArgumentException("-deadBayCaptures requires an output directory.");
            }

            return arguments[optionIndex + 1];
        }
    }
}
