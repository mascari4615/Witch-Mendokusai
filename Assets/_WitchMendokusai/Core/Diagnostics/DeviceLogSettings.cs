using UnityEngine;

namespace WitchMendokusai
{
    /// <summary>
    /// 로컬 진단 로그 기록 설정
    /// 원격 자동 전송 없이 기기 로컬 폴더에만 회전 저장하며 사용자가 수동 전달하는 구조
    /// `Resources/DeviceLogSettings.asset` 단일 정본
    /// </summary>
    [CreateAssetMenu(fileName = nameof(DeviceLogSettings), menuName = "WM/DeviceLogSettings")]
    public class DeviceLogSettings : ScriptableObject
    {
        [field: Header("기록 대상")]
        [field: Tooltip("끄면 로컬 진단 로그 기록기를 설치하지 않음")]
        [field: SerializeField] public bool Enabled { get; private set; } = true;

        [field: Tooltip("에디터에서도 파일로 남길지 여부 (에디터는 콘솔이 정본이라 기본 비활성)")]
        [field: SerializeField] public bool EnabledInEditor { get; private set; } = false;

        [field: Tooltip("릴리스(공개 배포) 빌드에서도 로컬 로그 파일을 남길지 여부 (수동 제보용 기본 활성)")]
        [field: SerializeField] public bool EnabledInReleaseBuild { get; private set; } = true;

        [field: Header("주기 및 버퍼")]
        [field: Tooltip("버퍼에 모인 줄을 디스크에 기록하는 주기(초)")]
        [field: SerializeField] public float FlushIntervalSeconds { get; private set; } = 3f;

        [field: Tooltip("한 번에 꺼내 기록할 최대 줄 수")]
        [field: SerializeField] public int MaxLinesPerBatch { get; private set; } = 200;

        [field: Tooltip("메모리 버퍼 최대 줄 수 (넘치면 오래된 비에러 줄부터 퇴거)")]
        [field: SerializeField] public int BufferCapacity { get; private set; } = 2000;

        [field: Tooltip("이 줄 수 이상 쌓이면 주기를 기다리지 않고 즉시 기록 요청")]
        [field: SerializeField] public int ImmediateFlushThreshold { get; private set; } = 100;

        [field: Tooltip("에러급 발생 시 주기를 기다리지 않고 즉시 디스크 기록 요청")]
        [field: SerializeField] public bool FlushImmediatelyOnError { get; private set; } = true;

        [field: Header("수집 범위")]
        [field: Tooltip("일반 Log 등급 포함 여부 (끄면 Warning 이상만 기록)")]
        [field: SerializeField] public bool IncludeInfoLogs { get; private set; } = true;

        [field: Tooltip("Warning 등급에도 스택 트레이스를 함께 남길지 여부 (에러급은 항상 포함)")]
        [field: SerializeField] public bool IncludeStackForWarnings { get; private set; } = false;

        [field: Header("디스크 보존 한도")]
        [field: Tooltip("세션 로그 파일 1개 최대 크기(바이트)")]
        [field: SerializeField] public long SpoolMaxBytes { get; private set; } = 16 * 1024 * 1024;

        [field: Tooltip("로컬 폴더에 남겨둘 지난 실행 세션 로그 수")]
        [field: SerializeField] public int SpoolKeepSessions { get; private set; } = 5;
    }
}
