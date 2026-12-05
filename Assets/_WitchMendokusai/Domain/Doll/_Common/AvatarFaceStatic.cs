namespace WitchMendokusai
{
	/// <summary>
	/// 얼굴이 몸 텍스처에 구워진 3D 아바타용 얼굴. 표정 요청 (평소 표정, Flash) 은 받아 상태만 기억하고 화면은 바꾸지 않음
	/// AvatarReactionDriver 가 AvatarFace 를 요구해 구운 얼굴 모델도 같은 반응 구동자 (몸 동작 HIT, DEAD, WIN) 를 쓰게 하는 자리.
	/// 표정 부품이 생긴 모델은 AvatarFaceVectorDriver 로 갈아 끼움
	/// </summary>
	public sealed class AvatarFaceStatic : AvatarFace
	{
	}
}
