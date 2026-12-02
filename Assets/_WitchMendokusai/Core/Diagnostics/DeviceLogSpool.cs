using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace WitchMendokusai
{
    /// <summary>
    /// 로컬 진단 로그 회전 저장소 및 수동 전달 스냅샷 도우미 (Unity 의존 없음)
    /// 세션별 `.log` 파일을 크기 상한과 보관 개수 상한 안에서 관리하며 원격 전송 상태는 두지 않음
    /// </summary>
    public sealed class DeviceLogSpool
    {
        public const string LOG_EXTENSION = ".log";
        public const string PLAYER_SNAPSHOT_FILE_NAME = "Player-latest.log";

        private static readonly UTF8Encoding UTF8_NO_BOM = new UTF8Encoding(false);

        private readonly string _directory;
        private readonly string _session;
        private readonly long _maxBytes;

        public DeviceLogSpool(string directory, string session, long maxBytes)
        {
            _directory = directory;
            _session = session;
            _maxBytes = maxBytes > 0 ? maxBytes : long.MaxValue;
            Directory.CreateDirectory(_directory);
        }

        public string LogPath => Path.Combine(_directory, _session + LOG_EXTENSION);

        public long CurrentLength => File.Exists(LogPath) ? new FileInfo(LogPath).Length : 0L;

        /// <summary>새 세션 로그 파일이 비어 있을 때 상단 진단 요약 헤더 기록</summary>
        public void WriteHeaderIfNew(string header)
        {
            if (string.IsNullOrEmpty(header) || CurrentLength > 0L)
            {
                return;
            }
            File.AppendAllText(LogPath, header, UTF8_NO_BOM);
        }

        /// <summary>
        /// 로그 묶음을 세션 파일에 추가 기록
        /// 파일 상한 도달 시 세이브 디스크 공간 보호를 위해 기록하지 않고 false 반환
        /// </summary>
        public bool Append(IReadOnlyList<DeviceLogEntry> entries)
        {
            if (entries == null || entries.Count == 0)
            {
                return true;
            }
            if (CurrentLength >= _maxBytes)
            {
                return false;
            }

            string formatted = DeviceLogBuffer.FormatBatch(entries);
            File.AppendAllText(LogPath, formatted, UTF8_NO_BOM);
            return true;
        }

        /// <summary>폴더 안 지난 세션 이름 목록을 최신 수정 시각 순으로 조회 (현재 세션 및 Player 사본 제외)</summary>
        public static List<string> FindPreviousSessions(string directory, string currentSession)
        {
            List<string> sessions = new List<string>();
            if (Directory.Exists(directory) == false)
            {
                return sessions;
            }

            string snapshotName = Path.GetFileNameWithoutExtension(PLAYER_SNAPSHOT_FILE_NAME);
            string[] files = Directory.GetFiles(directory, "*" + LOG_EXTENSION);
            Array.Sort(files, (left, right) => File.GetLastWriteTimeUtc(right).CompareTo(File.GetLastWriteTimeUtc(left)));
            foreach (string file in files)
            {
                string sessionName = Path.GetFileNameWithoutExtension(file);
                if (string.Equals(sessionName, currentSession, StringComparison.Ordinal))
                {
                    continue;
                }
                if (string.Equals(sessionName, snapshotName, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }
                sessions.Add(sessionName);
            }
            return sessions;
        }

        /// <summary>폴더 안 가장 최근 세션 로그 파일 경로 조회 (없으면 빈 문자열)</summary>
        public static string FindLatestSessionLogPath(string directory)
        {
            List<string> sessions = FindPreviousSessions(directory, string.Empty);
            if (sessions.Count == 0)
            {
                return string.Empty;
            }
            return Path.Combine(directory, sessions[0] + LOG_EXTENSION);
        }

        public static void DeleteSession(string directory, string session)
        {
            string logPath = Path.Combine(directory, session + LOG_EXTENSION);
            if (File.Exists(logPath))
            {
                File.Delete(logPath);
            }
        }

        /// <summary>지난 세션 보관 수 상한 유지 (최신 keepCount개만 보존하고 초과분 삭제)</summary>
        public static void TrimOldSessions(string directory, string currentSession, int keepCount)
        {
            int safeKeepCount = keepCount < 0 ? 0 : keepCount;
            List<string> previous = FindPreviousSessions(directory, currentSession);
            for (int i = safeKeepCount; i < previous.Count; i++)
            {
                DeleteSession(directory, previous[i]);
            }
        }

        /// <summary>
        /// 엔진이 열어 둔 Player.log 를 공유 읽기(`FileShare.ReadWrite`)로 복사해 제보 폴더에 함께 배치
        /// 원본이 maxBytes 보다 크면 최근 꼬리 구간만 잘라 저장
        /// </summary>
        public static string CopyPlayerLogSnapshot(string consoleLogPath, string destinationDirectory, long maxBytes)
        {
            if (string.IsNullOrEmpty(consoleLogPath)
                || string.IsNullOrEmpty(destinationDirectory)
                || File.Exists(consoleLogPath) == false)
            {
                return string.Empty;
            }

            Directory.CreateDirectory(destinationDirectory);
            string destinationPath = Path.Combine(destinationDirectory, PLAYER_SNAPSHOT_FILE_NAME);
            if (PathsReferToSameFile(consoleLogPath, destinationPath))
            {
                return destinationPath;
            }

            long byteLimit = maxBytes > 0 ? maxBytes : long.MaxValue;
            using (FileStream sourceStream = new FileStream(
                consoleLogPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
            using (FileStream destinationStream = new FileStream(
                destinationPath, FileMode.Create, FileAccess.Write, FileShare.Read))
            {
                if (sourceStream.Length > byteLimit)
                {
                    long skippedBytes = sourceStream.Length - byteLimit;
                    byte[] noticeBytes = UTF8_NO_BOM.GetBytes(
                        $"# [Truncated head: {skippedBytes} bytes omitted]\n");
                    destinationStream.Write(noticeBytes, 0, noticeBytes.Length);
                    sourceStream.Seek(-byteLimit, SeekOrigin.End);
                }

                byte[] buffer = new byte[8192];
                int bytesRead;
                while ((bytesRead = sourceStream.Read(buffer, 0, buffer.Length)) > 0)
                {
                    destinationStream.Write(buffer, 0, bytesRead);
                }
            }

            return destinationPath;
        }

        private static bool PathsReferToSameFile(string firstPath, string secondPath)
        {
            string normalizedFirst = Path.GetFullPath(firstPath).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            string normalizedSecond = Path.GetFullPath(secondPath).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            return string.Equals(normalizedFirst, normalizedSecond, StringComparison.OrdinalIgnoreCase);
        }
    }
}
