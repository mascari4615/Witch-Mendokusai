using System;
using UnityEngine;
using WitchMendokusai.DomainSDK.Homestead;

namespace WitchMendokusai
{
	// 고른 모자와 물들임을 조작 인형에 입힘. 인형이 새로 묶일 때와 옷장이 바뀔 때
	// 겉모습만. 판 중 형태 (변신) 는 자기 색을 덮어쓰고, 다음 묶임에서 되돌아옴
	// 모자: 2D 는 머리 그림 위에, 3D 모델은 머리 뼈에 붙임 (같은 아이콘 그림을 카메라를 보는 판으로). 머리 뼈를 못 찾으면 모자만 안 그림
	public sealed class HomesteadCostumeDresser : IDisposable
	{
		private const string HAT_NAME = "HomesteadHat";
		private const float HAT_LIFT = 0.18f;
		private const int HAT_ORDER_STEP = 1;

		private readonly HomesteadSim sim;
		private PlayerObject player;
		private SpriteRenderer hat;
		private HomesteadHatMount3D hatMount3D;
		private string shownHat = string.Empty;
		private string shownOutfit = string.Empty;

		public HomesteadCostumeDresser(HomesteadSim sim)
		{
			this.sim = sim;
			sim.Changed += Refresh;
			EventBusBridge.Subscribe<PlayerObjectBoundEvent>(OnBound);
			PlayerObject current = PlayerProvider.Instance != null ? PlayerProvider.Instance.CurrentObject : null;
			if (current != null)
				Dress(current);
		}

		public void Dispose()
		{
			sim.Changed -= Refresh;
			EventBusBridge.Unsubscribe<PlayerObjectBoundEvent>(OnBound);
			if (player != null)
				player.OnAvatarApplied -= Refresh;
			if (hat != null)
				UnityEngine.Object.Destroy(hat.gameObject);
		}

		private void OnBound(PlayerObjectBoundEvent evt) => Dress((PlayerObject)evt.Object);

		private void Dress(PlayerObject target)
		{
			// 설정을 바꿔 모델이 갈아 끼워지면 모자를 새 모델의 머리 뼈에 다시 붙임
			if (player != null)
				player.OnAvatarApplied -= Refresh;
			player = target;
			player.OnAvatarApplied += Refresh;
			shownHat = string.Empty;
			shownOutfit = string.Empty;
			Refresh();
		}

		private void Refresh()
		{
			if (player == null)
				return;
			ApplyHat(sim.WornIn(CostumeSlot.Hat));
			ApplyOutfit(sim.WornIn(CostumeSlot.Outfit));
		}

		private void ApplyHat(string costumeId)
		{
			if (hat != null && hat.transform.parent != HatParent())
			{
				UnityEngine.Object.Destroy(hat.gameObject);
				hat = null;
				hatMount3D = null;
			}
			if (costumeId.Length == 0)
			{
				if (hat != null)
					hat.enabled = false;
				shownHat = costumeId;
				return;
			}
			if (hat == null)
				hat = player.IsAvatar3D ? MakeHat3D() : MakeHat();
			// 3D 모델의 머리 뼈가 없으면 모자를 안 그림 (이유는 PlayerAvatar 가 한 번 로그)
			if (hat == null)
			{
				shownHat = costumeId;
				return;
			}
			if (shownHat == costumeId && hat.enabled)
				return;
			hat.sprite = HomesteadArt.Instance.Icon(costumeId);
			hat.enabled = true;
			if (hatMount3D != null)
				hatMount3D.Fit(hat.sprite);
			shownHat = costumeId;
		}

		// 모자가 붙어 있어야 할 부모. 3D 는 머리 뼈 (없으면 null), 2D 는 머리 그림
		private Transform HatParent()
		{
			if (player.IsAvatar3D == false)
				return player.HeadSprite.transform;
			return player.TryGetHatMount(out HatMount mount) ? mount.Parent : null;
		}

