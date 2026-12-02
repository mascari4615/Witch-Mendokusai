using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace WitchMendokusai
{
    /// <summary>
    /// 진단 로그 메모리 버퍼 및 로컬 텍스트 파일 포맷터 (Unity 의존 없음)
    /// 멀티스레드 로그 콜백(`logMessageReceivedThreaded`)은 lock 안에서 적재만 수행함
    /// 버퍼 초과 시 비에러 줄을 먼저 퇴거해 원인 예외 보존
    /// </summary>
    public sealed class DeviceLogBuffer
    {
        private readonly object _gate = new object();
        private readonly LinkedList<DeviceLogEntry> _entries = new LinkedList<DeviceLogEntry>();
        private readonly int _capacity;
        private int _droppedTotal;

        public DeviceLogBuffer(int capacity)
        {
            _capacity = capacity > 0 ? capacity : 1;
        }

        public int Count
        {
            get
            {
                lock (_gate)
                {
                    return _entries.Count;
                }
            }
        }

        /// <summary>버퍼 상한으로 퇴거된 누적 줄 수</summary>
        public int DroppedTotal
        {
            get
            {
                lock (_gate)
                {
                    return _droppedTotal;
                }
            }
        }

        public void Add(DeviceLogEntry entry)
        {
            lock (_gate)
            {
                if (_entries.Count >= _capacity)
                {
                    EvictOne();
                }
                _entries.AddLast(entry);
            }
        }

        /// <summary>가장 오래된 비에러 줄 우선 퇴거, 전부 에러면 가장 오래된 줄 퇴거 (lock 내부 호출)</summary>
        private void EvictOne()
        {
            LinkedListNode<DeviceLogEntry> node = _entries.First;
            while (node != null)
            {
                if (node.Value.IsError == false)
                {
                    _entries.Remove(node);
                    _droppedTotal++;
                    return;
                }
                node = node.Next;
            }

            if (_entries.First != null)
            {
                _entries.RemoveFirst();
                _droppedTotal++;
            }
        }

        /// <summary>앞에서부터 최대 maxLines 줄을 FIFO 순서로 인출</summary>
        public bool TryTakeBatch(int maxLines, List<DeviceLogEntry> into)
        {
            if (into == null)
            {
                throw new ArgumentNullException(nameof(into));
            }
            into.Clear();
            lock (_gate)
            {
                while (into.Count < maxLines && _entries.First != null)
                {
                    into.Add(_entries.First.Value);
                    _entries.RemoveFirst();
                }
            }
            return into.Count > 0;
        }

        /// <summary>디스크 기록에 실패한 배치를 버퍼 앞자리로 복원</summary>
        public void PushFront(List<DeviceLogEntry> batch)
        {
            if (batch == null || batch.Count == 0)
            {
                return;
            }
            lock (_gate)
            {
                for (int i = batch.Count - 1; i >= 0; i--)
                {
                    if (_entries.Count >= _capacity)
                    {
                        EvictOne();
                    }
                    _entries.AddFirst(batch[i]);
                }
            }
        }

        /// <summary>사용자가 첨부해 전달할 세션 로그 파일 상단 진단 요약 헤더</summary>
        public static string FormatSessionHeader(
            string session,
            string build,
            string appVersion,
            string platform,
            string device,
            DateTime startedUtc)
        {
            StringBuilder builder = new StringBuilder(256);
            builder.Append("# WitchMendokusai Local Diagnostic Log\n");
            builder.Append("# session: ").Append(SanitizeHeaderValue(session)).Append('\n');
            builder.Append("# build: ").Append(SanitizeHeaderValue(build)).Append('\n');
            builder.Append("# version: ").Append(SanitizeHeaderValue(appVersion)).Append('\n');
            builder.Append("# platform: ").Append(SanitizeHeaderValue(platform)).Append('\n');
            builder.Append("# device: ").Append(SanitizeHeaderValue(device)).Append('\n');
            builder.Append("# startedUtc: ")
                .Append(startedUtc.ToUniversalTime().ToString("yyyy-MM-ddTHH:mm:ss.fffZ", CultureInfo.InvariantCulture))
                .Append("\n\n");
            return builder.ToString();
        }

        /// <summary>로그 한 항목을 사람이 바로 읽을 수 있는 UTF-8 텍스트 줄로 변환</summary>
        public static string FormatEntryLine(DeviceLogEntry entry)
        {
            StringBuilder builder = new StringBuilder(256);
            AppendEntryText(builder, entry);
            return builder.ToString();
        }

        /// <summary>로그 묶음을 연속 텍스트 블록으로 변환</summary>
        public static string FormatBatch(IReadOnlyList<DeviceLogEntry> entries)
        {
            if (entries == null || entries.Count == 0)
            {
                return string.Empty;
            }
            StringBuilder builder = new StringBuilder(entries.Count * 128);
            for (int i = 0; i < entries.Count; i++)
            {
                AppendEntryText(builder, entries[i]);
            }
            return builder.ToString();
        }

        private static void AppendEntryText(StringBuilder builder, DeviceLogEntry entry)
        {
            string timestamp = DateTimeOffset.FromUnixTimeMilliseconds(entry.TimestampMs)
                .ToUniversalTime()
                .ToString("yyyy-MM-ddTHH:mm:ss.fffZ", CultureInfo.InvariantCulture);
            string levelTag = (entry.Level ?? DeviceLogEntry.LEVEL_LOG).ToUpperInvariant();

            builder.Append(timestamp);
            builder.Append(" [");
            builder.Append(levelTag);
            builder.Append("] ");
            AppendNormalizedLines(builder, entry.Message, "  ");
            builder.Append('\n');

            if (string.IsNullOrEmpty(entry.StackTrace) == false)
            {
                string trimmedStack = entry.StackTrace.Trim('\r', '\n');
                if (trimmedStack.Length > 0)
                {
                    builder.Append("    ");
                    AppendNormalizedLines(builder, trimmedStack, "    ");
                    builder.Append('\n');
                }
            }
        }

        private static void AppendNormalizedLines(StringBuilder builder, string text, string continuationIndent)
        {
            if (string.IsNullOrEmpty(text))
            {
                return;
            }
            for (int i = 0; i < text.Length; i++)
            {
                char character = text[i];
                if (character == '\r')
                {
                    continue;
                }
                if (character == '\n')
                {
                    builder.Append('\n');
                    builder.Append(continuationIndent);
                    continue;
                }
                builder.Append(character);
            }
        }

        private static string SanitizeHeaderValue(string rawValue)
        {
            if (string.IsNullOrEmpty(rawValue))
            {
                return "-";
            }
            return rawValue.Replace("\r", " ").Replace("\n", " ").Trim();
        }
    }
}
