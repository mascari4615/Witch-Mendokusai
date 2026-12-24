using System;
using System.Collections.Generic;
using VContainer;
using VContainer.Unity;

namespace WitchMendokusai
{
	/// <summary>방 놀이 갈래 (월세 내는 날, 오늘도 출근 안 함) 가 자기를 심는 자리. 목록은 FeatureManifest</summary>
	public sealed class RoomGamesFeature : IFeatureInstaller
	{
		public string Id => "roomGames";

		// 자료는 글 파일. 전용 DataSO 없음
		public void RegisterDataTypes(IDictionary<Type, string> assetPrefixes)
		{
		}

		public bool InstallScene(IContainerBuilder builder, SingletonCatalog catalog)
		{
			builder.RegisterComponentInNewPrefab(catalog.Get<RoomGameModeController>(), Lifetime.Scoped);
			return true;
		}

		public void ResolveScene(IObjectResolver container) => BootGuard.EagerResolve<RoomGameModeController>(container, "Scene");

		public IFeatureSaveSlice CreateSaveSlice() => new RoomGameSaveSlice();
	}
}
