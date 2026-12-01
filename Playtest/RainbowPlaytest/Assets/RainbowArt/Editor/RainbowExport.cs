// 전달용 패키지 내보내기 (batchmode: -executeMethod RainbowExport.Run, 환경변수 RAINBOW_PKG = 저장 경로)
using UnityEditor;
public static class RainbowExport
{
    public static void Run()
    {
        string path = System.Environment.GetEnvironmentVariable("RAINBOW_PKG");
        if (string.IsNullOrEmpty(path)) path = "RainbowArt.unitypackage";
        AssetDatabase.ExportPackage("Assets/RainbowArt", path, ExportPackageOptions.Recurse);
        UnityEngine.Debug.Log("[Rainbow] exported -> " + path);
    }
    // VNTG(무료, Unlicense)를 함께 전달할 때: 원본 GitHub 패키지의 PaletteEditor.cs 192줄 들여쓰기(줄바꿈 없는 공백)만 고친 판
    public static void RunVNTG()
    {
        string path = System.Environment.GetEnvironmentVariable("RAINBOW_PKG");
        AssetDatabase.ExportPackage("Assets/ColbyO", path, ExportPackageOptions.Recurse);
        UnityEngine.Debug.Log("[Rainbow] exported VNTG -> " + path);
    }
}
