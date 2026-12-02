using System;
using System.Collections.Generic;
using NUnit.Framework;
using WitchMendokusai;

namespace WitchMendokusai.Tests
{
    /// <summary>
    /// 진단 로그 메모리 버퍼 퇴거 규칙 및 로컬 텍스트 포맷 검증
    /// </summary>
    public class DeviceLogBufferTest
    {
        private static DeviceLogEntry Info(string message)
        {
            return new DeviceLogEntry(1000, DeviceLogEntry.LEVEL_LOG, message, string.Empty);
        }

        private static DeviceLogEntry Error(string message)
        {
            return new DeviceLogEntry(2000, DeviceLogEntry.LEVEL_EXCEPTION, message, "at Foo()");
        }

        [Test]
        public void 버퍼가_넘치면_비에러_줄부터_버린다()
        {
            DeviceLogBuffer buffer = new DeviceLogBuffer(3);
            buffer.Add(Info("a"));
            buffer.Add(Error("터짐"));
            buffer.Add(Info("b"));
            buffer.Add(Info("c"));

            List<DeviceLogEntry> taken = new List<DeviceLogEntry>();
            Assert.IsTrue(buffer.TryTakeBatch(10, taken));
            CollectionAssert.AreEqual(
                new string[] { "터짐", "b", "c" },
                taken.ConvertAll(entry => entry.Message));
            Assert.AreEqual(1, buffer.DroppedTotal);
        }

        [Test]
        public void 전부_에러면_그때는_가장_오래된_것을_버린다()
        {
            DeviceLogBuffer buffer = new DeviceLogBuffer(2);
            buffer.Add(Error("첫번째"));
            buffer.Add(Error("두번째"));
            buffer.Add(Error("세번째"));

            List<DeviceLogEntry> taken = new List<DeviceLogEntry>();
            buffer.TryTakeBatch(10, taken);
            CollectionAssert.AreEqual(
                new string[] { "두번째", "세번째" },
                taken.ConvertAll(entry => entry.Message));
        }

        [Test]
        public void 배치는_들어온_순서대로_최대_줄수만큼_나온다()
        {
            DeviceLogBuffer buffer = new DeviceLogBuffer(100);
            for (int i = 0; i < 10; i++)
            {
                buffer.Add(Info($"m{i}"));
            }

            List<DeviceLogEntry> taken = new List<DeviceLogEntry>();
            buffer.TryTakeBatch(4, taken);
            CollectionAssert.AreEqual(
                new string[] { "m0", "m1", "m2", "m3" },
                taken.ConvertAll(entry => entry.Message));
            Assert.AreEqual(6, buffer.Count);
        }

        [Test]
        public void 빈_버퍼는_배치를_안_준다()
        {
            DeviceLogBuffer buffer = new DeviceLogBuffer(10);
            List<DeviceLogEntry> taken = new List<DeviceLogEntry>();
            Assert.IsFalse(buffer.TryTakeBatch(5, taken));
            Assert.AreEqual(0, taken.Count);
        }

        [Test]
        public void 기록_실패한_배치는_앞자리로_돌아간다()
        {
            DeviceLogBuffer buffer = new DeviceLogBuffer(10);
            buffer.Add(Info("나중"));

            List<DeviceLogEntry> failed = new List<DeviceLogEntry>
            {
                Info("먼저1"),
                Info("먼저2"),
            };
            buffer.PushFront(failed);

            List<DeviceLogEntry> taken = new List<DeviceLogEntry>();
            buffer.TryTakeBatch(10, taken);
            CollectionAssert.AreEqual(
                new string[] { "먼저1", "먼저2", "나중" },
                taken.ConvertAll(entry => entry.Message));
        }

        [Test]
        public void 세션_헤더에_빌드와_기기_요약이_포함된다()
        {
            DateTime startedUtc = new DateTime(2026, 12, 1, 14, 5, 0, DateTimeKind.Utc);
            string header = DeviceLogBuffer.FormatSessionHeader(
                "windowsplayer-b412-20261201-230500",
                "release #412",
                "0.0.10",
                "WindowsPlayer",
                "PC / Windows 11",
                startedUtc);

            StringAssert.Contains("# session: windowsplayer-b412-20261201-230500", header);
            StringAssert.Contains("# build: release #412", header);
            StringAssert.Contains("# version: 0.0.10", header);
            StringAssert.Contains("# platform: WindowsPlayer", header);
            StringAssert.Contains("# startedUtc: 2026-12-01T14:05:00.000Z", header);
        }

        [Test]
        public void 엔트리_줄에_시각_등급_메시지_스택이_들여쓰기로_나간다()
        {
            DeviceLogEntry entry = new DeviceLogEntry(
                0, DeviceLogEntry.LEVEL_ERROR, "첫줄\r\n둘째줄", "at Alpha()\r\nat Beta()");
            string formatted = DeviceLogBuffer.FormatEntryLine(entry);

            StringAssert.Contains("1970-01-01T00:00:00.000Z [ERROR] 첫줄\n  둘째줄", formatted);
            StringAssert.Contains("    at Alpha()\n    at Beta()", formatted);
            Assert.IsFalse(formatted.Contains("\r"));
        }

        [Test]
        public void 스택이_없으면_본문_한_줄만_나간다()
        {
            string formatted = DeviceLogBuffer.FormatEntryLine(Info("깨끗"));
            StringAssert.Contains("[LOG] 깨끗\n", formatted);
            Assert.IsFalse(formatted.Contains("    "));
        }

        [Test]
        public void 에러급_판정은_error_exception_assert_만()
        {
            Assert.IsTrue(new DeviceLogEntry(0, DeviceLogEntry.LEVEL_ERROR, "m", "").IsError);
            Assert.IsTrue(new DeviceLogEntry(0, DeviceLogEntry.LEVEL_EXCEPTION, "m", "").IsError);
            Assert.IsTrue(new DeviceLogEntry(0, DeviceLogEntry.LEVEL_ASSERT, "m", "").IsError);
            Assert.IsFalse(new DeviceLogEntry(0, DeviceLogEntry.LEVEL_WARNING, "m", "").IsError);
            Assert.IsFalse(new DeviceLogEntry(0, DeviceLogEntry.LEVEL_LOG, "m", "").IsError);
        }
    }
}
