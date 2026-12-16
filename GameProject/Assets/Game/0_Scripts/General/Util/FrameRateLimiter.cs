using UnityEngine;

//노트북 발열 방지: 프레임 제한 (vSync는 고주사율 화면에서 주사율까지 올라가므로 끄고 고정값 사용)
public static class FrameRateLimiter
{
    private const int TargetFrameRate = 60;

    [RuntimeInitializeOnLoadMethod]
    private static void Apply()
    {
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = TargetFrameRate;
    }
}
