using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace WitchMendokusai.EditorTools
{
    /// <summary>
    /// TASK-WM-197 — 노트북 빌드머신용 플레이어 빌드 CLI 진입점.
    ///
    /// 데스크톱에서 빌드를 돌리면 작업이 막히고 성능을 다 먹으므로, 빌드는 노트북
    /// self-hosted runner (masca 사용자 세션) 에서 돈다. 본 클래스가 그 runner 가
    /// 호출하는 유일한 진입점이다.
    ///
    /// 역할 분담: **무엇을 만들지**만 여기서 정한다.
    ///   - 어떤 플랫폼이 있고 무엇이 어디에 들어가면 안 되는가 = <see cref="WMPlatform"/> 표
    ///   - 그 표와 프로젝트 실제 설정이 맞는지 = <see cref="WMBuildManager"/> 검사
    /// <see cref="BootSmokeBuilder"/> 와도 분리: 저쪽은 *부팅 회귀 게이트*용 스모크 exe.
    ///
    /// CLI:
    ///   Unity -quit -batchmode -nographics -projectPath . -logFile &lt;log&gt;
    ///         -executeMethod WitchMendokusai.EditorTools.WMBuilder.BuildFromCLI
    ///         -wmTarget windows|android|macos|linux|ios   (생략 = windows)
    ///         -wmOut &lt;산출 경로&gt;     (생략 = Build/Player/&lt;플랫폼 기본 파일명&gt;)
    ///         -wmDev                   (박히면 Development 빌드)
    ///         -wmVersion 0.1.2         (생략 = ProjectSettings 값 유지)
    ///         -wmBuildNumber 42        (안드로이드 versionCode / iOS buildNumber — CI 실행 번호)
    ///         -wmCommit abc12345       (버전 문자열 뒤에 붙는 커밋 표식)
    ///         -wmReport &lt;json 경로&gt;  (빌드 요약 JSON — CI 가 파싱)
    ///
    /// 종료코드 = 빌드 성패 (0/1). batchmode 가 아니면 Exit 하지 않는다.
    /// </summary>
    public static class WMBuilder
    {
        private const string OUTPUT_DIR_REL = "Build/Player";

        [MenuItem("WM/Build/Player (Release)")]
        private static void BuildReleaseMenu()
        {
            RunMenuBuild(WMPlatform.Find("windows"), false);
        }

        [MenuItem("WM/Build/Player (Development)")]
        private static void BuildDevelopmentMenu()
        {
            RunMenuBuild(WMPlatform.Find("windows"), true);
        }

        [MenuItem("WM/Build/Android APK (Development)")]
        private static void BuildAndroidMenu()
        {
            RunMenuBuild(WMPlatform.Find("android"), true);
        }

        private static void RunMenuBuild(WMPlatform platform, bool development)
        {
            string outPath = DefaultOutputPath(platform);
            BuildSummary summary = Build(outPath, development, platform, out string detail);
            if (summary.result == BuildResult.Succeeded)
            {
                Debug.Log($"[WM-BUILD] OK → {outPath}\n{detail}");
                EditorUtility.RevealInFinder(outPath);
            }
            else
            {
                Debug.LogError($"[WM-BUILD] FAILED\n{detail}");
            }
        }

        // 산출 파일명은 플랫폼 표가 정한다 (확장자가 어긋나면 빌드가 통째로 실패한다).
        private static string DefaultOutputPath(WMPlatform platform)
        {
            return Path.Combine(ProjectRoot(), OUTPUT_DIR_REL, platform.OutputFileName);
        }

        // Unity -executeMethod 진입점 (batchmode). 종료코드로 빌드 성패 전달.
        public static void BuildFromCLI()
        {
            bool development = HasFlag("-wmDev");
            string version = ArgValue("-wmVersion");
            string reportPath = ArgValue("-wmReport");
            WMPlatform platform = WMPlatform.Find(ArgValue("-wmTarget"));

            string outPath = ArgValue("-wmOut");
            if (string.IsNullOrEmpty(outPath))
            {
                outPath = DefaultOutputPath(platform);
            }

            if (string.IsNullOrEmpty(version) == false)
            {
                PlayerSettings.bundleVersion = version;
                Debug.Log($"[WM-BUILD] bundleVersion → {version}");
            }

            // 산출물이 자기가 어느 빌드인지 말할 수 있게 (폰에 여러 개 깔릴 때 구분).
            int buildNumber = 0;
            int.TryParse(ArgValue("-wmBuildNumber"), out buildNumber);
            WMBuildManager.ApplyBuildIdentity(buildNumber, ArgValue("-wmCommit"));

            BuildSummary summary;
            string detail;
            bool succeeded;
            try
            {
                summary = Build(outPath, development, platform, out detail);
                succeeded = summary.result == BuildResult.Succeeded;
            }
            catch (Exception exception)
            {
                summary = default;
                detail = exception.ToString();
                succeeded = false;
            }

            if (succeeded)
            {
                Debug.Log($"[WM-BUILD] OK → {outPath}\n{detail}");
            }
            else
            {
                Debug.LogError($"[WM-BUILD] FAILED\n{detail}");
            }

            if (string.IsNullOrEmpty(reportPath) == false)
            {
                WriteReport(reportPath, outPath, development, platform, summary, succeeded);
            }

            if (Application.isBatchMode)
            {
                EditorApplication.Exit(succeeded ? 0 : 1);
            }
        }

        private static BuildSummary Build(string outPath, bool development, WMPlatform platform, out string detail)
        {
            string[] scenes = EditorBuildSettings.scenes
                .Where(scene => scene.enabled)
                .Select(scene => scene.path)
                .ToArray();

            if (scenes.Length == 0)
            {
                detail = "EditorBuildSettings 에 enabled 씬 0 — 부팅 씬(scene 0)부터 등록 필요.";
                return default;
            }

            string directory = Path.GetDirectoryName(outPath);
            if (string.IsNullOrEmpty(directory) == false && Directory.Exists(directory) == false)
            {
                Directory.CreateDirectory(directory);
            }

            BuildPlayerOptions playerOptions = CreatePlayerOptions(scenes, outPath, platform.Target, development);

            // 구성 검사 먼저 — 어긋나면 30분짜리 빌드를 태우기 전에 여기서 멈춘다.
            // 빌드 매니저는 프로젝트 상태를 바꾸지 않는다(검사만).
            WMBuildManager.Validate(platform);
            WMBuildManager.ApplyOutputSettings(platform, development);

            // 빌드 전 활성 플랫폼 맞춤
            // - Addressables 경로 변수 [BuildTarget] 은 활성 플랫폼 기준
            // - 어긋나면 번들은 aa/Android, 카탈로그는 StandaloneWindows64 경로 (2026-11-17 폰 실기, 시작 버튼 무반응)
            if (EnsureActiveTarget(platform, out string switchError) == false)
            {
                detail = switchError;
                return default;
            }

            BuildReport report = BuildPipeline.BuildPlayer(playerOptions);
            BuildSummary summary = report.summary;

            StringBuilder builder = new StringBuilder();
            builder.AppendLine($"result={summary.result} scenes={scenes.Length} dev={development} target={platform.Key}");
            builder.AppendLine($"version={PlayerSettings.bundleVersion} size={summary.totalSize}B time={summary.totalTime}");
            builder.AppendLine($"errors={summary.totalErrors} warnings={summary.totalWarnings}");
            AppendFailedSteps(builder, report);
            detail = builder.ToString();
            return summary;
        }

        internal static BuildPlayerOptions CreatePlayerOptions(string[] scenes, string outPath, BuildTarget target, bool development)
        {
            return new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = outPath,
                target = target,
                targetGroup = BuildPipeline.GetBuildTargetGroup(target),
                options = development ? BuildOptions.Development : BuildOptions.None,
                // Unity 7에서 사라진 DEVELOPMENT_BUILD 대신 FMOD 로깅 DLL 패키징과 컴파일을 일치
                extraScriptingDefines = development ? new[] { "FMOD_LOGGING" } : Array.Empty<string>(),
            };
        }

        private static bool EnsureActiveTarget(WMPlatform platform, out string error)
        {
            error = null;
            BuildTarget target = platform.Target;
            if (EditorUserBuildSettings.activeBuildTarget == target)
            {
                return true;
            }

            BuildTargetGroup group = BuildPipeline.GetBuildTargetGroup(target);
            BuildTarget before = EditorUserBuildSettings.activeBuildTarget;
            Debug.Log($"[WM-BUILD] 활성 플랫폼 전환 {before} → {target}");
            if (EditorUserBuildSettings.SwitchActiveBuildTarget(group, target) == false
                || EditorUserBuildSettings.activeBuildTarget != target)
            {
                error = $"활성 플랫폼을 {target} 로 바꾸지 못했다 (현재 {EditorUserBuildSettings.activeBuildTarget}). "
                    + "Addressables 카탈로그가 다른 플랫폼 경로를 가리키므로 빌드하지 않는다.";
                return false;
            }
            return true;
        }

        // 실패 시 어느 step 의 어떤 메시지인지 로그에 남긴다 (CI 로그만 보고 원인 추적).
        private static void AppendFailedSteps(StringBuilder builder, BuildReport report)
        {
            foreach (BuildStep step in report.steps)
            {
                List<BuildStepMessage> problems = step.messages
                    .Where(message => message.type == LogType.Error || message.type == LogType.Exception)
                    .ToList();
                if (problems.Count == 0)
                {
                    continue;
                }

                builder.AppendLine($"--- step: {step.name} ---");
                foreach (BuildStepMessage problem in problems)
                {
                    builder.AppendLine($"  [{problem.type}] {problem.content}");
                }
            }
        }

        private static void WriteReport(string reportPath, string outPath, bool development, WMPlatform platform, BuildSummary summary, bool succeeded)
        {
            try
            {
                string directory = Path.GetDirectoryName(reportPath);
                if (string.IsNullOrEmpty(directory) == false && Directory.Exists(directory) == false)
                {
                    Directory.CreateDirectory(directory);
                }

                long sizeBytes = 0;
                if (File.Exists(outPath))
                {
                    sizeBytes = new FileInfo(outPath).Length;
                }

                BuildReportJson json = new BuildReportJson
                {
                    succeeded = succeeded,
                    result = summary.result.ToString(),
                    outPath = outPath.Replace('\\', '/'),
                    version = PlayerSettings.bundleVersion,
                    target = platform.Key,
                    development = (summary.options & BuildOptions.Development) != 0,
                    buildOptions = (int)summary.options,
                    scriptDebugging = (summary.options & BuildOptions.AllowDebugging) != 0,
                    profilerAutoconnect = (summary.options & BuildOptions.ConnectWithProfiler) != 0,
                    totalSizeBytes = (long)summary.totalSize,
                    exeSizeBytes = sizeBytes,
                    totalSeconds = summary.totalTime.TotalSeconds,
                    errors = (int)summary.totalErrors,
                    warnings = (int)summary.totalWarnings,
                    finishedAtUtc = DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture),
                };

                File.WriteAllText(reportPath, JsonUtility.ToJson(json, true), Encoding.UTF8);
                Debug.Log($"[WM-BUILD] report → {reportPath}");
            }
            catch (Exception exception)
            {
                // 리포트 실패가 빌드 성패를 뒤집지 않는다 — 로그만 남긴다.
                Debug.LogWarning($"[WM-BUILD] report 쓰기 실패: {exception.Message}");
            }
        }

        [Serializable]
        private struct BuildReportJson
        {
            public bool succeeded;
            public string result;
            public string outPath;
            public string version;
            public string target;
            public bool development;
            public int buildOptions;
            public bool scriptDebugging;
            public bool profilerAutoconnect;
            public long totalSizeBytes;
            public long exeSizeBytes;
            public double totalSeconds;
            public int errors;
            public int warnings;
            public string finishedAtUtc;
        }

        private static string ProjectRoot()
        {
            // Application.dataPath = <project>/Assets
            return Directory.GetParent(Application.dataPath).FullName;
        }


        private static bool HasFlag(string key)
        {
            return Environment.GetCommandLineArgs()
                .Any(argument => string.Equals(argument, key, StringComparison.Ordinal));
        }

        private static string ArgValue(string key)
        {
            string[] arguments = Environment.GetCommandLineArgs();
            for (int i = 0; i < arguments.Length - 1; i++)
            {
                if (string.Equals(arguments[i], key, StringComparison.Ordinal))
                {
                    return arguments[i + 1];
                }
            }
            return null;
        }
    }
}
