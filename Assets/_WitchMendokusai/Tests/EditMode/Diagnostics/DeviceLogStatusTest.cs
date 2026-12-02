using NUnit.Framework;
using WitchMendokusai;

namespace WitchMendokusai.Tests
{
    /// <summary>
    /// 로컬 진단 로그 기록 상태 한 줄 문구 검증
    /// </summary>
    public class DeviceLogStatusTest
    {
        [Test]
        public void 정상_기록_중이면_로컬_저장_줄_수와_수동_전달을_표시한다()
        {
            Assert.AreEqual("로컬 저장 128줄 (수동 전달)", DeviceLogStatus.Line(128, 0, false, false));
        }

        [Test]
        public void 버퍼에_남은_줄이_있으면_대기_줄_수를_함께_표시한다()
        {
            StringAssert.Contains("대기 7줄", DeviceLogStatus.Line(10, 7, false, false));
        }

        [Test]
        public void 용량_상한에_닿으면_상한_도달을_표시한다()
        {
            string line = DeviceLogStatus.Line(500, 0, false, true);
            StringAssert.Contains("용량 상한 도달", line);
            StringAssert.Contains("500줄", line);
        }

        [Test]
        public void 디스크_기록에_실패하면_기록_실패를_표시한다()
        {
            string line = DeviceLogStatus.Line(42, 3, true, false);
            StringAssert.Contains("기록 실패", line);
            StringAssert.Contains("42줄", line);
        }

        [Test]
        public void 기록기가_안_켜졌으면_꺼짐을_표시한다()
        {
            StringAssert.Contains("꺼짐", DeviceLogStatus.OffLine());
        }
    }
}
