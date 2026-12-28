#if UNITY_WEBGL && !UNITY_EDITOR
using System;
using System.Runtime.InteropServices;
using UnityEngine;

namespace Gazon.Core
{
    /// <summary>
    /// Связь с браузерной частью (Assets/Plugins/WebGL/GazonWeb.jslib): она держит потолок кадров и пишет журнал, а отсюда
    /// узнаёт, что сейчас в игре. Есть только в WebGL-сборке. Как читать журнал — Docs/WebLog.md.
    /// </summary>
    public class WebRuntime : MonoBehaviour
    {
        private const float Period = 5f;
        private float next;

        [DllImport("__Internal")] private static extern void GazonWebStart(string info);
        [DllImport("__Internal")] private static extern void GazonWebFrameLimit(int fps);
        [DllImport("__Internal")] private static extern void GazonWebStatus(string text);
        [DllImport("__Internal")] private static extern void GazonWebLog(string text);

        public static void LimitFrames(int fps) => GazonWebFrameLimit(fps);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Begin()
        {
            GazonWebStart($"версия {Application.version} {Application.buildGUID} | {SystemInfo.graphicsDeviceName}");
            DontDestroyOnLoad(new GameObject("WebRuntime").AddComponent<WebRuntime>().gameObject);
            Application.logMessageReceived += (text, stack, type) =>
            {
                if (type == LogType.Exception || type == LogType.Error) GazonWebLog(text);
            };
        }

        private void Update()
        {
            if (Time.unscaledTime < next) return;
            next = Time.unscaledTime + Period;
            var game = GameManager.Instance;
            string where = game == null ? "загрузка" : $"{game.State}, день {game.Day}";
            GazonWebStatus($"{where} | графика {GameSettings.Graphics} | текстуры {Texture.currentTextureMemory / 1048576} МБ, C# {GC.GetTotalMemory(false) / 1048576} МБ");
        }
    }
}
#endif