		private SpriteRenderer MakeHat3D()
		{
			if (player.TryGetHatMount(out HatMount mount) == false)
				return null;
			SpriteRenderer head = player.HeadSprite;
			GameObject hatObject = new(HAT_NAME);
			hatObject.layer = head.gameObject.layer;
			hatObject.transform.SetParent(mount.Parent, false);
			SpriteRenderer made = hatObject.AddComponent<SpriteRenderer>();
			made.sharedMaterial = head.sharedMaterial;
			made.sortingLayerID = head.sortingLayerID;
			made.sortingOrder = head.sortingOrder + HAT_ORDER_STEP;
			// 1인칭 숨김 (머리 그림 enabled 끔) 을 같이 따라감
			hatObject.AddComponent<HomesteadHatFollower>().Follow(head, made);
			hatMount3D = hatObject.AddComponent<HomesteadHatMount3D>();
			hatMount3D.Init(mount);
			return made;
		}

		private SpriteRenderer MakeHat()
		{
			SpriteRenderer head = player.HeadSprite;
			GameObject hatObject = new(HAT_NAME);
			hatObject.layer = head.gameObject.layer;
			hatObject.transform.SetParent(head.transform, false);
			hatObject.transform.localPosition = new Vector3(0f, head.sprite.bounds.max.y - HAT_LIFT, 0f);
			hatObject.transform.localScale = Vector3.one * (head.sprite.bounds.size.x * 0.9f);
			SpriteRenderer made = hatObject.AddComponent<SpriteRenderer>();
			made.sharedMaterial = head.sharedMaterial;
			made.sortingLayerID = head.sortingLayerID;
			made.sortingOrder = head.sortingOrder + HAT_ORDER_STEP;
			hatObject.AddComponent<HomesteadHatFollower>().Follow(head, made);
			return made;
		}

		private void ApplyOutfit(string costumeId)
		{
			if (shownOutfit == costumeId)
				return;
			Color tint = Color.white;
			if (costumeId.Length > 0)
				ColorUtility.TryParseHtmlString(sim.Catalog.Get<CostumeDef>(costumeId).Look, out tint);
			player.SetOutfitTint(tint);
			shownOutfit = costumeId;
		}
	}

	// 3D 모델 머리 뼈에 붙은 모자. 그림이 카메라를 보게 돌리고 (2D 묶음이 카메라를 보게 도는 PlayerRotation.FaceSpritesToCamera 와 같은 방식),
	// 모자 그림이 바뀔 때마다 크기와 자리를 맞춤
	public sealed class HomesteadHatMount3D : MonoBehaviour
	{
		private HatMount mount;

		public void Init(HatMount hatMount) => mount = hatMount;

		// 그림 가로가 mount.WorldWidth 가 되게 하고, 그림 아래 끝이 mount.LocalBottom 에 오게 (그림 기준점이 가운데가 아니어도 맞음)
		public void Fit(Sprite sprite)
		{
			Bounds bounds = sprite.bounds;
			float worldSize = mount.WorldWidth / bounds.size.x;
			Vector3 parentScale = mount.Parent.lossyScale;
			transform.localScale = new Vector3(worldSize / parentScale.x, worldSize / parentScale.y, worldSize / parentScale.z);
			// 위로 올리는 길이는 월드 기준. 뼈 축 방향은 모델마다 달라 로컬 벡터로 환산
			transform.localPosition = mount.LocalBottom + mount.Parent.InverseTransformVector(Vector3.up * (-bounds.min.y * worldSize));
		}

		private void LateUpdate()
		{
			Camera cam = Camera.main;
			if (cam == null)
				return;
			Vector3 cameraAngles = cam.transform.eulerAngles;
			transform.rotation = Quaternion.Euler(cameraAngles.x, cameraAngles.y, 0f);
		}
	}

	// 머리 그림의 좌우 뒤집힘과 보임을 따라감
	public sealed class HomesteadHatFollower : MonoBehaviour
	{
		private SpriteRenderer head;
		private SpriteRenderer hat;

		public void Follow(SpriteRenderer headRenderer, SpriteRenderer hatRenderer)
		{
			head = headRenderer;
			hat = hatRenderer;
		}

		private void LateUpdate()
		{
			hat.flipX = head.flipX;
			hat.forceRenderingOff = head.enabled == false;
		}
	}
}
