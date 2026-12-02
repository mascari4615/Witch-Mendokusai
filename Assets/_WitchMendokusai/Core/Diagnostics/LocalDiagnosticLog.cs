using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

namespace WitchMendokusai
{
    /// <summary>
    /// 로컬 진단 로그 회전 보존기 및 사용자 수동 전달 도우미
    /// 원격 서버 자동 전송 없이 `Application.persistentDataPath/logs` 아래에만 세션 로그를 기록함
    /// 사용자가 설정창이나 진단 도구에서 폴더를 열어 메일 등으로 직접 첨부해 전달하는 방식
    /// </summary>
    public sealed class LocalDiagnosticLog : MonoBehaviour
    {
        public const string LOG_FOLDER_NAME = "logs";

        private const string SETTINGS_RESOURCE = nameof(DeviceLogSettings);
        private const string LOG_TAG_PREFIX = "[LocalDiagnosticLog]";
        private const long DEFAULT_SNAPSHOT_MAX_BYTES = 16L * 1024L * 1024L;

        private static bool _installed;
        private static LocalDiagnosticLog _live;

        /// <summary>로컬 진단 로그 폴더 절대 경로</summary>
        public static string LogDirectoryPath =>
            Path.Combine(Application.persistentDataPath, LOG_FOLDER_NAME);

        /// <summary>현재 실행 세션의 로그 파일 경로 (비활성 시 가장 최근 세션 파일 경로, 없으면 빈 문자열)</summary>
        public static string CurrentLogFilePath
        {
            get
            {
                if (_live != null && _live._spool != null)
                {
                    return _live._spool.LogPath;
                }
                return DeviceLogSpool.FindLatestSessionLogPath(LogDirectoryPath);
            }
        }

        /// <summary>화면 표시기(`BuildStampOverlay`)용 로컬 로그 기록 상태 한 줄</summary>
        public static string StatusLine()
        {
            if (_live == null || _live._buffer == null || _live._spool == null)
            {
                return DeviceLogStatus.OffLine();
            }
            return DeviceLogStatus.Line(
                _live._writtenLines,
                _live._buffer.Count,
                _live._writeFailed,
                _live._capReached);
        }

        /// <summary>
        /// 수동 제보용 로컬 로그 폴더 준비(남은 버퍼 즉시 기록 + Player.log 최신 사본 갱신) 후 폴더 경로 반환
        /// </summary>
        public static string PrepareManualDeliveryDirectory()
        {
            string directory = LogDirectoryPath;
            Directory.CreateDirectory(directory);

            long maxBytes = DEFAULT_SNAPSHOT_MAX_BYTES;
            if (_live != null)
            {
                _live.FlushAllToDisk();
                if (_live._settings != null && _live._settings.SpoolMaxBytes > 0)
                {
                    maxBytes = _live._settings.SpoolMaxBytes;
                }
            }

            try
            {
                DeviceLogSpool.CopyPlayerLogSnapshot(Application.consoleLogPath, directory, maxBytes);
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"{LOG_TAG_PREFIX} Player.log 사본 갱신 실패: {exception.Message}");
            }

            return directory;
        }

        /// <summary>
        /// 설정창 버튼 한 줄 배선용 진입점: 버퍼 즉시 기록 및 사본 갱신 뒤 OS 탐색기로 로컬 로그 폴더 열기
        /// </summary>
        public static void OpenLogDirectory()
        {
            string directory = PrepareManualDeliveryDirectory();
            string fileUri = BuildDirectoryFileUri(directory);
            Application.OpenURL(fileUri);
            Debug.Log($"{LOG_TAG_PREFIX} 로컬 진단 로그 폴더 열기: {directory}");
        }

        /// <summary>
        /// 보조 진입점: 로컬 진단 로그 폴더 준비 후 경로를 클립보드로 복사
        /// </summary>
        public static void CopyLogDirectoryPathToClipboard()
        {
            string directory = PrepareManualDeliveryDirectory();
            GUIUtility.systemCopyBuffer = directory;
            Debug.Log($"{LOG_TAG_PREFIX} 로컬 진단 로그 경로 클립보드 복사: {directory}");
        }

