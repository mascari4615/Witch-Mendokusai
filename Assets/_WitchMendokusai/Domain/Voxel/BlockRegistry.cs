using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace WitchMendokusai
{
	/// <summary>
	/// 모든 BlockData를 모아 RuntimeId를 부여하는 글로벌 레지스트리.
	/// Air = RuntimeId 0 보장. 그 외 블록은 Identifier 사전순으로 1, 2, 3...
	/// 부팅 시 Initialize(blocks) 호출 필요. RuntimeId는 직렬화 안 됨 — 세이브에는 Identifier(palette) 사용.
	/// </summary>
	public static class BlockRegistry
	{
		private static readonly Dictionary<string, BlockData> byIdentifier = new();
		private static readonly List<BlockData> byRuntimeId = new();

		public static int Count => byRuntimeId.Count;
		public static IReadOnlyList<BlockData> All => byRuntimeId;
		public static bool IsInitialized => byRuntimeId.Count > 0;

		public static void Initialize(IEnumerable<BlockData> blocks)
		{
			byIdentifier.Clear();
			byRuntimeId.Clear();

			if (blocks == null)
				return;

			List<BlockData> sourceList = new();
			BlockData air = null;
			foreach (BlockData block in blocks)
			{
				if (block == null)
					continue;
				sourceList.Add(block);
				if (air == null && block.Identifier == VoxelConstants.AIR_IDENTIFIER)
					air = block;
			}

			if (air == null)
			{
				Debug.LogError($"[BlockRegistry] Air block ({VoxelConstants.AIR_IDENTIFIER}) not found. Other blocks not registered.");
				return;
			}

			RegisterInternal(air);

			List<BlockData> rest = new(sourceList.Count);
			for (int i = 0; i < sourceList.Count; i++)
			{
				BlockData candidate = sourceList[i];
				if (candidate != air && byIdentifier.ContainsKey(candidate.Identifier) == false)
					rest.Add(candidate);
			}
			rest.Sort((a, b) => System.StringComparer.Ordinal.Compare(a.Identifier, b.Identifier));

			for (int i = 0; i < rest.Count; i++)
				RegisterInternal(rest[i]);
		}

		private static void RegisterInternal(BlockData block)
		{
			if (byIdentifier.ContainsKey(block.Identifier))
			{
				Debug.LogWarning($"[BlockRegistry] Duplicate identifier ignored: {block.Identifier}");
				return;
			}

			ushort runtimeId = (ushort)byRuntimeId.Count;
			block.AssignRuntimeId(runtimeId);
			byIdentifier[block.Identifier] = block;
			byRuntimeId.Add(block);
		}

		public static BlockData GetByRuntimeId(ushort runtimeId)
		{
			if (runtimeId >= byRuntimeId.Count)
				return null;
			return byRuntimeId[runtimeId];
		}

		public static BlockData GetByIdentifier(string identifier)
		{
			byIdentifier.TryGetValue(identifier, out BlockData block);
			return block;
		}
	}
}
