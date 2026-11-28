using System;
using TMPro;
using TradeSim.Chat;
using UnityEngine;
using UnityEngine.UI;

namespace TradeSim.UI
{
    public class EmojiButtonView : MonoBehaviour
    {
        [SerializeField] Image icon;
        [SerializeField] TMP_Text label;
        [SerializeField] Button button;

        string _emoji;

        public void Bind(Image iconImage, TMP_Text text, Button btn)
        {
            icon = iconImage;
            label = text;
            button = btn;
        }

        public void Setup(string emoji, Action<string> onClick)
        {
            _emoji = emoji;
            if (button != null)
            {
                button.onClick.RemoveAllListeners();
                button.onClick.AddListener(() => onClick?.Invoke(_emoji));
            }

            if (EmojiSprites.TryGet(emoji, out var sprite))
            {
                if (icon != null)
                {
                    icon.enabled = true;
                    icon.sprite = sprite;
                    icon.color = Color.white;
                    icon.preserveAspect = true;
                }

                if (label != null)
                    label.gameObject.SetActive(false);
                return;
            }

            if (icon != null)
                icon.enabled = false;
            if (label != null)
            {
                label.gameObject.SetActive(true);
                label.text = emoji;
                label.emojiFallbackSupport = true;
            }
        }
    }
}
