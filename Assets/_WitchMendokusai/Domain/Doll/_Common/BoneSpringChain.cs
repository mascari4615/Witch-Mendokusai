using System;
using UnityEngine;

namespace WitchMendokusai
{
	/// <summary>
	/// 뼈 사슬 (포니테일 등) 의 스프링 흔들림. 몸이 움직이면 뼈 끝이 늦게 따라오며 흔들리다 쉴 자리로 돌아옴
	/// - 계산은 SpringTipMath. 이 컴포넌트는 뼈 상태 (끝점, 속도) 와 뼈 회전 쓰기만 함
	/// - 뼈는 루트부터 끝 순서이고 앞 뼈의 자식. 마지막 뼈는 끝 점일 뿐 돌지 않음 (N 개 뼈 중 N-1 개가 흔들림)
	/// - 애니메이터가 돌리는 뼈는 그 자세를 기준으로, 안 돌리는 뼈는 처음 자세를 기준으로 흔들림. LateUpdate 에서 애니메이션 뒤에 씀
	/// - 걸음 시간은 프레임 deltaTime. 너무 큰 deltaTime (멈춤 뒤) 은 maxStepSeconds 로 잘라 폭주를 막음
	/// - 치마처럼 자식 뼈가 없는 단일 뼈는 못 씀 (끝 점이 없음). 치마 흔들림은 뼈 사슬이 모델에 있어야 함
	/// </summary>
	public sealed class BoneSpringChain : MonoBehaviour
	{
		// 남은 시간을 한 번에 처리하다 터지는 것을 막는 걸음 상한. 0.05 초 (20fps) 보다 느린 프레임은 그만큼만 진행
		[SerializeField, Min(0.001f), Tooltip("한 번에 진행하는 시간의 상한 (초)")] private float maxStepSeconds = 0.05f;
		[SerializeField, Tooltip("루트부터 끝 순서의 뼈. 각 뼈는 앞 뼈의 자식. 2개 이상")] private Transform[] bones;
		[SerializeField, Min(0f), Tooltip("쉴 자리로 끌리는 세기. 클수록 뻣뻣")] private float stiffness = 60f;
		[SerializeField, Min(0f), Tooltip("흔들림이 잦아드는 속도. 클수록 빨리 멎음")] private float damping = 6f;
		[SerializeField, Tooltip("월드 중력 가속도. 머리카락이 처지는 정도")] private Vector3 gravity = new Vector3(0f, -4f, 0f);
		// 마디마다 쌓이므로 전체는 마디 수만큼. 한도가 없으면 갑자기 멈출 때 머리카락이 머리 위로 뒤집힘
		[SerializeField, Range(0f, 180f), Tooltip("한 마디가 쉴 자리에서 벗어나는 각도의 상한 (도)")] private float maxSwingAngle = 20f;

		private Quaternion[] restLocalRotations;
		private Quaternion[] lastWrittenLocalRotations;
		private Vector3[] childRestLocalPositions;
		private float[] lengths;
		private Vector3[] tips;
		private Vector3[] velocities;

		public int BoneCount => bones.Length;

		private void OnEnable() => Initialize();

		/// <summary> 뼈를 확인하고 처음 자세와 길이를 기록해 끝점을 쉴 자리에 놓음. 켜질 때 불림 (EditMode 시험은 직접 부름) </summary>
		public void Initialize()
		{
			if (IsValid() == false)
			{
				enabled = false;
				throw new InvalidOperationException($"{name}: 뼈가 2개 이상이고 모두 채워져 있어야 함");
			}
			int count = bones.Length;
			restLocalRotations = new Quaternion[count];
			lastWrittenLocalRotations = new Quaternion[count];
			childRestLocalPositions = new Vector3[count];
			lengths = new float[count];
			tips = new Vector3[count];
			velocities = new Vector3[count];
			for (int i = 0; i < count; i++)
			{
				restLocalRotations[i] = bones[i].localRotation;
				lastWrittenLocalRotations[i] = bones[i].localRotation;
			}
			for (int i = 0; i < count - 1; i++)
			{
				childRestLocalPositions[i] = bones[i].InverseTransformPoint(bones[i + 1].position);
				lengths[i] = Vector3.Distance(bones[i].position, bones[i + 1].position);
			}
			Snap();
		}

		/// <summary> 끝점을 쉴 자리로 순간이동시키고 속도를 지움. 캐릭터가 순간이동한 뒤에 부름 </summary>
		public void Snap()
		{
			for (int i = 0; i < bones.Length - 1; i++)
			{
				tips[i] = bones[i].TransformPoint(childRestLocalPositions[i]);
				velocities[i] = Vector3.zero;
			}
		}

		private void LateUpdate() => Step(Time.deltaTime);

		/// <summary> deltaTime 만큼 진행해 뼈 회전을 씀 </summary>
		public void Step(float deltaTime)
		{
			float stepSeconds = Mathf.Min(deltaTime, maxStepSeconds);
			ApplyBasePose();
			for (int i = 0; i < bones.Length - 1; i++)
			{
				Vector3 pivot = bones[i].position;
				Vector3 restTip = bones[i].TransformPoint(childRestLocalPositions[i]);
				SpringTipMath.Step(pivot, lengths[i], restTip, ref tips[i], ref velocities[i], stiffness, damping, gravity, stepSeconds, maxSwingAngle);
				Vector3 restDirection = restTip - pivot;
				Vector3 swungDirection = tips[i] - pivot;
				if (restDirection.sqrMagnitude > 0f && swungDirection.sqrMagnitude > 0f)
					bones[i].rotation = Quaternion.FromToRotation(restDirection, swungDirection) * bones[i].rotation;
				lastWrittenLocalRotations[i] = bones[i].localRotation;
			}
		}

		private bool IsValid()
		{
			if (bones == null || bones.Length < 2)
				return false;
			foreach (Transform bone in bones)
			{
				if (bone == null)
					return false;
			}
			return true;
		}

		// 애니메이터가 이번 프레임 덮어쓴 뼈는 그 값을, 아니면 (내가 마지막에 쓴 값 그대로면) 처음 자세를 기준으로 되돌림
		private void ApplyBasePose()
		{
			for (int i = 0; i < bones.Length - 1; i++)
			{
				bool animatedThisFrame = Quaternion.Angle(bones[i].localRotation, lastWrittenLocalRotations[i]) > 0.01f;
				if (animatedThisFrame == false)
					bones[i].localRotation = restLocalRotations[i];
			}
		}
	}
}
