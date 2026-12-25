using System.Linq;
using Unity.Cinemachine;
using UnityEngine;

namespace WitchMendokusai
{
	// CameraManager 의 대화 얼굴 샷. 전용 카메라 하나를 직접 움직이고 우선순위만 올렸다 내림
	// 다른 카메라 값은 안 건드리므로 되돌릴 것은 우선순위와 인물 표시뿐
	public partial class CameraManager
	{
		private const int TALK_PRIORITY = 3000;
		private const int TALK_IDLE_PRIORITY = -1;
		private const int TALK_HIT_BUFFER_SIZE = 16;

		private RaycastHit[] talkHits = new RaycastHit[TALK_HIT_BUFFER_SIZE];
		private CinemachineCamera talkCamera;
		private ITalkFigure talkSpeaker;
		private ITalkFigure talkListener;
		private bool isTalkListenerHidden;
		private TalkCameraShot talkShot;
		private float talkHeadHeight;
		private Vector3 talkDirection;

		public bool IsTalkFocused { get; private set; }

		/// <summary>speaker 의 머리를 크게 잡음. 자유 위치 카메라이거나 양쪽 다 벽에 막혀 자리가 없으면 거절</summary>
		/// <param name="listener">speaker 가 마주 보는 상대. 이쪽이 얼굴 정면</param>
		public bool FocusTalk(ITalkFigure speaker, ITalkFigure listener, TalkCameraShot shot)
		{
			// 말하는 사람만 바뀌면 화면이 바로 넘어가므로 상대도 바로 숨김
			bool isCut = IsTalkFocused;
			ReleaseTalkFocus();
			if (IsFreePositionMode)
				return false;

			Transform body = speaker.Body;
			talkSpeaker = speaker;
			talkListener = listener;
			talkShot = shot;
			talkHeadHeight = speaker.Head.position.y - body.position.y + shot.HeadCenterHeight;

			Vector3 front = listener.Body.position - body.position;
			front.y = 0f;
			front = front.sqrMagnitude > 0.0001f ? front.normalized : body.forward;
			Vector3 first = Quaternion.Euler(0f, shot.SideAngle, 0f) * front;
			Vector3 second = Quaternion.Euler(0f, -shot.SideAngle, 0f) * front;
			float firstDistance = ClearTalkDistance(first);
			float secondDistance = ClearTalkDistance(second);
			talkDirection = firstDistance >= secondDistance ? first : second;
			if (Mathf.Max(firstDistance, secondDistance) < shot.MinimumDistance)
				return false;

			if (talkCamera == null)
				talkCamera = CreateTalkCamera();
			talkCamera.Lens.FieldOfView = shot.FieldOfView;
			IsTalkFocused = true;
			ApplyTalkPose();
			talkCamera.Priority = TALK_PRIORITY;
			talkSpeaker.SetTalkVisible(true);
			if (isCut)
				HideTalkListener(talkCamera.transform.position);
			return true;
		}

		/// <summary>원래 카메라로. 여러 번 불러도 됨</summary>
		public void ReleaseTalkFocus()
		{
			if (IsTalkFocused == false)
				return;
			IsTalkFocused = false;
			if (talkCamera != null)
				talkCamera.Priority = TALK_IDLE_PRIORITY;
			isTalkListenerHidden = false;
			// 씬이 내려가는 중에는 먼저 없어졌을 수 있음
			if (IsAlive(talkSpeaker))
				talkSpeaker.RestoreTalkVisibility();
			if (IsAlive(talkListener))
				talkListener.RestoreTalkVisibility();
		}

		private void TickTalkFocus()
		{
			if (IsTalkFocused == false)
				return;
			// 인물이 사라지거나 (씬 이동, 숨김) 자유 위치 카메라로 바뀜
			if (IsAlive(talkSpeaker) == false || IsAlive(talkListener) == false || talkSpeaker.Body.gameObject.activeInHierarchy == false || IsFreePositionMode)
			{
				ReleaseTalkFocus();
				return;
			}
			ApplyTalkPose();
			HideTalkListener(cinemachineBrain.transform.position);
		}

		private static bool IsAlive(ITalkFigure figure) => figure.Body != null;

