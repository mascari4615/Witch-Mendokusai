using UnityEngine.UIElements;

namespace WitchMendokusai
{
	internal static class ShopPolygon
	{
		public static void WriteFan(MeshWriteData mesh, int vertexCount)
		{
			for (int i = 1; i < vertexCount - 1; i++)
			{
				mesh.SetNextIndex(0);
				mesh.SetNextIndex((ushort)i);
				mesh.SetNextIndex((ushort)(i + 1));
			}
		}
	}
}
