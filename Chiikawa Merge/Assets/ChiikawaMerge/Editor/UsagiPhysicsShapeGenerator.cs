using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

namespace UsagiGame.Editor
{
    public sealed class UsagiPhysicsShapeGenerator : EditorWindow
    {
        private const string DropItemFolder = "Assets/ChiikawaMerge/Art/DropItems";
        private const float MaxOutlineDetail = 0.25f;
        private const float OutlineDetailStep = 0.05f;
        private const byte AlphaTolerance = 200;
        private const int MaxVertices = 24;
        private const float RoundedBaseHeight = 0.16f;
        private const int BaseSegments = 8;
        private const float MinPointSpacing = 0.5f;
        private static readonly MethodInfo GenerateOutlineMethod = ResolveGenerateOutline();

        private static MethodInfo ResolveGenerateOutline()
        {
            const BindingFlags flags = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
            MethodInfo legacyMethod = null;
            MethodInfo[] methods = typeof(UnityEditor.Sprites.SpriteUtility).GetMethods(flags);
            for (int i = 0; i < methods.Length; i++)
            {
                MethodInfo method = methods[i];
                if (method.Name != "GenerateOutline")
                    continue;

                ParameterInfo[] parameters = method.GetParameters();
                if (parameters.Length < 6 || parameters[0].ParameterType != typeof(Texture2D))
                    continue;
                if (!IsPathArgument(parameters[5].ParameterType))
                    continue;

                if (parameters.Length == 7 && parameters[6].ParameterType == typeof(bool))
                    return method;

                if (parameters.Length == 6)
                    legacyMethod = method;
            }

            return legacyMethod;
        }

        private static bool IsPathArgument(Type type)
        {
            if (type.IsByRef)
                type = type.GetElementType();
            return type == typeof(Vector2[][]);
        }

        [MenuItem("Tools/Chiikawa Merge/Generate Drop Item Physics Shapes")]
        private static void OpenWindow()
        {
            GetWindow<UsagiPhysicsShapeGenerator>("Drop Item Physics Shapes");
        }

        private string[] itemPaths;
        private readonly HashSet<string> selectedPaths = new();
        private Vector2 scrollPosition;
        private string previewPath;
        private Texture2D previewTexture;
        private ISpriteEditorDataProvider previewProvider;
        private SpriteRect[] previewRects;
        private int spriteIndex;
        private List<Vector2[]> outlines;
        private Vector2 sourceSize;

        private static string[] FindItemPaths()
        {
            return AssetDatabase.FindAssets("t:Texture2D", new[] { DropItemFolder })
                .Select(AssetDatabase.GUIDToAssetPath)
                .Where(path => AssetImporter.GetAtPath(path) is TextureImporter importer &&
                               importer.textureType == TextureImporterType.Sprite)
                .OrderBy(path => path, StringComparer.Ordinal)
                .ToArray();
        }

        private void OnEnable()
        {
            minSize = new Vector2(660, 360);
            RefreshItems();
        }
        private void OnProjectChange() => RefreshItems();

        private void RefreshItems()
        {
            itemPaths = FindItemPaths();
            selectedPaths.IntersectWith(itemPaths);
            LoadPreview(itemPaths.Contains(previewPath) ? previewPath : itemPaths.FirstOrDefault());
            Repaint();
        }

        private void OnGUI()
        {
            if (itemPaths.Length == 0)
            {
                EditorGUILayout.HelpBox($"{DropItemFolder} 폴더에 스프라이트가 없습니다.", MessageType.Info);
                return;
            }

            using (new EditorGUILayout.HorizontalScope())
            {
                using (new EditorGUILayout.VerticalScope(GUILayout.Width(225)))
                    DrawItemList();
                using (new EditorGUILayout.VerticalScope())
                    DrawPreview();
            }
        }

        private void DrawItemList()
        {
            GUILayout.Label("Physics Shape를 생성할 드롭 아이템", EditorStyles.boldLabel);
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("전체 선택"))
                    selectedPaths.UnionWith(itemPaths);
                if (GUILayout.Button("전체 해제"))
                    selectedPaths.Clear();
            }

            scrollPosition = EditorGUILayout.BeginScrollView(scrollPosition);
            foreach (string path in itemPaths)
            {
                string label = path.Substring(DropItemFolder.Length + 1);
                using (new EditorGUILayout.HorizontalScope())
                {
                    if (GUILayout.Toggle(selectedPaths.Contains(path), GUIContent.none, GUILayout.Width(18)))
                        selectedPaths.Add(path);
                    else
                        selectedPaths.Remove(path);
                    if (GUILayout.Toggle(path == previewPath, label, "Button") && path != previewPath)
                        LoadPreview(path);
                }
            }
            EditorGUILayout.EndScrollView();

