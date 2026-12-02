using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;
using WitchMendokusai;

namespace WitchMendokusai.Tests
{
    /// <summary>
    /// 진단 설정 리소스 무결성 및 로컬 로그 수동 전달 경로 검증
    /// </summary>
    public class DiagnosticsResourcesTest
    {
        [Test]
        public void 로컬_진단_로그_설정이_리소스에_있고_릴리스_보존이_켜져_있다()
        {
            DeviceLogSettings settings = Resources.Load<DeviceLogSettings>(nameof(DeviceLogSettings));
            Assert.IsNotNull(settings, "Resources/DeviceLogSettings 없음");
            Assert.IsTrue(settings.Enabled, "로컬 진단 로그 기본 활성 필요");
            Assert.IsTrue(settings.EnabledInReleaseBuild, "공개 배포 빌드에서도 수동 전달용 로컬 로그 보존 필요");
            Assert.Greater(settings.BufferCapacity, 0);
            Assert.Greater(settings.MaxLinesPerBatch, 0);
            Assert.Greater(settings.FlushIntervalSeconds, 0f);
            Assert.Greater(settings.SpoolMaxBytes, 0L);
            Assert.Greater(settings.SpoolKeepSessions, 0);
        }

        [Test]
        public void 빌드_표시기_설정과_패널이_리소스에_있다()
        {
            BuildStampSettings settings = Resources.Load<BuildStampSettings>(nameof(BuildStampSettings));
            Assert.IsNotNull(settings, "Resources/BuildStampSettings 없음");

            PanelSettings panel = Resources.Load<PanelSettings>("BuildStampPanelSettings");
            Assert.IsNotNull(panel, "Resources/BuildStampPanelSettings 없음");
            Assert.Greater(settings.SortingOrder, 0f, "게임 UI 위에 오려면 정렬 순서 양수 필요");
        }

        [Test]
        public void 빌드_정보가_없어도_표시할_글자는_나온다()
        {
            Assert.IsFalse(string.IsNullOrEmpty(BuildInfo.Current.CollapsedLine()));
            Assert.IsFalse(string.IsNullOrEmpty(BuildInfo.Current.ShortLabel()));
            Assert.Greater(BuildInfo.Current.DetailRows().Count, 0);
        }

        [Test]
        public void 수동_전달_폴더_준비는_로그_디렉터리를_보장한다()
        {
            string directory = LocalDiagnosticLog.PrepareManualDeliveryDirectory();
            Assert.AreEqual(LocalDiagnosticLog.LogDirectoryPath, directory);
            Assert.IsTrue(Directory.Exists(directory));
            StringAssert.StartsWith("file:///", LocalDiagnosticLog.BuildDirectoryFileUri(directory));
        }
    }
}
