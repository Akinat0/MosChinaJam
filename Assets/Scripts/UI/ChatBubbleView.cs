using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TradeSim.UI
{
    public class ChatBubbleView : MonoBehaviour
    {
        public const float EmojiSize = 32f;

        [SerializeField] Image background;
        [SerializeField] Transform iconsRoot;
        [SerializeField] TMP_Text label;
        [SerializeField] ChatEmojiIconView emojiIconPrefab;

        public void Bind(Image bg, Transform icons, TMP_Text text, ChatEmojiIconView iconPrefab)
        {
            background = bg;
            iconsRoot = icons;
            label = text;
            emojiIconPrefab = iconPrefab;
        }

        public void SetEmoji(string emojiPayload, bool mine)
        {
            if (background != null)
                background.color = mine ? new Color(0.85f, 0.95f, 0.7f) : new Color(0.95f, 0.9f, 0.75f);

            var emojis = SplitPayload(emojiPayload);
            ClearIcons();

            if (emojis.Count == 0)
            {
                if (label != null)
                {
                    label.gameObject.SetActive(true);
                    label.text = emojiPayload;
                }

                return;
            }

            if (label != null)
                label.gameObject.SetActive(false);

            if (iconsRoot == null || emojiIconPrefab == null)
                return;

            for (int i = 0; i < emojis.Count; i++)
            {
                ChatEmojiIconView view = Instantiate(emojiIconPrefab, iconsRoot);
                view.gameObject.SetActive(true);
                view.SetEmoji(emojis[i]);
            }
        }

        void ClearIcons()
        {
            if (iconsRoot == null)
                return;
            for (int i = iconsRoot.childCount - 1; i >= 0; i--)
                Destroy(iconsRoot.GetChild(i).gameObject);
        }

        static List<string> SplitPayload(string payload)
        {
            var list = new List<string>();
            if (string.IsNullOrEmpty(payload))
                return list;

            string[] parts = payload.Split('|');
            for (int i = 0; i < parts.Length; i++)
            {
                if (!string.IsNullOrEmpty(parts[i]))
                    list.Add(parts[i]);
            }

            if (list.Count == 0)
                list.Add(payload);
            return list;
        }
    }
}