		private void ApplyTalkPose()
		{
			float distance = Mathf.Max(ClearTalkDistance(talkDirection), talkShot.MinimumDistance);
			Pose pose = TalkPose(TalkHeadPosition, talkDirection, distance, talkShot, cinemachineBrain.OutputCamera.aspect);
			talkCamera.transform.SetPositionAndRotation(pose.position, pose.rotation);
		}

		private Vector3 TalkHeadPosition => talkSpeaker.Body.position + (Vector3.up * talkHeadHeight);

		/// <summary>머리가 화면의 정한 자리에 오는 카메라 자리와 회전</summary>
		/// <param name="direction">머리에서 카메라로 가는 수평 방향</param>
		/// <param name="depth">카메라 앞쪽으로 잰 머리까지의 깊이</param>
		public static Pose TalkPose(Vector3 head, Vector3 direction, float depth, TalkCameraShot shot, float aspect)
		{
			float halfHeight = Mathf.Tan(shot.FieldOfView * 0.5f * Mathf.Deg2Rad);
			Vector3 headInView = new(
				((shot.HeadViewportPosition.x * 2f) - 1f) * halfHeight * aspect,
				((shot.HeadViewportPosition.y * 2f) - 1f) * halfHeight,
				1f);
			// 머리가 화면 옆으로 비낀 만큼 카메라를 돌려, 얼굴이 보이는 각은 direction 그대로
			float screenYaw = Mathf.Atan(headInView.x) * Mathf.Rad2Deg;
			Quaternion rotation = Quaternion.LookRotation(-direction, Vector3.up) * Quaternion.Euler(shot.Pitch, -screenYaw, 0f);
			return new Pose(head - (rotation * headInView * depth), rotation);
		}

		// 머리에서 카메라 자리까지 벽 (GroundSurface) 없이 갈 수 있는 깊이. 투명해질 수 있는 물체는 당기지 않고 비움
		private float ClearTalkDistance(Vector3 direction)
		{
			Vector3 head = TalkHeadPosition;
			Vector3 toCamera = TalkPose(head, direction, talkShot.Distance, talkShot, cinemachineBrain.OutputCamera.aspect).position - head;
			float length = toCamera.magnitude;
			int hitCount;
			// 표본 포화 시 확장 후 재조회, 가까운 벽 누락 방지
			while ((hitCount = Physics.SphereCastNonAlloc(head, talkShot.WallProbeRadius, toCamera / length, talkHits, length, ~0, QueryTriggerInteraction.Ignore)) == talkHits.Length)
				System.Array.Resize(ref talkHits, talkHits.Length * 2);

			float clear = length;
			for (int index = 0; index < hitCount; index++)
			{
				Collider surface = talkHits[index].collider;
				if (surface.transform.IsChildOf(talkSpeaker.Body) || surface.GetComponentInParent<GroundSurface>() == null)
					continue;
				if (surface.TryGetComponent(out CameraFadeObstacle obstacle) && obstacle.CanFade)
				{
					obstacle.RequestFade();
					continue;
				}
				clear = Mathf.Min(clear, Mathf.Max(0f, talkHits[index].distance - talkShot.WallPadding));
			}
			return talkShot.Distance * clear / length;
		}

		private void HideTalkListener(Vector3 cameraPosition)
		{
			if (isTalkListenerHidden)
				return;
			Vector3 offset = talkListener.Body.position - cameraPosition;
			offset.y = 0f;
			if (offset.magnitude > talkShot.ListenerHideDistance)
				return;
			isTalkListenerHidden = true;
			talkListener.SetTalkVisible(false);
		}

		// 렌즈와 화면 효과는 기존 NPC 카메라와 같게
		private CinemachineCamera CreateTalkCamera()
		{
			GameObject holder = new("Camera_Talk");
			holder.transform.SetParent(transform, false);
			CinemachineCamera created = holder.AddComponent<CinemachineCamera>();
			created.Priority = TALK_IDLE_PRIORITY;
			CinemachineCamera npcCamera = cameras.First(cam => cam.UICameraMode == UICameraMode.NPC).CinemachineCamera;
			created.Lens = npcCamera.Lens;
			holder.AddComponent<CinemachineVolumeSettings>().Profile = npcCamera.GetComponent<CinemachineVolumeSettings>().Profile;
			return created;
		}
	}
}
