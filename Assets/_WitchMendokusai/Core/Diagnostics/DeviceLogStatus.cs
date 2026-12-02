using System.Globalization;

namespace WitchMendokusai
{
    /// <summary>
    /// 로컬 진단 로그 기록 상태를 화면 표시기용 한 줄 문구로 조립하는 순수 함수
    /// </summary>
    public static class DeviceLogStatus
    {
        public static string OffLine()
        {
            return "로컬 기록 꺼짐";
        }

        public static string Line(int writtenLines, int bufferedLines, bool writeFailed, bool capReached)
        {
            string written = writtenLines.ToString(CultureInfo.InvariantCulture);
            string pending = bufferedLines > 0
                ? $", 대기 {bufferedLines.ToString(CultureInfo.InvariantCulture)}줄"
                : string.Empty;

            if (writeFailed)
            {
                return $"기록 실패, 로컬 저장 {written}줄{pending}";
            }
            if (capReached)
            {
                return $"용량 상한 도달, 로컬 저장 {written}줄";
            }

            return $"로컬 저장 {written}줄 (수동 전달){pending}";
        }
    }
}
