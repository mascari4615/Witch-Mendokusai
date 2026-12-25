using UnityEngine;

namespace WitchMendokusai
{
	/// <summary>
	/// 셰이더 "WM/Avatar Tear" 와의 계약. 굽기 값 (AvatarTearData) 과 한 시각의 상태 (TearFrame) 를 MaterialPropertyBlock 에 씀
	/// - 굽기 값은 만들 때 한 번 블록에 넣고, 매 프레임은 움직이는 값 (윗눈꺼풀, 방울, 고임, 젖음, 시각) 만 덮어씀. 블록이 값을 기억함
	/// - 재질을 복제하지 않음. 렌더러가 여럿이어도 재질 하나
	/// - 속성 이름은 셰이더 파일 (AvatarTear.shader) 과 이 클래스 두 곳에만
	/// </summary>
	public sealed class TearPropertyWriter
	{
		private static readonly int ARC_ID = Shader.PropertyToID("_Arc");
		private static readonly int LID_ID = Shader.PropertyToID("_Lid");
		private static readonly int X_RANGE_ID = Shader.PropertyToID("_XRange");
		private static readonly int IRIS_ID = Shader.PropertyToID("_Iris");
		private static readonly int ANCHOR_ID = Shader.PropertyToID("_Anchor");
		private static readonly int UNIT_WIDTH_ID = Shader.PropertyToID("_UnitW");
		private static readonly int SIDE_ID = Shader.PropertyToID("_Side");
		private static readonly int PATH_LENGTH_ID = Shader.PropertyToID("_PathLen");
		private static readonly int EYE_GRADIENT_X_ID = Shader.PropertyToID("_EyeGradX");
		private static readonly int EYE_GRADIENT_Y_ID = Shader.PropertyToID("_EyeGradY");
		private static readonly int FACE_RIGHT_ID = Shader.PropertyToID("_FaceRight");
		private static readonly int FACE_UP_ID = Shader.PropertyToID("_FaceUp");
		private static readonly int FACE_FRONT_ID = Shader.PropertyToID("_FaceFront");
		private static readonly int LIGHT_ID = Shader.PropertyToID("_LightOS");
		private static readonly int WET_ID = Shader.PropertyToID("_Wet");
		private static readonly int BEAD_ID = Shader.PropertyToID("_Bead");
		private static readonly int POOL_ID = Shader.PropertyToID("_Pool");
		private static readonly int AMOUNT_ID = Shader.PropertyToID("_Amount");
		private static readonly int DROP_RADIUS_ID = Shader.PropertyToID("_DropRadius");
		private static readonly int TEAR_TIME_ID = Shader.PropertyToID("_TearTime");

		private readonly MaterialPropertyBlock block = new();
		private readonly Vector4[] arc = new Vector4[AvatarTearData.ARC_SAMPLES / 4];
		private readonly Vector4[] lid = new Vector4[AvatarTearData.ARC_SAMPLES / 4];
		private readonly Vector4[] wet = new Vector4[TearFrame.WET_SAMPLES / 4];
		private readonly AvatarTearData data;

		/// <summary> 굽기 값을 블록에 넣음. 한 번 </summary>
		public TearPropertyWriter(AvatarTearData data, float amount, float dropRadius)
		{
			this.data = data;
			Pack(data.LowerLid, arc);
			block.SetVectorArray(ARC_ID, arc);
			block.SetVector(X_RANGE_ID, data.XRange);
			block.SetVector(IRIS_ID, data.Iris);
			block.SetVector(ANCHOR_ID, data.Anchor);
			block.SetFloat(UNIT_WIDTH_ID, data.UnitWidth);
			block.SetFloat(SIDE_ID, data.Side);
			block.SetFloat(PATH_LENGTH_ID, data.PathLength);
			block.SetVector(EYE_GRADIENT_X_ID, data.EyeGradientX);
			block.SetVector(EYE_GRADIENT_Y_ID, data.EyeGradientY);
			block.SetVector(FACE_RIGHT_ID, data.FaceRight);
			block.SetVector(FACE_UP_ID, data.FaceUp);
			block.SetVector(FACE_FRONT_ID, data.FaceFront);
			block.SetVector(LIGHT_ID, data.LightDirection);
			block.SetFloat(AMOUNT_ID, amount);
			block.SetFloat(DROP_RADIUS_ID, dropRadius);
		}

		private static void Pack(float[] source, Vector4[] target)
		{
			for (int i = 0; i < target.Length; i++)
				target[i] = new Vector4(source[i * 4], source[i * 4 + 1], source[i * 4 + 2], source[i * 4 + 3]);
		}

		// 셰이더는 물막과 고임을 윗눈꺼풀 가장자리 아래에만 그림. 눈꺼풀 메시가 내려온 만큼 이 선도 내려야 눈꺼풀 위에 물이 안 남음
		// 깜빡임 키가 직선이라 두 선 사이의 직선 보간이 메시의 가장자리와 같음
		private void PackUpperLid(float blink)
		{
			for (int i = 0; i < AvatarTearData.ARC_SAMPLES; i++)
				lid[i / 4][i % 4] = Mathf.Lerp(data.UpperLid[i], data.ShutLid[i], blink);
			block.SetVectorArray(LID_ID, lid);
		}

		/// <summary> 한 시각의 상태를 렌더러에 씀. blink 는 지금 얼굴의 깜빡임 세기, fade 는 몸의 근접 비움 비율 </summary>
		public void Write(Renderer target, TearFrame frame, float tearSeconds, float blink, float fade = 0f)
		{
			AvatarCameraFade.Set(block, fade);
			PackUpperLid(blink);
			Pack(frame.Wet, wet);
			block.SetVectorArray(WET_ID, wet);
			block.SetVector(BEAD_ID, new Vector4(frame.BeadPosition, frame.BeadRadius, frame.BeadTail, frame.BeadNeck));
			block.SetVector(POOL_ID, new Vector4(frame.PoolFill, frame.PoolHalfLength, frame.PoolHeight, 0f));
			block.SetFloat(TEAR_TIME_ID, tearSeconds);
			target.SetPropertyBlock(block);
		}
	}
}