        /// <summary>폴더 절대 경로를 플랫폼 무관 `file:///` URI 문자열로 변환</summary>
        public static string BuildDirectoryFileUri(string directoryPath)
        {
            if (string.IsNullOrWhiteSpace(directoryPath))
            {
                return string.Empty;
            }
            string fullPath = Path.GetFullPath(directoryPath);
            return new Uri(fullPath).AbsoluteUri;
        }

        /// <summary>세션 파일 이름 조립 (플랫폼 + 선택적 빌드 번호 + 타임스탬프, 파일명 안전 문자만 허용)</summary>
        public static string ComposeSessionId(string platform, int buildNumber, DateTime now)
        {
            StringBuilder safe = new StringBuilder(platform == null ? 0 : platform.Length);
            if (platform != null)
            {
                foreach (char character in platform.ToLowerInvariant())
                {
                    safe.Append(char.IsLetterOrDigit(character) ? character : '-');
                }
            }
            if (safe.Length == 0)
            {
                safe.Append("device");
            }
            string stamp = now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture);
            string build = buildNumber > 0
                ? "-b" + buildNumber.ToString(CultureInfo.InvariantCulture)
                : string.Empty;
            return $"{safe}{build}-{stamp}";
        }

        // 방치형 빌드(`WM_IDLE`)에서는 본편 진단 장치를 자동 설치하지 않음 (`IdleNoTelemetryTests` 계약)
