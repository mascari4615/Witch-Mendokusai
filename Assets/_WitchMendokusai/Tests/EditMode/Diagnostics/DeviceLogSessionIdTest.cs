using System;
using System.IO;
using NUnit.Framework;
using WitchMendokusai;

namespace WitchMendokusai.Tests
{
    /// <summary>
    /// 로컬 진단 로그 세션 파일명 및 폴더 URI 조립 검증
    /// </summary>
    public class DeviceLogSessionIdTest
    {
        private static readonly DateTime WHEN = new DateTime(2026, 8, 6, 3, 12, 45);

        [Test]
        public void 빌드_번호가_이름에_들어간다()
        {
            Assert.AreEqual("android-b412-20260806-031245",
                LocalDiagnosticLog.ComposeSessionId("Android", 412, WHEN));
        }

        [Test]
        public void 손으로_구운_빌드는_번호를_뺀다()
        {
            Assert.AreEqual("android-20260806-031245",
                LocalDiagnosticLog.ComposeSessionId("Android", 0, WHEN));
        }

        [Test]
        public void 파일명에_못_쓰는_글자는_붙임표로_바뀐다()
        {
            StringAssert.StartsWith("windows-editor-", LocalDiagnosticLog.ComposeSessionId("Windows Editor", 0, WHEN));
            Assert.IsFalse(LocalDiagnosticLog.ComposeSessionId("A/B\\C", 0, WHEN).Contains("/"));
        }

        [Test]
        public void 플랫폼을_모르면_기본_이름을_쓴다()
        {
            StringAssert.StartsWith("device-", LocalDiagnosticLog.ComposeSessionId(null, 0, WHEN));
            StringAssert.StartsWith("device-", LocalDiagnosticLog.ComposeSessionId("", 0, WHEN));
        }

        [Test]
        public void 폴더_경로를_파일_탐색기용_URI로_변환한다()
        {
            string tempFolder = Path.Combine(Path.GetTempPath(), "wm log folder");
            string uri = LocalDiagnosticLog.BuildDirectoryFileUri(tempFolder);

            StringAssert.StartsWith("file:///", uri);
            Assert.AreEqual(string.Empty, LocalDiagnosticLog.BuildDirectoryFileUri(""));
        }
    }
}
