using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using TradeSim.UI;

public static class UpdateChatBubblePrefab
{
    const string PrefabPath = "Assets/Prefabs/UI/ChatBubble.prefab";
    const string OwnSpritePath = "Assets/Sprites/dialog_1.png";
    const string PartnerSpritePath = "Assets/Sprites/dialog_2.png";

    public static string Main()
    {
        var own = AssetDatabase.LoadAllAssetsAtPath(OwnSpritePath).OfType<Sprite>().First();
        var partner = AssetDatabase.LoadAllAssetsAtPath(PartnerSpritePath).OfType<Sprite>().First();

        var root = PrefabUtility.LoadPrefabContents(PrefabPath);
        var rect = root.GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(450f, 45f);

        var layout = root.GetComponent<LayoutElement>();
        layout.minHeight = 45f;
        layout.preferredHeight = 45f;
        layout.preferredWidth = 450f;
        layout.flexibleWidth = -1f;

        var image = root.GetComponent<Image>();
        image.sprite = own;
        image.color = Color.white;
        image.type = Image.Type.Simple;
        image.preserveAspect = false;

        var view = root.GetComponent<ChatBubbleView>();
        var so = new SerializedObject(view);
        so.FindProperty("ownMessageSprite").objectReferenceValue = own;
        so.FindProperty("partnerMessageSprite").objectReferenceValue = partner;
        so.ApplyModifiedPropertiesWithoutUndo();

        PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        PrefabUtility.UnloadPrefabContents(root);
        AssetDatabase.SaveAssets();
        return $"ChatBubble updated: {own.name}/{partner.name} @ 450x45";
    }
}
