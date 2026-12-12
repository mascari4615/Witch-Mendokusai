using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using VContainer;
using Random = UnityEngine.Random;

namespace WitchMendokusai
{
	public enum TextType
	{
		Normal = 0,
		Critical = 1,

		Heal = 100,

		Exp = 150,

		Warning = 1000
	}

	public class UIFloatingText : MonoBehaviour
	{
		// 풀을 한 번에 몇 개씩 늘릴지. 최초 채울 때와 바닥났을 때 둘 다 같은 값 —
		// 같은 의미의 수치를 두 곳에 박지 않는다. 0 이면 Pop 이 빈 스택을 건드리므로 [Min(1)].
		[SerializeField, Min(1)] private int poolChunkSize = 10;

		[SerializeField] private Transform textsRoot;
		[SerializeField] private GameObject textPrefab;
		private readonly Stack<(Animator animator, TextMeshProUGUI text)> texts = new();

		private InputManager inputManager;

		[Inject]
		public void Construct(InputManager inputManager)
		{
			this.inputManager = inputManager;
		}

		private void Awake()
		{
			for (int i = 0; i < poolChunkSize; i++)
				CreateTextObject();
		}

		private void Start()
		{
			for (int i = 0; i < textsRoot.childCount; i++)
			{
				Animator animator = textsRoot.GetChild(i).GetComponent<Animator>();
				animator.keepAnimatorStateOnDisable = true;
				animator.gameObject.SetActive(false);
				texts.Push((animator, animator.transform.GetChild(0).GetComponent<TextMeshProUGUI>()));
			}
		}

		private void CreateTextObject()
		{
			GameObject newObject = Instantiate(textPrefab, textsRoot);
			Animator animator = newObject.GetComponent<Animator>();
			animator.keepAnimatorStateOnDisable = true;
			animator.gameObject.SetActive(false);
			texts.Push((animator, animator.transform.GetChild(0).GetComponent<TextMeshProUGUI>()));
		}

		private (Animator, TextMeshProUGUI) Pop()
		{
			if (texts.Count == 0)
			{
				for (int i = 0; i < poolChunkSize; i++)
					CreateTextObject();
			}

			return texts.Pop();
		}

		private static readonly WaitForEndOfFrame EndOfFrameWait = new();

		public IEnumerator AniTextUI(TextType textType, string msg, Vector3 worldPos = default)
		{
			(Animator animator, TextMeshProUGUI text) = Pop();

			animator.SetTrigger("POP");
			animator.gameObject.SetActive(true);

			text.text = msg;
			UpdateTextStyle(ref text, textType);

			if (worldPos != default)
				worldPos += Random.insideUnitSphere * .3f;

			Vector3 GetScreenPos()
			{
				if (worldPos == default)
					return (Vector3)AimScreen.Position(inputManager);
				Camera cam = Camera.main;
				return cam != null ? cam.WorldToScreenPoint(worldPos) : animator.transform.position;
			}

			for (float time = 0; time < 1; time += Time.deltaTime)
			{
				animator.transform.position = GetScreenPos();
				yield return EndOfFrameWait; // 카메라 업데이트 후 위치 조정
			}

			animator.gameObject.SetActive(false);
			texts.Push((animator, text));
		}

		public Vector3 GetHorrorPos(Vector3 worldPos)
		{
			Camera cam = Camera.main;
			if (cam == null)
				return Vector3.zero;
			Vector3 screenPos = cam.WorldToScreenPoint(worldPos + Random.insideUnitSphere * .3f);
			return screenPos;
		}

		public static Color ResolveTextColor(TextType textType, string message)
		{
			switch (textType)
			{
				case TextType.Critical:
					return new Color(1f, 110f / 255f, 86f / 255f);
				case TextType.Heal:
					return new Color(0.45f, 0.96f, 0.62f, 1f);
				case TextType.Exp:
					return new Color(0.48f, 0.86f, 1f, 1f);
				case TextType.Warning:
					return Color.yellow;
				default:
					if (string.IsNullOrEmpty(message) == false)
					{
						if (message.IndexOf("Up", System.StringComparison.OrdinalIgnoreCase) >= 0)
							return new Color(0.55f, 0.96f, 0.68f, 1f);
						if (message.IndexOf("Down", System.StringComparison.OrdinalIgnoreCase) >= 0)
							return new Color(1f, 0.52f, 0.48f, 1f);
					}
					return Color.white;
			}
		}

		private void UpdateTextStyle(ref TextMeshProUGUI text, TextType textType)
		{
			text.color = ResolveTextColor(textType, text.text);

			if (textType == TextType.Critical)
				text.text = $"크리티컬!\n{text.text}";
		}
	}
}