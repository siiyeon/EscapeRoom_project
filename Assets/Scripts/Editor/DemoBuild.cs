using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// 중간전시용 실행파일 빌드: 게임 제목 "아무도 듣지 않았다", 아이콘 GameIcon.png, 전체화면,
/// 빌드 설정의 첫 씬(프롤로그 튜토리얼)부터 시작한다.
/// 메뉴 [Build > 중간전시 빌드] 또는 명령줄 -executeMethod DemoBuild.Build 로 실행.
/// </summary>
public static class DemoBuild
{
    public const string GameTitle = "아무도 듣지 않았다";
    const string IconPath = "Assets/Art/Icon/GameIcon.png";
    const string OutputDir = "Builds/MidtermDemo";
    const string ExeName = "NobodyListened.exe"; // 실행파일 이름은 영문 (한글 경로 문제 방지). 창 제목/바로가기는 한글.

    [MenuItem("Build/중간전시 빌드 (아무도 듣지 않았다)")]
    public static void Build()
    {
        PlayerSettings.productName = GameTitle;
        PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
        PlayerSettings.defaultIsNativeResolution = true;
        PlayerSettings.runInBackground = false;
        PlayerSettings.usePlayerLog = true;

        // 아이콘: 압축 없이 읽을 수 있게 가져와서 모든 크기에 사용
        var importer = AssetImporter.GetAtPath(IconPath) as TextureImporter;
        if (importer != null)
        {
            importer.textureType = TextureImporterType.Default;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.mipmapEnabled = false;
            importer.isReadable = true;
            importer.SaveAndReimport();
        }
        var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
        if (icon != null)
        {
            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
            int count = PlayerSettings.GetIconSizes(NamedBuildTarget.Standalone, IconKind.Any).Length;
            PlayerSettings.SetIcons(NamedBuildTarget.Standalone, Enumerable.Repeat(icon, count).ToArray(), IconKind.Any);
        }
        else Debug.LogWarning("[DemoBuild] 아이콘을 찾지 못했습니다: " + IconPath);
        AssetDatabase.SaveAssets();

        string[] scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
        Directory.CreateDirectory(OutputDir);
        var options = new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = Path.Combine(OutputDir, ExeName),
            target = BuildTarget.StandaloneWindows64,
            targetGroup = BuildTargetGroup.Standalone,
            options = BuildOptions.None,
        };
        BuildReport report = BuildPipeline.BuildPlayer(options);
        BuildSummary summary = report.summary;
        Debug.Log($"[DemoBuild] 결과: {summary.result}, 크기 {summary.totalSize / (1024 * 1024)} MB, 오류 {summary.totalErrors}개 → {Path.GetFullPath(options.locationPathName)}");

        if (Application.isBatchMode) EditorApplication.Exit(summary.result == BuildResult.Succeeded ? 0 : 1);
        else if (summary.result == BuildResult.Succeeded) EditorUtility.RevealInFinder(options.locationPathName);
    }
}
