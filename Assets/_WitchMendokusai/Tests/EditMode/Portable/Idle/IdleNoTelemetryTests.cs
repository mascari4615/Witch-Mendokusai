using System;
using System.IO;
using NUnit.Framework;

namespace WitchMendokusai.Tests
{
	/// <summary>
	/// 방치형 빌드 분리 가드 및 원격 로그 전송 부재 정적 검증
	/// 엔진 참조 0 어셈블리(`WM.Tests.Portable`)와 Unity EditMode 양쪽에서 실행됨
	/// </summary>
	public sealed class IdleNoTelemetryTests
	{
		private const string IDLE_GUARD = "#if !WM_IDLE";
		private const string AUTO_INSTALL = "[RuntimeInitializeOnLoadMethod";

		private const string LOCAL_LOG_PATH = "_WitchMendokusai/Core/Diagnostics/LocalDiagnosticLog.cs";
		private const string STAMP_PATH = "_WitchMendokusai/Core/Diagnostics/BuildStampOverlay.cs";
		private const string BUILD_PATH = "_WitchMendokusai/Idle/Editor/IdlePlayerBuild.cs";
		private const string CORE_DIAGNOSTICS_DIR = "_WitchMendokusai/Core/Diagnostics";
		private const string EDITOR_DIAGNOSTICS_DIR = "_WitchMendokusai/Editor/Diagnostics";

		private static readonly string[] FORBIDDEN_REMOTE_TOKENS = new string[]
		{
			"UnityWebRequest",
			"device-log",
			"X-Yawnbot-Secret",
			"WM_DEVICE_LOG_TOKEN",
			"DeviceLogToken",
			"DeviceLogRelay",
			"WMDeviceLogTokenBuildStep",
		};

		[Test]
		public void LocalDiagnosticLog_DoesNotSelfInstall_InIdleBuild()
		{
			AssertGuardedAutoInstall(LOCAL_LOG_PATH, "로컬 진단 로그 기록기");
		}

		[Test]
		public void BuildStampOverlay_DoesNotSelfInstall_InIdleBuild()
		{
			AssertGuardedAutoInstall(STAMP_PATH, "빌드 도장 표시기");
		}

		[Test]
		public void IdleBuild_AddsIdleDefine()
		{
			string source = ReadSource(BUILD_PATH);

			Assert.That(
				source,
				Does.Contain("extraScriptingDefines"),
				"방치형 빌드의 WM_IDLE 표식 주입 누락");
			Assert.That(
				source,
				Does.Contain("IDLE_DEFINE"),
				"WM_IDLE 표식 상수 누락");
		}

		[Test]
		public void Diagnostics_HasNoRemoteLogTelemetry()
		{
			string assetsRoot = FindAssetsRoot();
			AssertDirectoryCleanOfRemoteTelemetry(Path.Combine(assetsRoot, CORE_DIAGNOSTICS_DIR));
			AssertDirectoryCleanOfRemoteTelemetry(Path.Combine(assetsRoot, EDITOR_DIAGNOSTICS_DIR));
		}

		private static void AssertDirectoryCleanOfRemoteTelemetry(string directoryPath)
		{
			Assert.That(Directory.Exists(directoryPath), Is.True, "진단 폴더 없음: " + directoryPath);

			string[] sourceFiles = Directory.GetFiles(directoryPath, "*.cs", SearchOption.AllDirectories);
			Assert.That(sourceFiles.Length, Is.GreaterThan(0), "진단 C# 파일 없음: " + directoryPath);

			foreach (string filePath in sourceFiles)
			{
				string content = File.ReadAllText(filePath);
				foreach (string forbidden in FORBIDDEN_REMOTE_TOKENS)
				{
					Assert.That(
						content,
						Does.Not.Contain(forbidden),
						$"자동 원격 로그 전송 잔재 '{forbidden}' 발견: {filePath}");
				}
			}
		}

		private static void AssertGuardedAutoInstall(string relativePath, string label)
		{
			string source = ReadSource(relativePath);

			int install = source.IndexOf(AUTO_INSTALL, StringComparison.Ordinal);
			Assert.That(
				install,
				Is.GreaterThanOrEqualTo(0),
				label + " 자동 설치 표지 누락");

			int guard = source.LastIndexOf(IDLE_GUARD, install, StringComparison.Ordinal);
			Assert.That(
				guard,
				Is.GreaterThanOrEqualTo(0),
				label + " 자동 설치가 `#if !WM_IDLE` 바깥에 위치함");

			string between = source.Substring(guard, install - guard);
			Assert.That(
				between,
				Does.Not.Contain("#endif"),
				label + " 의 `#if !WM_IDLE` 블록이 자동 설치 표지 앞에서 닫힘");
		}

		private static string ReadSource(string relativePath)
		{
			string full = Path.Combine(FindAssetsRoot(), relativePath);
			Assert.That(File.Exists(full), Is.True, "소스 파일 없음: " + full);
			return File.ReadAllText(full);
		}

		private static string FindAssetsRoot()
		{
			DirectoryInfo current = new DirectoryInfo(Directory.GetCurrentDirectory());

			while (current != null)
			{
				string assets = Path.Combine(current.FullName, "Assets");

				if (Directory.Exists(Path.Combine(assets, "_WitchMendokusai")))
				{
					return assets;
				}

				current = current.Parent;
			}

			throw new DirectoryNotFoundException(
				"Assets/_WitchMendokusai 루트 탐색 실패 "
				+ $"(cwd={Directory.GetCurrentDirectory()})");
		}
	}
}
