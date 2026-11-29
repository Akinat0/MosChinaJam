using TMPro;
using TradeSim.Chat;
using UnityEngine;
using UnityEngine.UI;

namespace TradeSim.UI
{
    public class ChatEmojiIconView : MonoBehaviour
    {
        [SerializeField] Image icon;
        [SerializeField] TMP_Text fallbackLabel;

        public void SetEmoji(string emoji)
        {
            if (EmojiSprites.TryGet(emoji, out var sprite))
            {
                if (icon != null)
                {
                    icon.enabled = true;
                    icon.sprite = sprite;
                    icon.preserveAspect = true;
                }

                if (fallbackLabel != null)
                    fallbackLabel.gameObject.SetActive(false);
                return;
            }

            if (icon != null)
                icon.enabled = false;
            if (fallbackLabel != null)
            {
                fallbackLabel.gameObject.SetActive(true);
                fallbackLabel.text = emoji;
            }
        }
    }
}
