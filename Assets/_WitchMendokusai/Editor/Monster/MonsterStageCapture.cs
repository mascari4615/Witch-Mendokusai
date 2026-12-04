using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace WitchMendokusai
{
	// 몬스터 무대 촬영. 개발자 진열장 판 (물결이 없는 조용한 판) 에 고른 몬스터를 불사 허수아비로 한 줄 세우고, 3D 와 2D 로 번갈아 시간이 흐르는 프레임을 찍어
	// 몬스터마다 한 장 (위 줄 3D, 아래 줄 2D, 가로가 시간) 으로 합침. 쓰던 임시 소환 스크립트와 외부 반복 호출을 이 하나로 대신함
	// - 진열장의 전체 격자는 쓰지 않음 (이웃이 가리고, 한 칸이 터지면 뒤 칸이 안 나옴). 이 도구가 고른 것만 따로 세우고, 못 세운 몬스터는 이유를 적고 다음으로 넘어감
	// - 3D 쪽에서 잰 구도를 2D 쪽에도 써서 크기를 견줄 수 있음. 3D 몸은 카메라를 마주 보게 돌림
	// Play 중에 부름 (unity script eval). Start 는 바로 돌아오고 EditorApplication.update 로 진행, Status 로 끝을 봄. 사용자의 몬스터 표현 설정은 끝나면 되돌림
	public static class MonsterStageCapture
	{
		private const int CELL_WIDTH = 280;
		private static readonly int CELL_HEIGHT = 320;
		private const float FOV = 30f;
		private const float SETTLE_SECONDS = 1.6f;
		private static readonly float MIN_DISTANCE = 2.2f;
		// 몸을 감싸는 구 지름 대비 여백 배율
		private const float FRAME_MARGIN = 1.05f;
		private static readonly float FOCUS_HEIGHT = 0.5f;
		// 몸 앞이 +Z 라 카메라 (+Z 쪽을 봄) 를 마주 보게 돌리는 각도
		private const float FACE_CAMERA_YAW = 180f;
		// 한 줄 간격과 주인공 앞 거리. 간격이 커서 한 장을 찍을 때 이웃이 화면에 안 들어옴
		private const float ROW_SPACING = 6f;
		private const float ROW_FORWARD = 9f;

		private enum Phase { Idle = 0, Enter = 1, Settle3D = 2, Capture3D = 3, Settle2D = 4, Capture2D = 5, Done = 6 }

		private sealed class Cell
		{
			public int Id;
			public Monster Data;
			public MonsterObject Object;
			public Vector3 Home;
			public Texture2D[] ThreeD;
			public Texture2D[] TwoD;
			public string Note = string.Empty;
			// 3D 쪽에서 잰 구도를 2D 쪽에도 씀. 같은 거리라야 크기를 견줄 수 있음
			public float Distance;
			public float FocusHeight;
		}

		private static Phase phase = Phase.Idle;
		private static List<Cell> cells;
		private static int frames;
		private static float gapSeconds;
		private static string outputDirectory;
		private static int frameIndex;
		private static double nextAt;
		private static bool savedUse3D;
		private static string result = "idle";

		public static string Status() => phase == Phase.Idle || phase == Phase.Done ? result : $"running {phase} frame {frameIndex}/{frames}";

		public static string Start(int[] ids, int frameCount, float gap, string directory)
		{
			if (EditorApplication.isPlaying == false)
				return "not playing";
			if (phase != Phase.Idle && phase != Phase.Done)
				return "busy " + Status();
			cells = new List<Cell>();
			foreach (int id in ids)
				cells.Add(new Cell { Id = id, ThreeD = new Texture2D[frameCount], TwoD = new Texture2D[frameCount] });
			frames = frameCount;
			gapSeconds = gap;
			outputDirectory = directory;
			Directory.CreateDirectory(outputDirectory);
			savedUse3D = MonsterViewSettings.Use3D;
			EditorUtility.audioMasterMute = true;
			phase = Phase.Enter;
			result = "started";
			EditorApplication.update += Tick;
			return "started";
		}

		private static void Tick()
		{
			try
			{
				Step();
			}
			catch (System.Exception exception)
			{
				Finish("error " + exception);
			}
		}

		private static void Step()
		{
			if (EditorApplication.isPlaying == false)
			{
				Finish("play stopped");
				return;
			}
			if (EditorApplication.timeSinceStartup < nextAt)
				return;
			switch (phase)
			{
				case Phase.Enter:
					if (EnterShowcase() == false)
						return;
					BeginPass(true, Phase.Settle3D);
					break;
				case Phase.Settle3D:
					FaceAll();
					phase = Phase.Capture3D;
					break;
				case Phase.Capture3D:
					CaptureFrame(true);
					frameIndex++;
					nextAt = EditorApplication.timeSinceStartup + gapSeconds;
					if (frameIndex < frames)
						return;
					BeginPass(false, Phase.Settle2D);
					break;
				case Phase.Settle2D:
					FaceAll();
					phase = Phase.Capture2D;
					break;
				case Phase.Capture2D:
					CaptureFrame(false);
					frameIndex++;
					nextAt = EditorApplication.timeSinceStartup + gapSeconds;
					if (frameIndex < frames)
						return;
					Finish(WriteSheets());
					break;
			}
		}

		// 로비에서 시작해 진열장 판까지. 돌아오는 값은 진열장 판에 들어왔나
		private static bool EnterShowcase()
		{
			if (DungeonManager.Instance == null)
			{
				if (LobbyManager.Instance != null && Object.FindAnyObjectByType<DataManager>() is DataManager data && data.IsDataLoaded)
					LobbyManager.Instance.StartGame();
				nextAt = EditorApplication.timeSinceStartup + 2d;
				return false;
			}
			if (DevWindowController.Instance == null)
			{
				nextAt = EditorApplication.timeSinceStartup + 2d;
				return false;
			}
			DevShowcase showcase = DevWindowController.Instance.Showcase;
			if (DungeonManagerBridge.IsDungeon == false)
			{
				showcase.Enter();
				nextAt = EditorApplication.timeSinceStartup + 4d;
				return false;
			}
			if (DungeonManager.Instance.CurDungeon != showcase.Data.Dungeon)
			{
				Finish("in another dungeon, return to the lobby first");
				return false;
			}
			// 진열장 격자는 걷어 냄. 무대는 이 도구가 따로 세움
			showcase.Release();
			Time.timeScale = 1f;
			PlayerProvider.Instance.CurrentObject.SkillHandler.AutoCastEnabled = false;
			SetPlayerVisible(false);
			return true;
		}

		// 한 갈래 시작: 표현 설정을 바꾸고 앞 갈래의 몬스터를 내리고 새로 세움
		private static void BeginPass(bool threeD, Phase next)
		{
			MonsterViewSettings.Use3D = threeD;
			foreach (Cell cell in cells)
				Despawn(cell);
			SpawnAll(threeD);
			nextAt = EditorApplication.timeSinceStartup + SETTLE_SECONDS;
			frameIndex = 0;
			phase = next;
		}

		private static void Despawn(Cell cell)
		{
			if (cell.Object != null)
				cell.Object.gameObject.SetActive(false);
			cell.Object = null;
		}

		private static void SpawnAll(bool threeD)
		{
			Vector3 origin = PlayerProvider.Instance.Current.transform.position;
			for (int index = 0; index < cells.Count; index++)
			{
				Cell cell = cells[index];
				cell.Home = origin + new Vector3((index - (cells.Count - 1) * 0.5f) * ROW_SPACING, 0f, ROW_FORWARD);
				try
				{
					cell.Data ??= SOHelper.Get<Monster>(cell.Id);
					GameObject spawned = ObjectPoolManager.Instance.Spawn(cell.Data.Prefab);
					spawned.transform.position = cell.Home;
					MonsterObject monster = spawned.GetComponent<MonsterObject>();
					monster.Init(cell.Data);
					spawned.SetActive(true);
					DevShowcaseLease.Take(monster, cell);
					monster.UnitMovement.Teleport(cell.Home);
					cell.Object = monster;
					if (threeD)
						cell.Note = monster.GetComponentInChildren<MonsterMeshBody>() != null ? "3D body yaw " + CameraFacingYaw().ToString("F0") : "no 3D body (2D fallback)";
				}
				catch (System.Exception exception)
				{
					// 한 마리가 못 서도 나머지는 계속. 이유를 표에 남김
					cell.Note = "spawn failed: " + exception.GetType().Name + " " + exception.Message;
					cell.Object = null;
				}
			}
		}

		// 돌린 값은 다음 프레임 LateUpdate 에서 적용되므로 촬영 한 프레임 전에도 한 번 부름
		private static void FaceAll()
		{
			foreach (Cell cell in cells)
				if (cell.Object != null)
					FaceCamera(cell.Object);
		}

		private static void FaceCamera(MonsterObject monster)
		{
			// 뼈로 출렁이는 몸 (슬라임) 은 화면 밖 경계가 쉰 자세 크기로 굳어 있어, 현재 자세로 경계를 계속 갱신하게 함
			foreach (SkinnedMeshRenderer skinned in monster.GetComponentsInChildren<SkinnedMeshRenderer>())
				skinned.updateWhenOffscreen = true;
			MonsterMeshBody body = monster.GetComponentInChildren<MonsterMeshBody>();
			if (body != null && body.isActiveAndEnabled)
				body.SnapYaw(CameraFacingYaw());
		}

		// 몸 앞 (+Z) 이 카메라를 향하는 각도. 카메라가 보는 수평 방향의 반대
		private static float CameraFacingYaw()
		{
			Vector3 toCamera = -Camera.main.transform.forward;
			toCamera.y = 0f;
			if (toCamera.sqrMagnitude < 0.0001f)
				return FACE_CAMERA_YAW;
			return Mathf.Atan2(toCamera.x, toCamera.z) * Mathf.Rad2Deg;
		}

		// 구도를 재는 범위. 3D 몸이 있으면 그 몸만 (그림자와 입자가 범위를 부풀리지 않게), 없으면 켜진 렌더러 전부
		private static Bounds MeasureBounds(MonsterObject monster)
		{
			Bounds bounds = new Bounds(monster.transform.position, Vector3.zero);
			MonsterMeshBody body = monster.GetComponentInChildren<MonsterMeshBody>();
			bool useBody = body != null && body.isActiveAndEnabled;
			Renderer[] renderers = (useBody ? body.transform : monster.transform).GetComponentsInChildren<Renderer>();
			foreach (Renderer bodyRenderer in renderers)
				if (bodyRenderer.enabled && bodyRenderer.forceRenderingOff == false && bodyRenderer is ParticleSystemRenderer == false)
					EncapsulateFresh(ref bounds, bodyRenderer);
			return bounds;
		}

		// Renderer.bounds 는 그리기 전이면 앞 크기가 남아 있을 수 있어, 메시 경계를 지금 변환으로 다시 잼
		private static void EncapsulateFresh(ref Bounds bounds, Renderer renderer)
		{
			if (renderer.TryGetComponent(out MeshFilter filter) == false || filter.sharedMesh == null)
			{
				bounds.Encapsulate(renderer.bounds);
				return;
			}
			Bounds local = filter.sharedMesh.bounds;
			Matrix4x4 matrix = renderer.transform.localToWorldMatrix;
			for (int corner = 0; corner < 8; corner++)
			{
				Vector3 point = local.center + Vector3.Scale(local.extents, new Vector3((corner & 1) == 0 ? -1f : 1f, (corner & 2) == 0 ? -1f : 1f, (corner & 4) == 0 ? -1f : 1f));
				bounds.Encapsulate(matrix.MultiplyPoint3x4(point));
			}
		}

		private static void CaptureFrame(bool threeD)
		{
			foreach (Cell cell in cells)
			{
				if (cell.Object == null || cell.Object.isActiveAndEnabled == false)
					continue;
				FaceCamera(cell.Object);
				(threeD ? cell.ThreeD : cell.TwoD)[frameIndex] = Render(cell);
			}
		}

		private static Texture2D Render(Cell cell)
		{
			Camera main = Camera.main;
			MonsterObject monster = cell.Object;
			GameObject rig = new GameObject("MonsterStageCamera");
			Camera camera = rig.AddComponent<Camera>();
			camera.CopyFrom(main);
			camera.fieldOfView = FOV;
			camera.transform.rotation = main.transform.rotation;
			Bounds bounds = MeasureBounds(monster);
			if (cell.Distance <= 0f)
			{
				// 몸을 감싸는 구가 세로 시야에 들어오는 거리. 칸이 세로로 길어 가로는 좁은 쪽 기준
				float halfAngle = Mathf.Atan(Mathf.Tan(FOV * 0.5f * Mathf.Deg2Rad) * CELL_WIDTH / CELL_HEIGHT);
				cell.Distance = Mathf.Max(MIN_DISTANCE, bounds.extents.magnitude / Mathf.Sin(halfAngle) * FRAME_MARGIN);
				cell.FocusHeight = Mathf.Max(FOCUS_HEIGHT, bounds.center.y - monster.transform.position.y);
				cell.Note += " extents " + bounds.extents.ToString("F2") + " distance " + cell.Distance.ToString("F1");
			}
			Vector3 focus = new Vector3(bounds.center.x, monster.transform.position.y + cell.FocusHeight, bounds.center.z);
			camera.transform.position = focus - camera.transform.forward * cell.Distance;
			RenderTexture target = new RenderTexture(CELL_WIDTH, CELL_HEIGHT, 24);
			camera.targetTexture = target;
			camera.Render();
			RenderTexture.active = target;
			Texture2D image = new Texture2D(CELL_WIDTH, CELL_HEIGHT, TextureFormat.RGB24, false);
			image.ReadPixels(new Rect(0, 0, CELL_WIDTH, CELL_HEIGHT), 0, 0);
			image.Apply();
			camera.targetTexture = null;
			RenderTexture.active = null;
			Object.DestroyImmediate(target);
			Object.DestroyImmediate(rig);
			return image;
		}

		private static string WriteSheets()
		{
			StringBuilder log = new StringBuilder();
			foreach (Cell cell in cells)
			{
				Despawn(cell);
				Texture2D sheet = new Texture2D(CELL_WIDTH * frames, CELL_HEIGHT * 2, TextureFormat.RGB24, false);
				for (int frame = 0; frame < frames; frame++)
				{
					Place(sheet, cell.ThreeD[frame], frame, 0);
					Place(sheet, cell.TwoD[frame], frame, 1);
				}
				sheet.Apply();
				string path = Path.Combine(outputDirectory, "stage-" + cell.Id + ".png");
				File.WriteAllBytes(path, sheet.EncodeToPNG());
				Object.DestroyImmediate(sheet);
				log.Append(cell.Id).Append(' ').Append(cell.Note).Append(" -> ").Append(path).Append("; ");
				foreach (Texture2D image in cell.ThreeD)
					if (image != null)
						Object.DestroyImmediate(image);
				foreach (Texture2D image in cell.TwoD)
					if (image != null)
						Object.DestroyImmediate(image);
			}
			return log.ToString();
		}

		// 위 줄이 0 (3D), 아래 줄이 1 (2D). 이미지 좌표는 아래가 0 이라 줄을 뒤집어 놓음
		private static void Place(Texture2D sheet, Texture2D image, int column, int row)
		{
			if (image == null)
				return;
			sheet.SetPixels(column * CELL_WIDTH, (1 - row) * CELL_HEIGHT, CELL_WIDTH, CELL_HEIGHT, image.GetPixels());
		}

		// 큰 몬스터는 카메라가 멀리 물러나 뒤에 선 주인공이 화면을 가리므로 촬영 동안 주인공을 안 그림
		private static void SetPlayerVisible(bool visible)
		{
			if (PlayerProvider.Instance == null || PlayerProvider.Instance.CurrentObject == null)
				return;
			foreach (Renderer part in PlayerProvider.Instance.CurrentObject.GetComponentsInChildren<Renderer>(true))
				part.forceRenderingOff = visible == false;
		}

		private static void Finish(string message)
		{
			SetPlayerVisible(true);
			EditorApplication.update -= Tick;
			MonsterViewSettings.Use3D = savedUse3D;
			phase = Phase.Done;
			result = message;
		}
	}
}
