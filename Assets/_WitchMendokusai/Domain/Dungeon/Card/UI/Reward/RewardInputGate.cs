namespace WitchMendokusai
{
	// 공개 중과 직후에 들어온 입력을 고르기로 치지 않는 판정
	// - 시작 직후 guard 초는 건너뛰기도 하지 않음
	// - 막힌 동안 누른 클릭은 뗀 프레임까지 막음. UI Toolkit 의 클릭은 뗄 때 나감
	public sealed class RewardInputGate
	{
		private float guardSeconds;
		private float skipLockSeconds;
		private bool isSkippable;
		private float unlockAt;
		private bool isWaitingRelease;
		private int releasedFrame = -1;

		public bool IsRevealing { get; private set; }

		public void StartReveal(float guardSeconds, bool isSkippable, float skipLockSeconds)
		{
			Reset();
			this.guardSeconds = guardSeconds;
			this.isSkippable = isSkippable;
			this.skipLockSeconds = skipLockSeconds;
			IsRevealing = true;
		}

		// 공개 없이 바로 보일 때. 전투 중 누르던 클릭이 고르기가 되지 않게
		public void Lock(float until)
		{
			Reset();
			unlockAt = until;
		}

		public void Finish() => IsRevealing = false;

		public void Reset()
		{
			IsRevealing = false;
			unlockAt = 0f;
			isWaitingRelease = false;
			releasedFrame = -1;
		}

		public bool Blocks(float now, int frame) => IsRevealing || now < unlockAt || isWaitingRelease || frame <= releasedFrame;

		// 막힌 입력 하나를 소비. 건너뛸 입력이면 true
		public bool Press(float now, float revealElapsed, bool isPointerPressed)
		{
			isWaitingRelease |= isPointerPressed;
			if (IsRevealing == false || isSkippable == false || revealElapsed < guardSeconds)
				return false;
			unlockAt = now + skipLockSeconds;
			return true;
		}

		public void Track(bool isPointerPressed, int frame)
		{
			if (isWaitingRelease == false || isPointerPressed)
				return;
			isWaitingRelease = false;
			releasedFrame = frame;
		}
	}
}
