using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using NUnit.Framework;
using WitchMendokusai;

namespace WitchMendokusai.Tests
{
    /// <summary>
    /// 로컬 진단 로그 회전 저장 및 Player.log 공유 사본 생성 검증
    /// </summary>
    public class DeviceLogSpoolTest
    {
        private string _directory;

        [SetUp]
        public void SetUp()
        {
            _directory = Path.Combine(Path.GetTempPath(), "wm-local-log-" + Path.GetRandomFileName());
            Directory.CreateDirectory(_directory);
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(_directory))
            {
                Directory.Delete(_directory, true);
            }
        }

        private static List<DeviceLogEntry> Lines(params string[] messages)
        {
            List<DeviceLogEntry> list = new List<DeviceLogEntry>();
            foreach (string message in messages)
            {
                list.Add(new DeviceLogEntry(1000, DeviceLogEntry.LEVEL_LOG, message, string.Empty));
            }
            return list;
        }

        [Test]
        public void 헤더는_최초_한_번만_적고_본문_줄을_이어_붙인다()
        {
            DeviceLogSpool spool = new DeviceLogSpool(_directory, "s1", 1024 * 1024);
            spool.WriteHeaderIfNew("# header-1\n");
            spool.WriteHeaderIfNew("# header-2\n");
            Assert.IsTrue(spool.Append(Lines("첫째", "둘째")));

            string content = File.ReadAllText(spool.LogPath, Encoding.UTF8);
            StringAssert.Contains("# header-1", content);
            Assert.IsFalse(content.Contains("# header-2"));
            StringAssert.Contains("[LOG] 첫째", content);
            StringAssert.Contains("[LOG] 둘째", content);
        }

        [Test]
        public void 상한을_넘으면_더_안_적는다()
        {
            DeviceLogSpool spool = new DeviceLogSpool(_directory, "s1", 64);
            Assert.IsTrue(spool.Append(Lines(new string('x', 200))));
            Assert.IsFalse(spool.Append(Lines("추가줄")), "디스크 상한 초과 시 세이브 공간 보호");
        }

        [Test]
        public void 지난_세션을_현재_세션과_플레이어_사본에서_구분해_찾는다()
        {
            new DeviceLogSpool(_directory, "old-1", 1024).Append(Lines("a"));
            new DeviceLogSpool(_directory, "old-2", 1024).Append(Lines("b"));
            new DeviceLogSpool(_directory, "current", 1024).Append(Lines("c"));
            File.WriteAllText(Path.Combine(_directory, DeviceLogSpool.PLAYER_SNAPSHOT_FILE_NAME), "player");

            List<string> previous = DeviceLogSpool.FindPreviousSessions(_directory, "current");
            CollectionAssert.AreEquivalent(new string[] { "old-1", "old-2" }, previous);
        }

        [Test]
        public void 최신_세션_로그_파일_경로를_반환한다()
        {
            DeviceLogSpool older = new DeviceLogSpool(_directory, "old-1", 1024);
            older.Append(Lines("a"));
            File.SetLastWriteTimeUtc(older.LogPath, new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc));

            DeviceLogSpool newer = new DeviceLogSpool(_directory, "old-2", 1024);
            newer.Append(Lines("b"));
            File.SetLastWriteTimeUtc(newer.LogPath, new DateTime(2026, 1, 2, 0, 0, 0, DateTimeKind.Utc));

            Assert.AreEqual(newer.LogPath, DeviceLogSpool.FindLatestSessionLogPath(_directory));
        }

        [Test]
        public void 세션을_지우면_로그_파일이_사라진다()
        {
            DeviceLogSpool spool = new DeviceLogSpool(_directory, "s1", 1024);
            spool.Append(Lines("a"));

            DeviceLogSpool.DeleteSession(_directory, "s1");
            Assert.IsFalse(File.Exists(spool.LogPath));
        }

        [Test]
        public void 보관_세션_수를_넘으면_오래된_것부터_지운다()
        {
            for (int i = 0; i < 4; i++)
            {
                DeviceLogSpool spool = new DeviceLogSpool(_directory, $"old-{i}", 1024);
                spool.Append(Lines("x"));
                File.SetLastWriteTimeUtc(spool.LogPath, new DateTime(2026, 1, 1 + i, 0, 0, 0, DateTimeKind.Utc));
            }
            new DeviceLogSpool(_directory, "current", 1024).Append(Lines("c"));

            DeviceLogSpool.TrimOldSessions(_directory, "current", 2);

            List<string> remaining = DeviceLogSpool.FindPreviousSessions(_directory, "current");
            CollectionAssert.AreEquivalent(new string[] { "old-3", "old-2" }, remaining);
        }

        [Test]
        public void 없는_폴더를_읽어도_터지지_않는다()
        {
            string missingDirectory = Path.Combine(_directory, "없는폴더");
            CollectionAssert.IsEmpty(DeviceLogSpool.FindPreviousSessions(missingDirectory, "s"));
            Assert.AreEqual(string.Empty, DeviceLogSpool.FindLatestSessionLogPath(missingDirectory));
        }

        [Test]
        public void 쓰기_잠금이_걸린_플레이어_로그도_사본으로_복사한다()
        {
            string playerLogPath = Path.Combine(_directory, "Player.log");
            string outputDirectory = Path.Combine(_directory, "logs");

            using (FileStream writer = new FileStream(
                playerLogPath, FileMode.Create, FileAccess.Write, FileShare.ReadWrite))
            {
                byte[] bytes = Encoding.UTF8.GetBytes("Engine boot OK\n[Hitch] #1 120ms\n");
                writer.Write(bytes, 0, bytes.Length);
                writer.Flush();

                string copiedPath = DeviceLogSpool.CopyPlayerLogSnapshot(playerLogPath, outputDirectory, 1024 * 1024);
                Assert.IsTrue(File.Exists(copiedPath));
                StringAssert.Contains("[Hitch] #1 120ms", File.ReadAllText(copiedPath, Encoding.UTF8));
            }
        }

        [Test]
        public void 플레이어_로그가_상한보다_크면_최근_꼬리_구간만_남긴다()
        {
            string playerLogPath = Path.Combine(_directory, "Player.log");
            string outputDirectory = Path.Combine(_directory, "logs");
            File.WriteAllText(playerLogPath, new string('A', 200) + "TAIL_MARKER", Encoding.UTF8);

            string copiedPath = DeviceLogSpool.CopyPlayerLogSnapshot(playerLogPath, outputDirectory, 32);
            string snapshot = File.ReadAllText(copiedPath, Encoding.UTF8);

            StringAssert.Contains("Truncated head", snapshot);
            StringAssert.EndsWith("TAIL_MARKER", snapshot);
        }
    }
}
