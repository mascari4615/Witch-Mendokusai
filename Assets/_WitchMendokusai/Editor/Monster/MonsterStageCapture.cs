using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace WitchMendokusai
{
	// 몬스터 무대 촬영. 개발자 진열장 판 (물결이 없는 조용한 판) 에 고른 몬스터를 불사 허수아비로 한 줄 세우고, 3D 와 2D 로 번갈아 시간이 흐르는 프레임을 찍어
	// 몬스터마다 한 장 (위 줄 3D, 아래 줄 2D, 가로가 시간) 으로 합침. 쓰던 임시 소환 스크립트와 외부 반복 호출을 이 하나로 대신함
	// - 진열장의 전체 격자는 쓰지 않음 (이웃이 가리고, 한 칸이 터지면 뒤 칸이 안 나옴). 이 도구가 고른 것만 따로 세우고, 못 세운 몬스터는 이유를 적고 다음으로 넘어감
	// - 3D 쪽에서 잰 구도를 2D 쪽에도 써서 크기를 견줄 수 있음. 3D 몸은 카메라를 마주 보게 돌림
	// - 사진과 별도로, 게임 카메라 (Camera.main) 와 같은 각도와 거리에서 본 몸 메시의 화면 크기 (1080 높이 환산 픽셀) 와 월드 크기를 3D, 2D 마다 프레임 평균으로 재서 size-report.csv 에 한 줄씩 보탬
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
		// 화면 크기는 이 높이의 화면으로 환산해 적음. 게임 창 크기가 달라도 표가 같게. 에디터 도구라 코드 밖에서 (eval 등) 바꿀 수 있게 정적 필드
		public static float ReferenceScreenHeight = 1080f;
		// 몸이 있다고 보는 두 그림의 차이 (0~255). 반투명한 윗면과 가장자리까지 잡는 낮은 값. 잡음은 덩이 크기로 거름
		private const int SILHOUETTE_DIFFERENCE = 6;
		// 큰 덩이에서 이 픽셀 안에 있고 이만큼 큰 덩이는 몸의 일부로 셈. 그 밖은 잡음
		private const int SILHOUETTE_JOIN_PIXELS = 24;
		// 열림 반지름 (칸 픽셀). 2 면 5x5. 위와 같은 이유로 정적 필드
		public static int SilhouetteOpenRadius = 2;
		private const int SILHOUETTE_MIN_PIXELS = 12;
		private const string SIZE_REPORT_NAME = "size-report.csv";
		private const string SIZE_REPORT_HEADER = "id,name,view,unit_w,unit_h,screen_w_px,screen_h_px,foot_screen_px,center_screen_px,note\n";

		private enum Phase { Idle = 0, Enter = 1, Settle3D = 2, Capture3D = 3, Settle2D = 4, Capture2D = 5, Done = 6 }

		// 보이는 몸 실루엣의 크기를 프레임마다 쌓아 평균을 냄. 칸 사진과 같은 구도에서 몸 렌더러만 켠 그림과 다 끈 그림의 차이로 재서, 투명하게 깎이는 불꽃과 그림자 판을 메시 경계처럼 부풀리지 않음
		private sealed class SizeSample
		{
			private int count;
			private float unitWidth;
			private float unitHeight;
			private float footUnits;
			private float centerUnits;
			private float screenScale;

			// 단위는 칸 카메라의 초점 면 (몬스터가 선 면) 의 월드 길이. 화면 픽셀은 게임 카메라가 주인공 거리에서 보일 때로 환산 (1080 높이 기준)
			public void Add(float widthUnits, float heightUnits, float footBelowPivotUnits, float centerFromPivotUnits, float pixelsPerUnit)
			{
				count++;
				unitWidth += widthUnits;
				unitHeight += heightUnits;
				footUnits += footBelowPivotUnits;
				centerUnits += centerFromPivotUnits;
				screenScale = pixelsPerUnit;
			}

			public string Row()
			{
				if (count == 0)
					return ",,,,,";
				float inverse = 1f / count;
				return string.Format(System.Globalization.CultureInfo.InvariantCulture, "{0:F3},{1:F3},{2:F1},{3:F1},{4:F1},{5:F1}", unitWidth * inverse, unitHeight * inverse, unitWidth * inverse * screenScale, unitHeight * inverse * screenScale, footUnits * inverse * screenScale, centerUnits * inverse * screenScale);
			}
		}

		private sealed class Cell
		{
			public int Id;
			public Monster Data;
			public MonsterObject Object;
			public Vector3 Home;
			public Texture2D[] ThreeD;
			public Texture2D[] TwoD;
			public SizeSample Size3D = new SizeSample();
			public SizeSample Size2D = new SizeSample();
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

		// 몸 렌더러만 모음. 3D 는 몸 프리팹 아래 전부, 2D 는 스프라이트 몸 (UnitObject.SpriteRenderer). 그림자와 입자는 뺌
		private static HashSet<Renderer> CollectBodyRenderers(MonsterObject monster, bool threeD)
		{
			HashSet<Renderer> set = new HashSet<Renderer>();
			MonsterMeshBody body = monster.GetComponentInChildren<MonsterMeshBody>();
			if (threeD && body != null && body.isActiveAndEnabled)
			{
				foreach (Renderer bodyRenderer in body.transform.GetComponentsInChildren<Renderer>())
					if (bodyRenderer is ParticleSystemRenderer == false)
						set.Add(bodyRenderer);
				return set;
			}
			if (monster.SpriteRenderer != null)
				set.Add(monster.SpriteRenderer);
			return set;
		}

		// 열림 (침식 뒤 팽창). 몸 덩어리보다 가는 바뀜 (풀, 나무, 지평선의 그리기 잡음) 을 지움. 몸에서 이 두께보다 가는 돌기 (뿔 끝, 불꽃 끝) 도 같이 깎임
		private static bool[] RemoveThinRows(bool[] changed)
		{
			return Morph(Morph(changed, true), false);
		}

		// erode 면 주변 (2 * SilhouetteOpenRadius + 1 제곱) 이 다 바뀐 픽셀만 남김, 아니면 주변에 하나라도 바뀐 픽셀이 있으면 켬
		private static bool[] Morph(bool[] source, bool erode)
		{
			bool[] result = new bool[source.Length];
			for (int y = 0; y < CELL_HEIGHT; y++)
				for (int x = 0; x < CELL_WIDTH; x++)
				{
					bool all = true;
					bool any = false;
					for (int dy = -SilhouetteOpenRadius; dy <= SilhouetteOpenRadius; dy++)
						for (int dx = -SilhouetteOpenRadius; dx <= SilhouetteOpenRadius; dx++)
						{
							int nx = x + dx;
							int ny = y + dy;
							bool value = nx >= 0 && ny >= 0 && nx < CELL_WIDTH && ny < CELL_HEIGHT && source[ny * CELL_WIDTH + nx];
							all &= value;
							any |= value;
						}
					result[y * CELL_WIDTH + x] = erode ? all : any;
				}
			return result;
		}

		// 잰 근거를 눈으로 볼 수 있게 첫 프레임의 바뀐 픽셀 (흰색) 과 고른 상자 (빨간 테두리) 를 그림으로 남김
		private static void WriteMask(Cell cell, bool threeD, bool[] changed, RectInt box)
		{
			Texture2D mask = new Texture2D(CELL_WIDTH, CELL_HEIGHT, TextureFormat.RGB24, false);
			Color32[] pixels = new Color32[changed.Length];
			for (int index = 0; index < pixels.Length; index++)
				pixels[index] = changed[index] ? new Color32(255, 255, 255, 255) : new Color32(0, 0, 0, 255);
			for (int x = box.xMin; x < box.xMax && box.width > 0; x++)
			{
				pixels[box.yMin * CELL_WIDTH + x] = new Color32(255, 0, 0, 255);
				pixels[(box.yMax - 1) * CELL_WIDTH + x] = new Color32(255, 0, 0, 255);
			}
			for (int y = box.yMin; y < box.yMax && box.width > 0; y++)
			{
				pixels[y * CELL_WIDTH + box.xMin] = new Color32(255, 0, 0, 255);
				pixels[y * CELL_WIDTH + box.xMax - 1] = new Color32(255, 0, 0, 255);
			}
			mask.SetPixels32(pixels);
			mask.Apply();
			File.WriteAllBytes(Path.Combine(outputDirectory, "mask-" + cell.Id + (threeD ? "-3d" : "-2d") + ".png"), mask.EncodeToPNG());
			Object.DestroyImmediate(mask);
		}

		// 바뀐 픽셀들을 이어진 덩이로 묶어, 가장 큰 덩이와 그 가까이 (불꽃 혀, 떨어진 장식) 의 덩이만 감싸는 상자. 멀리 떨어진 작은 바뀜 (풀 흔들림 같은 잡음) 은 뺌
		private static RectInt BodyBox(bool[] changed)
		{
			int[] label = new int[changed.Length];
			List<RectInt> boxes = new List<RectInt>();
			List<int> sizes = new List<int>();
			Stack<int> pending = new Stack<int>();
			for (int start = 0; start < changed.Length; start++)
			{
				if (changed[start] == false || label[start] != 0)
					continue;
				int id = boxes.Count + 1;
				int minX = CELL_WIDTH;
				int minY = CELL_HEIGHT;
				int maxX = -1;
				int maxY = -1;
				int size = 0;
				label[start] = id;
				pending.Push(start);
				while (pending.Count > 0)
				{
					int index = pending.Pop();
					int x = index % CELL_WIDTH;
					int y = index / CELL_WIDTH;
					size++;
					minX = Mathf.Min(minX, x);
					maxX = Mathf.Max(maxX, x);
					minY = Mathf.Min(minY, y);
					maxY = Mathf.Max(maxY, y);
					for (int dy = -1; dy <= 1; dy++)
						for (int dx = -1; dx <= 1; dx++)
						{
							int nx = x + dx;
							int ny = y + dy;
							if (nx < 0 || ny < 0 || nx >= CELL_WIDTH || ny >= CELL_HEIGHT)
								continue;
							int next = ny * CELL_WIDTH + nx;
							if (changed[next] && label[next] == 0)
							{
								label[next] = id;
								pending.Push(next);
							}
						}
				}
				boxes.Add(new RectInt(minX, minY, maxX - minX + 1, maxY - minY + 1));
				sizes.Add(size);
			}
			if (boxes.Count == 0)
				return new RectInt(0, 0, 0, 0);
			int largest = 0;
			for (int i = 1; i < boxes.Count; i++)
				if (sizes[i] > sizes[largest])
					largest = i;
			RectInt near = boxes[largest];
			near.xMin -= SILHOUETTE_JOIN_PIXELS;
			near.yMin -= SILHOUETTE_JOIN_PIXELS;
			near.xMax += SILHOUETTE_JOIN_PIXELS;
			near.yMax += SILHOUETTE_JOIN_PIXELS;
			RectInt result = boxes[largest];
			for (int i = 0; i < boxes.Count; i++)
			{
				if (i == largest || sizes[i] < SILHOUETTE_MIN_PIXELS || near.Overlaps(boxes[i]) == false)
					continue;
				result.xMin = Mathf.Min(result.xMin, boxes[i].xMin);
				result.yMin = Mathf.Min(result.yMin, boxes[i].yMin);
				result.xMax = Mathf.Max(result.xMax, boxes[i].xMax);
				result.yMax = Mathf.Max(result.yMax, boxes[i].yMax);
			}
			return result;
		}

		// 보이는 몸 실루엣을 잼. 몸 렌더러만 켠 그림과 몬스터 렌더러를 다 끈 그림의 차이가 있는 픽셀의 경계 상자
		private static void MeasureSilhouette(Cell cell, bool threeD)
		{
			MonsterObject monster = cell.Object;
			Renderer[] all = monster.GetComponentsInChildren<Renderer>(true);
			HashSet<Renderer> body = CollectBodyRenderers(monster, threeD);
			bool[] saved = new bool[all.Length];
			ShadowCastingMode[] savedShadows = new ShadowCastingMode[all.Length];
			for (int i = 0; i < all.Length; i++)
			{
				saved[i] = all[i].forceRenderingOff;
				savedShadows[i] = all[i].shadowCastingMode;
				// 몸이 바닥에 드리우는 그림자는 몸 크기가 아님
				all[i].shadowCastingMode = ShadowCastingMode.Off;
				all[i].forceRenderingOff = body.Contains(all[i]) == false;
			}
			Texture2D withBody = Render(cell, out Vector2 pivot);
			foreach (Renderer each in all)
				each.forceRenderingOff = true;
			Texture2D without = Render(cell, out Vector2 ignored);
			for (int i = 0; i < all.Length; i++)
			{
				all[i].forceRenderingOff = saved[i];
				all[i].shadowCastingMode = savedShadows[i];
			}
			Color32[] first = withBody.GetPixels32();
			Color32[] second = without.GetPixels32();
			bool[] changed = new bool[first.Length];
			for (int index = 0; index < first.Length; index++)
				changed[index] = Mathf.Max(Mathf.Abs(first[index].r - second[index].r), Mathf.Abs(first[index].g - second[index].g), Mathf.Abs(first[index].b - second[index].b)) > SILHOUETTE_DIFFERENCE;
			changed = RemoveThinRows(changed);
			RectInt box = BodyBox(changed);
			if (frameIndex == 0)
				WriteMask(cell, threeD, changed, box);
			Object.DestroyImmediate(withBody);
			Object.DestroyImmediate(without);
			if (box.width <= 0)
				return;
			Camera main = Camera.main;
			float cellPixelsPerUnit = CELL_HEIGHT / (2f * cell.Distance * Mathf.Tan(FOV * 0.5f * Mathf.Deg2Rad));
			float mainDistance = Vector3.Distance(main.transform.position, PlayerProvider.Instance.Current.transform.position);
			float gamePixelsPerUnit = main.orthographic ? ReferenceScreenHeight / (2f * main.orthographicSize) : ReferenceScreenHeight / (2f * mainDistance * Mathf.Tan(main.fieldOfView * 0.5f * Mathf.Deg2Rad));
			(threeD ? cell.Size3D : cell.Size2D).Add(box.width / cellPixelsPerUnit, box.height / cellPixelsPerUnit, (pivot.y - box.yMin) / cellPixelsPerUnit, (box.center.x - pivot.x) / cellPixelsPerUnit, gamePixelsPerUnit);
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
				(threeD ? cell.ThreeD : cell.TwoD)[frameIndex] = Render(cell, out Vector2 ignoredPivot);
				MeasureSilhouette(cell, threeD);
			}
		}

		private static Texture2D Render(Cell cell, out Vector2 pivotInCell)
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
			// 화면 좌표는 목표 그림 크기를 정한 뒤에 잼 (그 전에는 게임 창 크기 기준)
			pivotInCell = camera.WorldToScreenPoint(monster.transform.position);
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
			string reportPath = Path.Combine(outputDirectory, SIZE_REPORT_NAME);
			if (File.Exists(reportPath) == false)
				File.WriteAllText(reportPath, SIZE_REPORT_HEADER);
			foreach (Cell cell in cells)
			{
				string monsterName = cell.Data != null ? cell.Data.Name : string.Empty;
				string note = cell.Note.Replace(',', ' ').Replace('\n', ' ');
				File.AppendAllText(reportPath, cell.Id + "," + monsterName + ",3D," + cell.Size3D.Row() + "," + note + "\n");
				File.AppendAllText(reportPath, cell.Id + "," + monsterName + ",2D," + cell.Size2D.Row() + ",\n");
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
