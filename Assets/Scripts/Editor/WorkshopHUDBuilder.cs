using System.IO;
using TMPro;
using ThePencilRoom.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace ThePencilRoom.Editor
{
    /// <summary>
    /// Công cụ Editor tự động dựng hoàn chỉnh cấu trúc Canvas HUD tương tác FPS cho xưởng chế tác:
    /// - Screen Space - Overlay, Scale With Screen Size 1920x1080
    /// - 3 cụm độc lập có CanvasGroup: PromptPanel, ProgressPanel, SkillCheckPanel
    /// - Tự sinh sprite bo góc 9-slice, chấm tròn Callout và thanh Fill lưu bền vững trong Assets/Art/UI/WorkshopHUD/
    /// Chạy từ menu: Tools -> The Pencil Room -> Build Workshop FPS HUD
    /// </summary>
    public static class WorkshopHUDBuilder
    {
        private const string CanvasName = "WorkshopHUD_Canvas";
        private const string SpriteFolder = "Assets/Art/UI/WorkshopHUD";

        [MenuItem("Tools/The Pencil Room/Build Workshop FPS HUD")]
        public static void BuildWorkshopHUD()
        {
            // 1. Tạo / nạp các Sprite UI bo góc & chấm tròn (lưu thành PNG để bền vững khi Save Scene)
            Sprite roundedSprite = EnsureRoundedRectSprite($"{SpriteFolder}/UI_RoundedPanel.png", 64, 14);
            Sprite circleSprite  = EnsureCircleSprite($"{SpriteFolder}/UI_CircleDot.png", 32);
            Sprite solidSprite   = EnsureSolidSprite($"{SpriteFolder}/UI_SolidWhite.png");

            // 2. Xóa bản cũ cùng tên (nếu có) để dựng lại sạch sẽ
            var existing = GameObject.Find(CanvasName);
            if (existing != null)
                Undo.DestroyObjectImmediate(existing);

            // 3. Dựng Canvas gốc (1920x1080 Scale With Screen Size)
            var canvasGo = new GameObject(CanvasName, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Undo.RegisterCreatedObjectUndo(canvasGo, "Build Workshop FPS HUD");

            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 50;

            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            var manager = canvasGo.AddComponent<WorkshopHUDManager>();

            // Khung neo giữa-dưới màn hình (chứa 3 cụm độc lập)
            var hudAnchor = CreateUIObject("HUD_LowerCenterAnchor", canvasGo.transform);
            hudAnchor.anchorMin = new Vector2(0.5f, 0f);
            hudAnchor.anchorMax = new Vector2(0.5f, 0f);
            hudAnchor.pivot = new Vector2(0.5f, 0f);
            hudAnchor.anchoredPosition = new Vector2(0f, 90f);
            hudAnchor.sizeDelta = new Vector2(640f, 260f);

            // =====================================================================
            // CỤM 1: INTERACTION PROMPT (PromptPanel)
            // =====================================================================
            var promptPanel = CreateUIObject("PromptPanel", hudAnchor);
            promptPanel.anchorMin = new Vector2(0.5f, 0f);
            promptPanel.anchorMax = new Vector2(0.5f, 0f);
            promptPanel.pivot = new Vector2(0.5f, 0f);
            promptPanel.anchoredPosition = new Vector2(0f, 155f);
            promptPanel.sizeDelta = new Vector2(360f, 96f);
            var promptCg = promptPanel.gameObject.AddComponent<CanvasGroup>();

            // Hộp nền tối bán trong suốt rgba(15, 15, 18, 0.8), tự co giãn theo độ dài chữ
            var promptBox = CreateUIObject("PromptBox", promptPanel);
            promptBox.anchorMin = new Vector2(0.5f, 1f);
            promptBox.anchorMax = new Vector2(0.5f, 1f);
            promptBox.pivot = new Vector2(0.5f, 1f);
            promptBox.anchoredPosition = Vector2.zero;

            var promptBg = promptBox.gameObject.AddComponent<Image>();
            promptBg.sprite = roundedSprite;
            promptBg.type = Image.Type.Sliced;
            promptBg.color = new Color(15f / 255f, 15f / 255f, 18f / 255f, 0.80f);

            var promptOutline = promptBox.gameObject.AddComponent<Outline>();
            promptOutline.effectColor = new Color(1f, 1f, 1f, 0.16f);
            promptOutline.effectDistance = new Vector2(1.2f, -1.2f);

            var hlg = promptBox.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(14, 20, 10, 10);
            hlg.spacing = 12f;
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;

            var csf = promptBox.gameObject.AddComponent<ContentSizeFitter>();
            csf.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            // Nút phím vuông bo góc màu trắng [E] chữ đen đậm
            var keyBadge = CreateUIObject("KeyBadge", promptBox);
            var keyLe = keyBadge.gameObject.AddComponent<LayoutElement>();
            keyLe.minWidth = 36f;
            keyLe.minHeight = 36f;
            keyLe.preferredHeight = 36f;
            var keyBg = keyBadge.gameObject.AddComponent<Image>();
            keyBg.sprite = roundedSprite;
            keyBg.type = Image.Type.Sliced;
            keyBg.color = Color.white;

            var keyTmp = CreateTMP("KeyText", keyBadge, "E", 20f, FontStyles.Bold, new Color(0.06f, 0.06f, 0.08f, 1f), TextAlignmentOptions.Center);
            StretchFull(keyTmp.rectTransform, 6f, 6f, 2f, 2f);

            // Chữ hành động màu trắng bên phải
            var actionTmp = CreateTMP("ActionText", promptBox, "Giữ để đục gỗ", 21f, FontStyles.Normal, Color.white, TextAlignmentOptions.MidlineLeft);
            actionTmp.textWrappingMode = TextWrappingModes.NoWrap;

            // Đường kẻ chỉ thị mảnh màu trắng (CalloutLine) + chấm tròn nhỏ ở đầu dưới
            var calloutGroup = CreateUIObject("CalloutLineGroup", promptPanel);
            calloutGroup.anchorMin = new Vector2(0.5f, 1f);
            calloutGroup.anchorMax = new Vector2(0.5f, 1f);
            calloutGroup.pivot = new Vector2(0.5f, 1f);
            calloutGroup.anchoredPosition = new Vector2(0f, -56f);
            calloutGroup.sizeDelta = new Vector2(16f, 44f);

            var lineRect = CreateUIObject("CalloutLine", calloutGroup);
            lineRect.anchorMin = new Vector2(0.5f, 1f);
            lineRect.anchorMax = new Vector2(0.5f, 1f);
            lineRect.pivot = new Vector2(0.5f, 1f);
            lineRect.anchoredPosition = Vector2.zero;
            lineRect.sizeDelta = new Vector2(2f, 34f);
            var lineImg = lineRect.gameObject.AddComponent<Image>();
            lineImg.sprite = solidSprite;
            lineImg.color = new Color(1f, 1f, 1f, 0.85f);

            var dotRect = CreateUIObject("CalloutDot", calloutGroup);
            dotRect.anchorMin = new Vector2(0.5f, 1f);
            dotRect.anchorMax = new Vector2(0.5f, 1f);
            dotRect.pivot = new Vector2(0.5f, 0.5f);
            dotRect.anchoredPosition = new Vector2(0f, -38f);
            dotRect.sizeDelta = new Vector2(9f, 9f);
            var dotImg = dotRect.gameObject.AddComponent<Image>();
            dotImg.sprite = circleSprite;
            dotImg.color = Color.white;

            // =====================================================================
            // CỤM 2: PROGRESS BAR (ProgressPanel) — nằm ngay dưới PromptPanel
            // =====================================================================
            var progressPanel = CreateUIObject("ProgressPanel", hudAnchor);
            progressPanel.anchorMin = new Vector2(0.5f, 0f);
            progressPanel.anchorMax = new Vector2(0.5f, 0f);
            progressPanel.pivot = new Vector2(0.5f, 0f);
            progressPanel.anchoredPosition = new Vector2(0f, 76f);
            progressPanel.sizeDelta = new Vector2(400f, 56f);
            var progressCg = progressPanel.gameObject.AddComponent<CanvasGroup>();

            var progBg = progressPanel.gameObject.AddComponent<Image>();
            progBg.sprite = roundedSprite;
            progBg.type = Image.Type.Sliced;
            progBg.color = new Color(15f / 255f, 15f / 255f, 18f / 255f, 0.78f);

            // Dòng trên: Nhãn trạng thái bên trái + Phần trăm / Giây bên phải
            var progLeftTmp = CreateTMP("StatusLabel", progressPanel, "Đang đục gỗ...", 17f, FontStyles.Normal, new Color(0.94f, 0.94f, 0.96f, 1f), TextAlignmentOptions.MidlineLeft);
            progLeftTmp.rectTransform.anchorMin = new Vector2(0f, 1f);
            progLeftTmp.rectTransform.anchorMax = new Vector2(0.72f, 1f);
            progLeftTmp.rectTransform.pivot = new Vector2(0f, 1f);
            progLeftTmp.rectTransform.anchoredPosition = new Vector2(14f, -6f);
            progLeftTmp.rectTransform.sizeDelta = new Vector2(-14f, 24f);

            var progRightTmp = CreateTMP("ValueLabel", progressPanel, "75%", 17f, FontStyles.Bold, new Color(0.961f, 0.620f, 0.043f, 1f), TextAlignmentOptions.MidlineRight);
            progRightTmp.rectTransform.anchorMin = new Vector2(0.70f, 1f);
            progRightTmp.rectTransform.anchorMax = new Vector2(1f, 1f);
            progRightTmp.rectTransform.pivot = new Vector2(1f, 1f);
            progRightTmp.rectTransform.anchoredPosition = new Vector2(-14f, -6f);
            progRightTmp.rectTransform.sizeDelta = new Vector2(-14f, 24f);

            // Dòng dưới: Thanh nền tối + Image Fill ngang màu vàng hổ phách #F59E0B
            var progTrack = CreateUIObject("ProgressTrack", progressPanel);
            progTrack.anchorMin = new Vector2(0f, 0f);
            progTrack.anchorMax = new Vector2(1f, 0f);
            progTrack.pivot = new Vector2(0.5f, 0f);
            progTrack.anchoredPosition = new Vector2(0f, 11f);
            progTrack.sizeDelta = new Vector2(-28f, 10f);
            var progTrackImg = progTrack.gameObject.AddComponent<Image>();
            progTrackImg.sprite = roundedSprite;
            progTrackImg.type = Image.Type.Sliced;
            progTrackImg.color = new Color(0.05f, 0.05f, 0.07f, 0.92f);

            var progFill = CreateUIObject("ProgressFill", progTrack);
            StretchFull(progFill, 0f, 0f, 0f, 0f);
            var progFillImg = progFill.gameObject.AddComponent<Image>();
            progFillImg.sprite = solidSprite;
            progFillImg.type = Image.Type.Filled;
            progFillImg.fillMethod = Image.FillMethod.Horizontal;
            progFillImg.fillOrigin = (int)Image.OriginHorizontal.Left;
            progFillImg.fillAmount = 0.75f;
            progFillImg.color = new Color(245f / 255f, 158f / 255f, 11f / 255f, 1f); // #F59E0B

            // =====================================================================
            // CỤM 3: SKILL CHECK / TENSION GAUGE (SkillCheckPanel)
            // =====================================================================
            var skillPanel = CreateUIObject("SkillCheckPanel", hudAnchor);
            skillPanel.anchorMin = new Vector2(0.5f, 0f);
            skillPanel.anchorMax = new Vector2(0.5f, 0f);
            skillPanel.pivot = new Vector2(0.5f, 0f);
            skillPanel.anchoredPosition = new Vector2(0f, 12f);
            skillPanel.sizeDelta = new Vector2(400f, 44f);
            var skillCg = skillPanel.gameObject.AddComponent<CanvasGroup>();

            var skillTrack = CreateUIObject("SkillCheckTrack", skillPanel);
            skillTrack.anchorMin = new Vector2(0f, 0.5f);
            skillTrack.anchorMax = new Vector2(1f, 0.5f);
            skillTrack.pivot = new Vector2(0.5f, 0.5f);
            skillTrack.anchoredPosition = Vector2.zero;
            skillTrack.sizeDelta = new Vector2(0f, 18f);
            var skillTrackImg = skillTrack.gameObject.AddComponent<Image>();
            skillTrackImg.sprite = roundedSprite;
            skillTrackImg.type = Image.Type.Sliced;
            skillTrackImg.color = new Color(0.06f, 0.06f, 0.08f, 0.88f);

            var trackOutline = skillTrack.gameObject.AddComponent<Outline>();
            trackOutline.effectColor = new Color(1f, 1f, 1f, 0.20f);
            trackOutline.effectDistance = new Vector2(1f, -1f);

            // Vùng mục tiêu màu xanh lá (SuccessZone) ở giữa, chỉnh động qua anchorMin.x / anchorMax.x
            var zoneRect = CreateUIObject("SuccessZone", skillTrack);
            zoneRect.anchorMin = new Vector2(0.38f, 0f);
            zoneRect.anchorMax = new Vector2(0.62f, 1f);
            zoneRect.offsetMin = Vector2.zero;
            zoneRect.offsetMax = Vector2.zero;
            var zoneImg = zoneRect.gameObject.AddComponent<Image>();
            zoneImg.sprite = solidSprite;
            zoneImg.color = new Color(0.133f, 0.773f, 0.369f, 0.85f); // #22C55E

            // Kim chỉ thị màu trắng (Needle) chạy qua lại
            var needleRect = CreateUIObject("Needle", skillTrack);
            needleRect.anchorMin = new Vector2(0.5f, 0f);
            needleRect.anchorMax = new Vector2(0.5f, 1f);
            needleRect.pivot = new Vector2(0.5f, 0.5f);
            needleRect.anchoredPosition = Vector2.zero;
            needleRect.sizeDelta = new Vector2(6f, 12f); // Nhô cao hơn thanh track 6px mỗi đầu
            var needleImg = needleRect.gameObject.AddComponent<Image>();
            needleImg.sprite = roundedSprite;
            needleImg.type = Image.Type.Sliced;
            needleImg.color = Color.white;

            // Gán toàn bộ tham chiếu tự động vào WorkshopHUDManager
            manager.BindReferencesFromBuilder(
                promptCg, promptBox, keyTmp, actionTmp, calloutGroup.gameObject,
                progressCg, progLeftTmp, progRightTmp, progFillImg,
                skillCg, skillTrackImg, zoneRect, zoneImg, needleRect, needleImg);

            EditorUtility.SetDirty(manager);
            Selection.activeGameObject = canvasGo;
            Debug.Log("[WorkshopHUDBuilder] Đã dựng thành công WorkshopHUD_Canvas (1920x1080) với 3 cụm UI độc lập.");
        }

        // =========================================================================
        // HÀM TIỆN ÍCH DỰNG UI & SINH SPRITE THỦ TỤC
        // =========================================================================

        private static RectTransform CreateUIObject(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go.GetComponent<RectTransform>();
        }

        private static TextMeshProUGUI CreateTMP(string name, Transform parent, string text, float fontSize, FontStyles style, Color color, TextAlignmentOptions align)
        {
            var rt = CreateUIObject(name, parent);
            var tmp = rt.gameObject.AddComponent<TextMeshProUGUI>();
            if (UIManager.SharedFont != null) tmp.font = UIManager.SharedFont;
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.fontStyle = style;
            tmp.color = color;
            tmp.alignment = align;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static void StretchFull(RectTransform rt, float left, float right, float top, float bottom)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
        }

        private static void EnsureFolderExists(string assetFolder)
        {
            if (AssetDatabase.IsValidFolder(assetFolder)) return;
            string[] parts = assetFolder.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next))
                    AssetDatabase.CreateFolder(current, parts[i]);
                current = next;
            }
        }

        private static Sprite EnsureRoundedRectSprite(string assetPath, int size, int radius)
        {
            var existing = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
            if (existing != null) return existing;

            EnsureFolderExists(Path.GetDirectoryName(assetPath).Replace("\\", "/"));
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Max(radius - x, 0, x - (size - 1 - radius));
                    float dy = Mathf.Max(radius - y, 0, y - (size - 1 - radius));
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = Mathf.Clamp01(radius - dist + 0.5f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            tex.Apply();
            File.WriteAllBytes(assetPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            var imp = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (imp != null)
            {
                imp.textureType = TextureImporterType.Sprite;
                imp.spriteImportMode = SpriteImportMode.Single;
                imp.spriteBorder = new Vector4(radius, radius, radius, radius);
                imp.alphaIsTransparency = true;
                imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        }

        private static Sprite EnsureCircleSprite(string assetPath, int size)
        {
            var existing = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
            if (existing != null) return existing;

            EnsureFolderExists(Path.GetDirectoryName(assetPath).Replace("\\", "/"));
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float center = (size - 1) * 0.5f;
            float r = center - 1f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(center, center));
                    float a = Mathf.Clamp01(r - d + 0.75f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            File.WriteAllBytes(assetPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            var imp = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (imp != null)
            {
                imp.textureType = TextureImporterType.Sprite;
                imp.spriteImportMode = SpriteImportMode.Single;
                imp.alphaIsTransparency = true;
                imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        }

        private static Sprite EnsureSolidSprite(string assetPath)
        {
            var existing = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
            if (existing != null) return existing;

            EnsureFolderExists(Path.GetDirectoryName(assetPath).Replace("\\", "/"));
            var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
            var cols = new Color[16];
            for (int i = 0; i < cols.Length; i++) cols[i] = Color.white;
            tex.SetPixels(cols);
            tex.Apply();
            File.WriteAllBytes(assetPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            var imp = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (imp != null)
            {
                imp.textureType = TextureImporterType.Sprite;
                imp.spriteImportMode = SpriteImportMode.Single;
                imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        }
    }
}
