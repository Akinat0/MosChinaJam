#if UNITY_EDITOR
using TradeSim.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace TradeSim.EditorTools
{
    public static class CraftRecipePrefabBuilder
    {
        const string RowPath = "Assets/Prefabs/UI/CraftRecipeRow.prefab";
        const string ListPath = "Assets/Prefabs/UI/CraftRecipeList.prefab";

        [MenuItem("TradeSim/Install Recipe List", false, 15)]
        public static void Install()
        {
            var row = EnsureRow();
            var list = EnsureList(row);
            const string path = "Assets/Prefabs/UI/GameCanvas.prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var hud = root.GetComponent<GameHud>();
                var so = new SerializedObject(hud);
                if (so.FindProperty("recipeList").objectReferenceValue != null) return;
                var hint = root.transform.Find("LeftColumn/CraftPoolHint");
                if (hint == null) throw new System.InvalidOperationException("Recipe list placeholder not found");
                var panel = (GameObject)PrefabUtility.InstantiatePrefab(list.gameObject, hint.parent);
                var rect = (RectTransform)panel.transform;
                var source = (RectTransform)hint;
                rect.anchorMin = source.anchorMin; rect.anchorMax = source.anchorMax;
                rect.pivot = source.pivot; rect.sizeDelta = source.sizeDelta; rect.anchoredPosition = source.anchoredPosition;
                hint.gameObject.SetActive(false);
                so.FindProperty("recipeList").objectReferenceValue = panel.GetComponent<CraftRecipeListView>();
                so.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
            AssetDatabase.SaveAssets();
        }

        static CraftRecipeRowView EnsureRow()
        {
            var existing = AssetDatabase.LoadAssetAtPath<CraftRecipeRowView>(RowPath);
            if (existing != null) return existing;
            var root = new GameObject("CraftRecipeRow", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement), typeof(CraftRecipeRowView));
            root.GetComponent<RectTransform>().sizeDelta = new Vector2(420,88);
            var le = root.GetComponent<LayoutElement>(); le.preferredHeight = 88; le.minHeight = 88;
            var layout = root.GetComponent<HorizontalLayoutGroup>();
            layout.childAlignment = TextAnchor.MiddleCenter; layout.spacing = 12;
            layout.childControlHeight = layout.childControlWidth = true;
            layout.childForceExpandHeight = layout.childForceExpandWidth = false;
            var a = Icon(root.transform, "IngredientA");
            Sign(root.transform, "+");
            var b = Icon(root.transform, "IngredientB");
            Sign(root.transform, "=");
            var output = Icon(root.transform, "Result");
            root.GetComponent<CraftRecipeRowView>().Bind(a,b,output);
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, RowPath);
            Object.DestroyImmediate(root);
            return prefab.GetComponent<CraftRecipeRowView>();
        }

        static RecipeItemIconView Icon(Transform parent, string name)
        {
            var bg = UiFactory.CreatePanel(name,parent,UiFactory.SlotTan);
            var le = bg.gameObject.AddComponent<LayoutElement>();
            le.minWidth = le.preferredWidth = 72; le.minHeight = le.preferredHeight = 72;
            var image = UiFactory.CreatePanel("Icon", bg.transform, Color.white);
            UiFactory.Stretch(image.rectTransform,8);
            image.preserveAspect = true; image.raycastTarget = false;
            var hover = bg.gameObject.AddComponent<RecipeItemIconView>(); hover.Bind(image);
            return hover;
        }
        static void Sign(Transform parent, string sign)
        {
            var label = UiFactory.CreateText(sign=="+"?"Plus":"Equals",parent,sign,28);
            label.raycastTarget = false;
            var le = label.gameObject.AddComponent<LayoutElement>();
            le.minWidth = le.preferredWidth = 24; le.minHeight = le.preferredHeight = 72;
        }
        static CraftRecipeListView EnsureList(CraftRecipeRowView row)
        {
            var existing = AssetDatabase.LoadAssetAtPath<CraftRecipeListView>(ListPath);
            if (existing != null) return existing;
            var root = new GameObject("CraftRecipeList", typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(CraftRecipeListView));
            root.GetComponent<RectTransform>().sizeDelta = new Vector2(470,520);
            root.GetComponent<UnityEngine.UI.Image>().color = new Color(1,1,1,0.1f);
            var title = UiFactory.CreateText("Title",root.transform,"Рецепты",28);
            title.raycastTarget = false;
            title.fontStyle = FontStyles.Bold;
            UiFactory.SetAnchors(title.rectTransform,new Vector2(0,1),Vector2.one,new Vector2(12,-48),new Vector2(-12,-8));
            var scroll = UiFactory.CreateScroll("RecipeScroll",root.transform,out var content);
            UiFactory.Stretch((RectTransform)scroll.transform,8);
            ((RectTransform)scroll.transform).offsetMax = new Vector2(-8,-56);
            scroll.movementType = ScrollRect.MovementType.Clamped; scroll.scrollSensitivity = 30;
            var group = content.GetComponent<VerticalLayoutGroup>();
            group.spacing = 8; group.padding = new RectOffset(4,4,4,4);
            var viewport = scroll.viewport;
            viewport.offsetMax = new Vector2(-24,-4);
            var bar = UiFactory.CreatePanel("Scrollbar",scroll.transform,new Color(0,0,0,0.12f));
            UiFactory.SetAnchors(bar.rectTransform,new Vector2(1,0),Vector2.one,new Vector2(-18,4),new Vector2(-4,-4));
            var sliding = UiFactory.CreateRect("SlidingArea",bar.transform); UiFactory.Stretch(sliding);
            var handle = UiFactory.CreatePanel("Handle",sliding,UiFactory.SlotTan); UiFactory.Stretch(handle.rectTransform);
            var scrollbar = bar.gameObject.AddComponent<Scrollbar>();
            scrollbar.direction = Scrollbar.Direction.BottomToTop;
            scrollbar.handleRect = handle.rectTransform; scrollbar.targetGraphic = handle;
            scroll.verticalScrollbar = scrollbar;
            scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
            root.GetComponent<CraftRecipeListView>().Bind(content,row,scroll);
            var prefab = PrefabUtility.SaveAsPrefabAsset(root,ListPath);
            Object.DestroyImmediate(root);
            return prefab.GetComponent<CraftRecipeListView>();
        }
    }
}
#endif
