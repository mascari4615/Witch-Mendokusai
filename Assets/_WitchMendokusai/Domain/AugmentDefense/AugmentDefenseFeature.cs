using System;
using System.Collections.Generic;
using VContainer;
using VContainer.Unity;

namespace WitchMendokusai
{
	/// <summary>증강 타워 디펜스 갈래가 자기를 심는 자리. 목록은 FeatureManifest</summary>
	public sealed class AugmentDefenseFeature : IFeatureInstaller
	{
		public string Id => "augmentDefense";

		// 자료는 글 파일 (AugmentDefenseContent.json). 전용 DataSO 없음
		public void RegisterDataTypes(IDictionary<Type, string> assetPrefixes)
		{
		}

		public bool InstallScene(IContainerBuilder builder, SingletonCatalog catalog)
		{
			builder.RegisterComponentInNewPrefab(catalog.Get<AugmentDefenseModeController>(), Lifetime.Scoped);
			return true;
		}

		public void ResolveScene(IObjectResolver container) => BootGuard.EagerResolve<AugmentDefenseModeController>(container, "Scene");

		public IFeatureSaveSlice CreateSaveSlice() => new AugmentDefenseSaveSlice();
	}
}