            using (new EditorGUI.DisabledScope(selectedPaths.Count == 0))
            {
                if (GUILayout.Button($"선택한 {selectedPaths.Count}개 생성"))
                {
                    GenerateShapes(itemPaths.Where(selectedPaths.Contains).ToArray());
                    if (selectedPaths.Contains(previewPath))
                        LoadPreview(previewPath);
                }
            }
        }

        private void LoadPreview(string path)
        {
            previewPath = path;
            previewRects = null;
            previewTexture = path == null ? null : AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (!previewTexture)
                return;
            var factories = new SpriteDataProviderFactories();
            factories.Init();
            previewProvider = factories.GetSpriteEditorDataProviderFromObject(AssetImporter.GetAtPath(path));
            if (previewProvider == null)
                return;
            previewProvider.InitSpriteEditorDataProvider();
            var textureData = previewProvider.GetDataProvider<ITextureDataProvider>();
            if (textureData == null || previewProvider.GetDataProvider<ISpritePhysicsOutlineDataProvider>() == null)
                return;
            textureData.GetTextureActualWidthAndHeight(out int width, out int height);
            sourceSize = new Vector2(width, height);
            previewRects = previewProvider.GetSpriteRects();
            if (previewRects.Length > 0)
                LoadOutlines(0);
        }

        private void LoadOutlines(int index)
        {
            spriteIndex = index;
            var physics = previewProvider.GetDataProvider<ISpritePhysicsOutlineDataProvider>();
            outlines = physics.GetOutlines(previewRects[index].spriteID) ?? new List<Vector2[]>();
        }

        private void DrawPreview()
        {
            GUILayout.Label(System.IO.Path.GetFileName(previewPath), EditorStyles.boldLabel);
            using (new EditorGUI.DisabledScope(!previewTexture))
            {
                if (GUILayout.Button("Project 창에서 원본 이미지 보기"))
                {
                    EditorUtility.FocusProjectWindow();
                    Selection.activeObject = previewTexture;
                    EditorGUIUtility.PingObject(previewTexture);
                }
            }
            if (!previewTexture || previewRects == null || previewRects.Length == 0)
            {
                EditorGUILayout.HelpBox("미리 볼 스프라이트가 없습니다.", MessageType.Info);
                return;
            }
            if (previewRects.Length > 1)
            {
                int index = EditorGUILayout.Popup(spriteIndex, previewRects.Select(r => r.name).ToArray());
                if (index != spriteIndex)
                    LoadOutlines(index);
            }
            if (outlines.Count == 0)
                GUILayout.Label("저장된 Physics Shape가 없습니다.", EditorStyles.wordWrappedLabel);
            Rect canvas = GUILayoutUtility.GetRect(1, 1, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
            Rect sprite = previewRects[spriteIndex].rect;
            float scale = Mathf.Min((canvas.width - 16) / sprite.width, (canvas.height - 16) / sprite.height);
            if (scale > 0 && sourceSize.x > 0 && sourceSize.y > 0)
            {
                Rect image = new Rect(Vector2.zero, sprite.size * scale) { center = canvas.center };
                EditorGUI.DrawRect(canvas, new Color(.18f, .18f, .18f));
                GUI.DrawTextureWithTexCoords(image, previewTexture, new Rect(sprite.position / sourceSize, sprite.size / sourceSize));
                DrawOutlines(image, scale);
            }
        }

        private void DrawOutlines(Rect image, float scale)
        {
            if (Event.current.type != EventType.Repaint)
                return;

            Vector2 axes = new Vector2(scale, -scale);
            using (new Handles.DrawingScope(Color.green))
            {
                foreach (Vector2[] points in outlines)
                {
                    for (int i = 0; i < points.Length; i++)
                    {
                        Vector2 start = image.center + points[i] * axes;
                        Vector2 end = image.center + points[(i + 1) % points.Length] * axes;
                        Handles.DrawLine(start, end);
                    }
                }
            }
        }
        public static void GenerateAll()
        {
            GenerateShapes(FindItemPaths());
        }

        private static void GenerateShapes(string[] paths)
        {
            if (GenerateOutlineMethod == null)
            {
                Debug.LogWarning(
                    "SpriteUtility.GenerateOutline 시그니처를 찾지 못했습니다. 알파 컨벡스 헐로 Physics Shape를 만듭니다.");
            }

            int generatedCount = 0;
            var factories = new SpriteDataProviderFactories();
            factories.Init();

            foreach (string path in paths)
            {
                if (Generate(path, factories))
                    generatedCount++;
            }

            AssetDatabase.SaveAssets();
            Debug.Log($"Usagi Physics Shape {generatedCount}개를 사전 생성했습니다.");
        }

        private static bool Generate(string path, SpriteDataProviderFactories factories)
        {
            if (AssetImporter.GetAtPath(path) is not TextureImporter importer ||
                importer.textureType != TextureImporterType.Sprite)
                return false;

            ISpriteEditorDataProvider dataProvider = factories.GetSpriteEditorDataProviderFromObject(importer);
            if (dataProvider == null)
                return false;
            dataProvider.InitSpriteEditorDataProvider();

            ITextureDataProvider textureProvider = dataProvider.GetDataProvider<ITextureDataProvider>();
            ISpritePhysicsOutlineDataProvider physicsProvider =
                dataProvider.GetDataProvider<ISpritePhysicsOutlineDataProvider>();
            if (textureProvider == null || physicsProvider == null)
                return false;
            Texture2D texture = textureProvider.GetReadableTexture2D();
            if (texture == null || texture.width <= 0 || texture.height <= 0)
                return false;

            textureProvider.GetTextureActualWidthAndHeight(out int actualWidth, out int actualHeight);
            if (actualWidth <= 0 || actualHeight <= 0)
                return false;
            Vector2 importScale = new(texture.width / (float)actualWidth, texture.height / (float)actualHeight);
            if (importScale.x <= 0f || importScale.y <= 0f)
                return false;

            SpriteRect[] spriteRects = dataProvider.GetSpriteRects();
            if (spriteRects.Length == 0)
                return false;

            bool generatedAny = false;
            for (int i = 0; i < spriteRects.Length; i++)
            {
                SpriteRect spriteRect = spriteRects[i];
                Rect scaledRect = spriteRect.rect;
                scaledRect.xMin *= importScale.x;
                scaledRect.xMax *= importScale.x;
                scaledRect.yMin *= importScale.y;
                scaledRect.yMax *= importScale.y;

                if (!TryGeneratePath(texture, scaledRect, out Vector2[] largestPath, out float detail))
                {
                    Debug.LogError($"{path}: 유효한 Physics Shape를 만들지 못했습니다. ({spriteRect.name})");
                    continue;
                }

                for (int point = 0; point < largestPath.Length; point++)
                {
                    largestPath[point] = new Vector2(
                        largestPath[point].x / importScale.x,
                        largestPath[point].y / importScale.y);
                }

                largestPath = RoundBase(largestPath);
                physicsProvider.SetOutlines(spriteRect.spriteID, new List<Vector2[]> { largestPath });
                physicsProvider.SetTessellationDetail(spriteRect.spriteID, detail);
                generatedAny = true;
            }

            if (!generatedAny)
                return false;

            dataProvider.Apply();
            importer.SaveAndReimport();

            Sprite generatedSprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            int pointCount = generatedSprite != null && generatedSprite.GetPhysicsShapeCount() > 0
                ? generatedSprite.GetPhysicsShapePointCount(0)
                : 0;
            if (pointCount < 3)
            {
                Debug.LogError($"{path}: 생성된 Physics Shape가 유효하지 않습니다.");
                return false;
            }

            Debug.Log($"{path}: Physics Shape {pointCount} vertices");
            return true;
        }

        private static bool TryGeneratePath(
            Texture2D texture, Rect rect, out Vector2[] result, out float usedDetail)
        {
            if (GenerateOutlineMethod != null)
            {
                int stepCount = Mathf.RoundToInt(MaxOutlineDetail / OutlineDetailStep);
                for (int step = 0; step <= stepCount; step++)
                {
                    float detail = Mathf.Max(0f, MaxOutlineDetail - step * OutlineDetailStep);
                    if (!GenerateOutline(texture, rect, detail, out Vector2[][] paths))
                        continue;

                    Vector2[] largestPath = FindLargestPath(paths);
                    if (largestPath == null)
                        continue;
                    Vector2[] convexHull = CreateConvexHull(largestPath);
                    if (convexHull == null)
                        continue;

                    result = LimitConvexVertices(convexHull, MaxVertices);
                    usedDetail = detail;
                    if (result.Length >= 3)
                        return true;
                }
            }

            usedDetail = 0f;
            return TryBuildAlphaHull(texture, rect, out result);
        }

        private static bool GenerateOutline(
            Texture2D texture, Rect rect, float detail, out Vector2[][] paths)
        {
            paths = null;
            if (GenerateOutlineMethod == null)
                return false;

            bool zeroExtrusion = GenerateOutlineMethod.GetParameters().Length >= 7;
            object[] arguments = zeroExtrusion
                ? new object[] { texture, rect, detail, AlphaTolerance, false, null, true }
                : new object[] { texture, rect, detail, AlphaTolerance, false, null };

            try
            {
                GenerateOutlineMethod.Invoke(null, arguments);
            }
            catch (TargetInvocationException)
            {
                return false;
            }

            paths = arguments[5] as Vector2[][];
            return paths != null && paths.Length > 0;
        }

        private static bool TryBuildAlphaHull(Texture2D texture, Rect rect, out Vector2[] result)
        {
            result = null;
            if (!texture.isReadable)
                return false;

            float xMin = Mathf.Max(rect.xMin, 0f);
            float yMin = Mathf.Max(rect.yMin, 0f);
            float xMax = Mathf.Min(rect.xMax, texture.width);
            float yMax = Mathf.Min(rect.yMax, texture.height);
            if (xMax - xMin < 1f || yMax - yMin < 1f)
                return false;

            Color32[] pixels;
            try
            {
                pixels = texture.GetPixels32();
            }
            catch (Exception)
            {
                return false;
            }

            int textureWidth = texture.width;
            int textureHeight = texture.height;
            int sampleMinX = Mathf.Clamp(Mathf.FloorToInt(xMin), 0, textureWidth - 1);
            int sampleMinY = Mathf.Clamp(Mathf.FloorToInt(yMin), 0, textureHeight - 1);
            int sampleMaxX = Mathf.Clamp(Mathf.CeilToInt(xMax), sampleMinX + 1, textureWidth);
            int sampleMaxY = Mathf.Clamp(Mathf.CeilToInt(yMax), sampleMinY + 1, textureHeight);
            var boundary = new List<Vector2>(512);
            Vector2 center = rect.center;

            for (int y = sampleMinY; y < sampleMaxY; y++)
            {
                int row = y * textureWidth;
                int previousRow = row - textureWidth;
                int nextRow = row + textureWidth;
                for (int x = sampleMinX; x < sampleMaxX; x++)
                {
                    if (pixels[row + x].a <= AlphaTolerance)
                        continue;
                    if (!IsOutlinePixel(
                            pixels, x, y, row, previousRow, nextRow,
                            sampleMinX, sampleMinY, sampleMaxX, sampleMaxY))
                        continue;

                    boundary.Add(new Vector2(x + 0.5f - center.x, y + 0.5f - center.y));
                }
            }

            Vector2[] convexHull = CreateConvexHull(boundary);
            if (convexHull == null)
                return false;

            result = LimitConvexVertices(convexHull, MaxVertices);
            return result.Length >= 3;
        }

        private static bool IsOutlinePixel(
            Color32[] pixels, int x, int y, int row, int previousRow, int nextRow,
            int sampleMinX, int sampleMinY, int sampleMaxX, int sampleMaxY)
        {
            if (x == sampleMinX || y == sampleMinY || x == sampleMaxX - 1 || y == sampleMaxY - 1)
                return true;

            return pixels[row + x - 1].a <= AlphaTolerance ||
                   pixels[row + x + 1].a <= AlphaTolerance ||
                   pixels[previousRow + x].a <= AlphaTolerance ||
                   pixels[nextRow + x].a <= AlphaTolerance;
        }

        private static Vector2[] CreateConvexHull(IReadOnlyList<Vector2> points)
        {
            int count = points.Count;
            if (count < 3)
                return null;

            var sorted = new List<Vector2>(count);
            for (int i = 0; i < count; i++)
                sorted.Add(points[i]);
            sorted.Sort((a, b) => a.x != b.x ? a.x.CompareTo(b.x) : a.y.CompareTo(b.y));

            var hull = new List<Vector2>(count);
            for (int i = 0; i < sorted.Count; i++)
            {
                while (hull.Count >= 2 && Cross(hull[^2], hull[^1], sorted[i]) <= 0f)
                    hull.RemoveAt(hull.Count - 1);
                hull.Add(sorted[i]);
            }

            int lowerCount = hull.Count;
            for (int i = sorted.Count - 2; i >= 0; i--)
            {
                while (hull.Count > lowerCount && Cross(hull[^2], hull[^1], sorted[i]) <= 0f)
                    hull.RemoveAt(hull.Count - 1);
                hull.Add(sorted[i]);
            }

            if (hull.Count > 0)
                hull.RemoveAt(hull.Count - 1);
            return hull.Count >= 3 ? hull.ToArray() : null;
        }

        private static Vector2[] RoundBase(Vector2[] hull)
        {
            Bounds bounds = new(hull[0], Vector3.zero);
            foreach (Vector2 point in hull)
                bounds.Encapsulate(point);

            // Clip only the bottom corners against a shallow, segmented parabola.
            // Keeping its tip at the existing contact point preserves the resting height.
            float bottom = bounds.min.y;
            float leftFoot = bounds.max.x;
            float rightFoot = bounds.min.x;
            foreach (Vector2 point in hull)
            {
                if (point.y > bottom + bounds.size.y * 0.005f) continue;
                leftFoot = Mathf.Min(leftFoot, point.x);
                rightFoot = Mathf.Max(rightFoot, point.x);
            }

            float center = (leftFoot + rightFoot) * 0.5f;
            float depth = bounds.size.y * RoundedBaseHeight;
            var polygon = new List<Vector2>(hull);
            for (int side = -1; side <= 1; side += 2)
            {
                float span = (side < 0 ? bounds.min.x : bounds.max.x) - center;
                if (Mathf.Abs(span) < MinPointSpacing) continue;
                for (int i = 0; i < BaseSegments / 2; i++)
                {
                    float start = 2f * i / BaseSegments;
                    float end = 2f * (i + 1) / BaseSegments;
                    float slope = depth * (start + end) / span;
                    float intercept = bottom - depth * start * end;
                    var clipped = new List<Vector2>(polygon.Count + 1);
                    Vector2 previous = polygon[^1];
                    float previousHeight = previous.y - intercept - slope * (previous.x - center);
                    foreach (Vector2 current in polygon)
                    {
                        float height = current.y - intercept - slope * (current.x - center);
                        if ((previousHeight < 0f && height > 0f) || (previousHeight > 0f && height < 0f))
                            clipped.Add(Vector2.Lerp(previous, current, previousHeight / (previousHeight - height)));
                        if (height >= 0f) clipped.Add(current);
                        previous = current;
                        previousHeight = height;
                    }
                    if (clipped.Count < 3) return hull;
                    polygon = clipped;
                }
            }

            // Remove the least significant corner first so long silhouette edges survive the budget.
            while (polygon.Count > MaxVertices)
            {
                int remove = 0;
                float smallest = float.PositiveInfinity;
                for (int i = 0; i < polygon.Count; i++)
                {
                    float area = Mathf.Abs(Cross(polygon[(i + polygon.Count - 1) % polygon.Count],
                        polygon[i], polygon[(i + 1) % polygon.Count]));
                    if (area >= smallest) continue;
                    smallest = area;
                    remove = i;
                }
                polygon.RemoveAt(remove);
            }
            return RemoveClosePoints(polygon.ToArray()) ?? hull;
        }

        private static Vector2[] LimitConvexVertices(Vector2[] path, int maxVertices)
        {
            if (path.Length <= maxVertices)
                return path;

            var limited = new Vector2[maxVertices];
            for (int i = 0; i < maxVertices; i++)
                limited[i] = path[i * path.Length / maxVertices];
            return RemoveClosePoints(limited) ?? limited;
        }

        private static Vector2[] RemoveClosePoints(Vector2[] path)
        {
            if (path.Length < 3)
                return null;

            var kept = new List<Vector2>(path.Length) { path[0] };
            float minDistanceSqr = MinPointSpacing * MinPointSpacing;
            for (int i = 1; i < path.Length; i++)
            {
                if ((path[i] - kept[^1]).sqrMagnitude < minDistanceSqr)
                    continue;
                kept.Add(path[i]);
            }

            if (kept.Count >= 2 && (kept[0] - kept[^1]).sqrMagnitude < minDistanceSqr)
                kept.RemoveAt(kept.Count - 1);

            return kept.Count >= 3 ? kept.ToArray() : null;
        }

        private static float Cross(Vector2 origin, Vector2 a, Vector2 b) =>
            (a.x - origin.x) * (b.y - origin.y) - (a.y - origin.y) * (b.x - origin.x);

        private static Vector2[] FindLargestPath(Vector2[][] paths)
        {
            Vector2[] largest = null;
            float largestArea = 0f;

            for (int i = 0; i < paths.Length; i++)
            {
                Vector2[] path = paths[i];
                if (path == null || path.Length < 3)
                    continue;

                float area = 0f;
                for (int point = 0; point < path.Length; point++)
                {
                    Vector2 current = path[point];
                    Vector2 next = path[(point + 1) % path.Length];
                    area += current.x * next.y - next.x * current.y;
                }

                area = Mathf.Abs(area);
                if (area <= largestArea)
                    continue;
                largestArea = area;
                largest = path;
            }

            return largest;
        }
    }
}
