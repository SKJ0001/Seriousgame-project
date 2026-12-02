using UnityEngine;

namespace Rainbow.Playtest
{
    public class PerformanceBudget : MonoBehaviour
    {
        [SerializeField] int outputWidth = 1280, outputHeight = 720, framesPerSecond = 30;
        int previousVSync, previousTarget;
        void Awake()
        {
            previousVSync = QualitySettings.vSyncCount; previousTarget = Application.targetFrameRate;
            ApplyFrameRate();
#if !UNITY_EDITOR
            Screen.SetResolution(outputWidth, outputHeight, FullScreenMode.FullScreenWindow);
#endif
        }
        void OnApplicationFocus(bool focused) { if (focused) ApplyFrameRate(); }
        void ApplyFrameRate()
        {
            Application.targetFrameRate = framesPerSecond;
            QualitySettings.vSyncCount = Mathf.Clamp(Mathf.RoundToInt((float)Screen.currentResolution.refreshRateRatio.value / framesPerSecond), 1, 4);
        }
        void OnDestroy()
        {
#if UNITY_EDITOR
            QualitySettings.vSyncCount = previousVSync; Application.targetFrameRate = previousTarget;
#endif
        }
    }
}
