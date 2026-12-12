using UnityEngine;

namespace WitchMendokusai
{
	public class LookAtScreenCenter : MonoBehaviour
	{
		// 스크린 스페이스 중앙을 바라보도록 한다.
		// 이때 회전값은 정반대 방향으로 이루어진다.

		private Camera cachedCamera;

		private void Update()
		{
			if (cachedCamera == null || cachedCamera.isActiveAndEnabled == false)
				cachedCamera = Camera.main;
			if (cachedCamera == null)
			{
				return;
			}
			transform.LookAt(cachedCamera.transform.position);
			transform.Rotate(0, 180, 0);
		}
	}
}