#if !WM_IDLE
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterAssembliesLoaded)]
#endif
        private static void Install()
        {
            if (_installed || Application.isBatchMode)
            {
                return;
            }

            DeviceLogSettings settings = Resources.Load<DeviceLogSettings>(SETTINGS_RESOURCE);
            if (settings == null)
            {
                settings = ScriptableObject.CreateInstance<DeviceLogSettings>();
            }
            if (settings.Enabled == false)
            {
                return;
            }
#if UNITY_EDITOR
            if (settings.EnabledInEditor == false)
            {
                return;
            }
#else
            if (Debug.isDebugBuild == false && settings.EnabledInReleaseBuild == false)
            {
                return;
            }
#endif
            _installed = true;

            // 비활성 상태로 생성 후 설정 주입 뒤 활성화 (AddComponent 즉시 Awake 실행 대비)
            GameObject host = new GameObject(nameof(LocalDiagnosticLog));
            host.SetActive(false);
            DontDestroyOnLoad(host);
            host.hideFlags = HideFlags.HideAndDontSave;
            LocalDiagnosticLog recorder = host.AddComponent<LocalDiagnosticLog>();
            recorder._settings = settings;
            host.SetActive(true);
        }

        private DeviceLogSettings _settings;
        private DeviceLogBuffer _buffer;
        private DeviceLogSpool _spool;
        private string _session;
        private bool _flushRequested;
        private bool _writeFailed;
        private bool _capReached;
        private int _writtenLines;

        private readonly List<DeviceLogEntry> _batch = new List<DeviceLogEntry>();

        private void Awake()
        {
            _live = this;
            _session = ComposeSessionId(
                Application.platform.ToString(),
                BuildInfo.Current.buildNumber,
                DateTime.Now);
            _buffer = new DeviceLogBuffer(_settings.BufferCapacity);

            string directory = LogDirectoryPath;
            try
            {
                _spool = new DeviceLogSpool(directory, _session, _settings.SpoolMaxBytes);
                string deviceLabel = $"{SystemInfo.deviceModel} / {SystemInfo.operatingSystem}";
                string header = DeviceLogBuffer.FormatSessionHeader(
                    _session,
                    BuildInfo.Current.ShortLabel(),
                    Application.version,
                    Application.platform.ToString(),
                    deviceLabel,
                    DateTime.UtcNow);
                _spool.WriteHeaderIfNew(header);
                DeviceLogSpool.TrimOldSessions(directory, _session, _settings.SpoolKeepSessions);
            }
            catch (Exception exception)
            {
                _spool = null;
                _writeFailed = true;
                Debug.LogWarning($"{LOG_TAG_PREFIX} 로컬 로그 파일 초기화 실패: {exception.Message}");
                return;
            }

            Application.logMessageReceivedThreaded += OnLogThreaded;
            Application.quitting += OnQuitting;
            Application.lowMemory += OnLowMemory;

            StartCoroutine(FlushLoop());
        }

        private void OnDestroy()
        {
            Application.logMessageReceivedThreaded -= OnLogThreaded;
            Application.quitting -= OnQuitting;
            Application.lowMemory -= OnLowMemory;
            if (_live == this)
            {
                _live = null;
            }
        }

        private IEnumerator FlushLoop()
        {
            while (true)
            {
                float waited = 0f;
                while (waited < _settings.FlushIntervalSeconds && _flushRequested == false)
                {
                    waited += Time.unscaledDeltaTime;
                    yield return null;
                }
                _flushRequested = false;
                FlushBatchOnce();
            }
        }

        private void OnLogThreaded(string condition, string stackTrace, LogType type)
        {
            if (_capReached || _buffer == null)
            {
                return;
            }

            string level = LevelOf(type);
            bool isError = level == DeviceLogEntry.LEVEL_ERROR
                || level == DeviceLogEntry.LEVEL_EXCEPTION
                || level == DeviceLogEntry.LEVEL_ASSERT;

            if (isError == false && level == DeviceLogEntry.LEVEL_LOG && _settings.IncludeInfoLogs == false)
            {
                return;
            }
            if (condition != null && condition.StartsWith(LOG_TAG_PREFIX, StringComparison.Ordinal))
            {
                return;
            }

            bool withStack = isError || (_settings.IncludeStackForWarnings && level == DeviceLogEntry.LEVEL_WARNING);
            long nowMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            _buffer.Add(new DeviceLogEntry(nowMs, level, condition, withStack ? stackTrace : string.Empty));

            if (isError && _settings.FlushImmediatelyOnError)
            {
                _flushRequested = true;
            }
            else if (_buffer.Count >= _settings.ImmediateFlushThreshold)
            {
                _flushRequested = true;
            }
        }

        private static string LevelOf(LogType type)
        {
            switch (type)
            {
                case LogType.Error:
                    return DeviceLogEntry.LEVEL_ERROR;
                case LogType.Exception:
                    return DeviceLogEntry.LEVEL_EXCEPTION;
                case LogType.Assert:
                    return DeviceLogEntry.LEVEL_ASSERT;
                case LogType.Warning:
                    return DeviceLogEntry.LEVEL_WARNING;
                default:
                    return DeviceLogEntry.LEVEL_LOG;
            }
        }

        private void OnLowMemory()
        {
            FlushAllToDisk();
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused)
            {
                FlushAllToDisk();
            }
        }

        private void OnQuitting()
        {
            FlushAllToDisk();
        }

        private void FlushBatchOnce()
        {
            if (_buffer == null || _spool == null || _capReached)
            {
                return;
            }
            if (_buffer.TryTakeBatch(_settings.MaxLinesPerBatch, _batch) == false)
            {
                return;
            }
            WriteTakenBatch();
        }

        private void FlushAllToDisk()
        {
            if (_buffer == null || _spool == null || _capReached)
            {
                return;
            }
            int batchSize = _settings != null && _settings.MaxLinesPerBatch > 0 ? _settings.MaxLinesPerBatch : 200;
            while (_buffer.TryTakeBatch(batchSize, _batch))
            {
                if (WriteTakenBatch() == false)
                {
                    break;
                }
            }
        }

        private bool WriteTakenBatch()
        {
            try
            {
                bool appended = _spool.Append(_batch);
                if (appended == false)
                {
                    _capReached = true;
                    return false;
                }
                _writeFailed = false;
                _writtenLines += _batch.Count;
                return true;
            }
            catch (Exception exception)
            {
                if (_writeFailed == false)
                {
                    Debug.LogWarning($"{LOG_TAG_PREFIX} 로컬 로그 기록 실패: {exception.Message}");
                }
                _writeFailed = true;
                _buffer.PushFront(_batch);
                return false;
            }
        }
    }
}
