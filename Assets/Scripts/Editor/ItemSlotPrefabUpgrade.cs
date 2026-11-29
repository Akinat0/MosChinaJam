#if UNITY_EDITOR
using TMPro;
using TradeSim.Core;
using TradeSim.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace TradeSim.EditorTools
{
    public static class ItemSlotPrefabUpgrade
    {
        public static void Apply()
        {
            EnsureDescriptions();
            BuildTooltip();
            const string path = "Assets/Prefabs/UI/GameCanvas.prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var hud = root.GetComponent<GameHud>();
                var so = new SerializedObject(hud);
                var prefab = AssetDatabase.LoadAssetAtPath<ItemSlotView>("Assets/Prefabs/UI/ItemSlot.prefab");
                foreach (string name in new[] { "myOfferImage", "partnerOfferImage", "craftSlotA", "craftSlotB", "craftResult" })
                {
                    var old = (Image)so.FindProperty(name).objectReferenceValue;
                    if (old.GetComponentInParent<ItemSlotView>() != null) continue;
                    var oldRect = (RectTransform)old.transform.parent;
                    var slot = (GameObject)PrefabUtility.InstantiatePrefab(prefab.gameObject, oldRect.parent);
                    slot.name = oldRect.name;
                    slot.SetActive(true);
                    var rect = (RectTransform)slot.transform;
                    rect.anchorMin = oldRect.anchorMin; rect.anchorMax = oldRect.anchorMax;
                    rect.pivot = oldRect.pivot; rect.sizeDelta = oldRect.sizeDelta;
                    rect.anchoredPosition = oldRect.anchoredPosition;
                    rect.SetSiblingIndex(oldRect.GetSiblingIndex());
                    var view = slot.GetComponent<ItemSlotView>();
                    so.FindProperty(name).objectReferenceValue = view.Icon;
                    if (name == "myOfferImage" || name == "partnerOfferImage")
                    {
                        string prefix = name == "myOfferImage" ? "myOffer" : "partnerOffer";
                        so.FindProperty(prefix + "SlotBg").objectReferenceValue = slot.GetComponent<Image>();
                        var highlight = UiFactory.CreatePanel("ConfirmHighlight", slot.transform, new Color(0.45f,0.85f,0.45f,0.5f));
                        UiFactory.Stretch(highlight.rectTransform);
                        highlight.raycastTarget = false;
                        highlight.enabled = false;
                        so.FindProperty(prefix + "ConfirmHighlight").objectReferenceValue = highlight;
                    }
                    Object.DestroyImmediate(oldRect.gameObject);
                }
                so.FindProperty("myOfferButton").objectReferenceValue = null;
                so.FindProperty("craftDropA").objectReferenceValue = null;
                so.FindProperty("craftDropB").objectReferenceValue = null;
                var button = (Button)so.FindProperty("craftButton").objectReferenceValue;
                if (button != null) Object.DestroyImmediate(button.gameObject);
                so.FindProperty("craftButton").objectReferenceValue = null;
                if (so.FindProperty("tooltip").objectReferenceValue == null)
                {
                    var tooltipPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UI/ItemTooltip.prefab");
                    var tooltip = (GameObject)PrefabUtility.InstantiatePrefab(tooltipPrefab, root.transform);
                    so.FindProperty("tooltip").objectReferenceValue = tooltip.GetComponent<ItemTooltipView>();
                }
                foreach (var text in root.GetComponentsInChildren<TMP_Text>(true))
                    if (text.name == "Hint") text.text = "Перетаскивай предметы между ячейками\nРезультат крафта — в пустую ячейку инвентаря";
                foreach (var text in root.GetComponentsInChildren<TMP_Text>(true))
                {
                    if (text.name != "CraftLabel") continue;
                    text.text = "Крафт";
                    UiFactory.SetAnchors(text.rectTransform, new Vector2(0.08f,0.88f), new Vector2(0.92f,0.98f), Vector2.zero, Vector2.zero);
                }
                so.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
            CraftRecipePrefabBuilder.Install();
            AssetDatabase.SaveAssets();
        }

        static void BuildTooltip()
        {
            const string path = "Assets/Prefabs/UI/ItemTooltip.prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) != null) return;
            var root = new GameObject("ItemTooltip", typeof(RectTransform), typeof(Image), typeof(CanvasGroup), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter), typeof(ItemTooltipView));
            var rect = root.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f,0.5f);
            rect.pivot = new Vector2(0,1); rect.sizeDelta = new Vector2(320,100);
            root.GetComponent<Image>().color = UiFactory.PanelTan;
            root.GetComponent<Image>().raycastTarget = false;
            root.GetComponent<CanvasGroup>().blocksRaycasts = false;
            var layout = root.GetComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(16,16,12,12); layout.spacing = 8;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = true; layout.childForceExpandHeight = false;
            root.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var title = UiFactory.CreateText("Title", root.transform, "Название", 24);
            title.fontStyle = FontStyles.Bold; title.alignment = TextAlignmentOptions.TopLeft; title.raycastTarget = false;
            var body = UiFactory.CreateText("Description", root.transform, "Описание", 20);
            body.alignment = TextAlignmentOptions.TopLeft; body.raycastTarget = false;
            title.richText = body.richText = false;
            root.GetComponent<ItemTooltipView>().Bind(title, body);
            root.SetActive(false);
            PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
        }

        public static string Description(string id) => id switch
        {
            "orange" => "Сочный оранжевый фрукт.", "lemon" => "Кислый жёлтый фрукт.",
            "box" => "Прочная коробка для сборки полезных вещей.", "screw" => "Металлический крепёж для сборки.",
            "juicer" => "Инструмент для получения сока. Сохраняется после использования.",
            "lemon_juice" => "Свежий сок из лимона.", "orange_juice" => "Свежий сок из апельсина.", _ => ""
        };
        static void EnsureDescriptions()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:ItemDefinition"))
            {
                var item = AssetDatabase.LoadAssetAtPath<ItemDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                if (!string.IsNullOrEmpty(item.description)) continue;
                item.description = Description(item.itemId); EditorUtility.SetDirty(item);
            }
        }
    }
}
#endif
