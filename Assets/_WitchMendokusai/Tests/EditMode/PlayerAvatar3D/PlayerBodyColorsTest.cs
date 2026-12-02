using NUnit.Framework;
using UnityEngine;

namespace WitchMendokusai.Tests
{
	// 3D 몸 색 합성기: 인형 색, 옷 색, 상태이상, 번쩍임이 같은 색 속성을 서로 지우지 않고 합쳐 쓰는지
	public class PlayerBodyColorsTest
	{
		private GameObject root;
		private Material unlit;
		private Material toon;
		private MeshRenderer unlitRenderer;
		private MeshRenderer toonRenderer;
		private UnitStatusConfig config;
		private readonly MaterialPropertyBlock block = new();

		[SetUp]
		public void SetUp()
		{
			root = new GameObject("PlayerBodyColorsTestRoot");
			unlit = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
			unlit.SetColor("_BaseColor", new Color(0.8f, 0.6f, 0.4f, 1f));
			toon = new Material(Shader.Find("WM/Toon Surface"));
			toon.SetColor("_BaseColor", Color.white);
			toon.SetFloat("_OutlineWidth", 0.002f);
			toonRenderer = MakeCube(toon);
			unlitRenderer = MakeCube(unlit);
			config = ScriptableObject.CreateInstance<UnitStatusConfig>();
		}

		[TearDown]
		public void TearDown()
		{
			Object.DestroyImmediate(root);
			Object.DestroyImmediate(unlit);
			Object.DestroyImmediate(toon);
			Object.DestroyImmediate(config);
		}

		private MeshRenderer MakeCube(Material material)
		{
			GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
			cube.transform.SetParent(root.transform, false);
			MeshRenderer meshRenderer = cube.GetComponent<MeshRenderer>();
			meshRenderer.sharedMaterial = material;
			return meshRenderer;
		}

		private Color BaseColorOf(Renderer meshRenderer)
		{
			meshRenderer.GetPropertyBlock(block, 0);
			return block.GetColor("_BaseColor");
		}

		private PlayerBodyColors BoundColors()
		{
			PlayerBodyColors colors = new();
			colors.Bind(new Renderer[] { toonRenderer, unlitRenderer });
			return colors;
		}

		[Test]
		public void Bind_skips_sprites_and_missing_renderers()
		{
			GameObject spriteObject = new("Sprite", typeof(SpriteRenderer));
			spriteObject.transform.SetParent(root.transform, false);
			PlayerBodyColors colors = new();
			colors.Bind(new Renderer[] { spriteObject.GetComponent<SpriteRenderer>(), null, unlitRenderer, toonRenderer });
			Assert.AreEqual(2, colors.SlotCount);
		}

		[Test]
		public void Form_and_outfit_tints_multiply_the_material_color_and_survive_a_status()
		{
			PlayerBodyColors colors = BoundColors();
			colors.SetFormTint(new Color(0.5f, 1f, 1f, 1f));
			colors.SetOutfitTint(new Color(1f, 0.5f, 1f, 0.2f));
			Color expected = new(0.4f, 0.3f, 0.4f, 1f);
			Color unlitColor = BaseColorOf(unlitRenderer);
			Assert.That(unlitColor.r, Is.EqualTo(expected.r).Within(1e-5f));
			Assert.That(unlitColor.g, Is.EqualTo(expected.g).Within(1e-5f));
			Assert.That(unlitColor.a, Is.EqualTo(1f).Within(1e-5f), "옷 색의 알파는 안 건드림");

			colors.SetStatus(new Color(0f, 0f, 1f, 1f), Color.clear, config);
			Assert.That(BaseColorOf(unlitRenderer).b, Is.EqualTo(1f).Within(1e-5f));
			colors.ClearStatus();
			Assert.That(BaseColorOf(unlitRenderer).r, Is.EqualTo(expected.r).Within(1e-5f), "상태가 끝나면 인형 색과 옷 색으로 돌아옴");
		}

		[Test]
		public void Flash_and_status_do_not_erase_each_other()
		{
			PlayerBodyColors colors = BoundColors();
			colors.SetStatus(new Color(0f, 1f, 0f, 1f), Color.clear, config);
			colors.SetFlash(new Color(1f, 0f, 0f, 1f), 1f);
			Color flashed = BaseColorOf(unlitRenderer);
			Assert.That(flashed.g, Is.EqualTo(0f).Within(1e-5f), "번쩍임 색 (빨강) 이 초록 상태 색 위에 곱해져 초록이 사라짐");

			colors.ClearFlash();
			Color afterFlash = BaseColorOf(unlitRenderer);
			Assert.That(afterFlash.g, Is.EqualTo(1f).Within(1e-5f), "번쩍임이 끝나도 상태 색이 남음");
		}

		[Test]
		public void Rim_uses_outline_properties_on_toon_and_a_color_blend_on_unlit()
		{
			PlayerBodyColors colors = BoundColors();
			Color rim = new(1f, 0.35f, 0.6f, 1f);
			colors.SetStatus(Color.clear, rim, config);

			toonRenderer.GetPropertyBlock(block, 0);
			Assert.That(block.GetFloat("_OutlineWidth"), Is.EqualTo(config.RimOutlineWidth3D).Within(1e-6f));
			Assert.That(block.GetColor("_OutlineTint").r, Is.EqualTo(rim.r * config.RimOutlineBrightness3D).Within(1e-5f));
			Assert.That(BaseColorOf(toonRenderer), Is.EqualTo(Color.white), "테두리가 있는 재질은 몸 색을 안 섞음");

			Color unlitColor = BaseColorOf(unlitRenderer);
			Assert.That(unlitColor.g, Is.EqualTo(Mathf.Lerp(0.6f, rim.g, config.RimTintBlend3D)).Within(1e-5f));

			colors.ClearStatus();
			toonRenderer.GetPropertyBlock(block, 0);
			Assert.That(block.GetFloat("_OutlineWidth"), Is.EqualTo(0.002f).Within(1e-6f), "테두리 두께가 재질 값으로 돌아옴");
		}

		[Test]
		public void Layers_set_before_bind_apply_at_bind()
		{
			PlayerBodyColors colors = new();
			colors.SetFormTint(new Color(0.5f, 0.5f, 0.5f, 1f));
			colors.Bind(new Renderer[] { unlitRenderer });
			Assert.That(BaseColorOf(unlitRenderer).r, Is.EqualTo(0.4f).Within(1e-5f));
		}
	}
}
