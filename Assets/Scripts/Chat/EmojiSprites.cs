using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace TradeSim.Chat
{
    public static class EmojiSprites
    {
        static readonly Dictionary<string, Sprite> Cache = new();
        static readonly Dictionary<string, string> ResourceNames = new();

        static EmojiSprites()
        {
            Map("👍", "1f44d");
            Map("👎", "1f44e");
            Map("😀", "1f600");
            Map("😮", "1f62e");
            Map("😢", "1f622");
            Map("😡", "1f621");
            Map("🍊", "1f34a");
            Map("🍋", "1f34b");
            Map("🍎", "1f34e");
            Map("🍌", "1f34c");
            Map("🍇", "1f347");
            Map("🍉", "1f349");
            Map("➡️", "27a1");
            Map("⬅️", "2b05");
            Map("⬆️", "2b06");
            Map("⬇️", "2b07");
            Map("🔄", "1f504");
            Map("❓", "2753");
            Map("✅", "2705");
            Map("❌", "274c");
            Map("🤝", "1f91d");
            Map("🎁", "1f381");
            Map("✋", "270b");
            Map("🙏", "1f64f");
            Map("1️⃣", "31-20e3");
            Map("2️⃣", "32-20e3");
            Map("3️⃣", "33-20e3");
            Map("4️⃣", "34-20e3");
            Map("5️⃣", "35-20e3");
            Map("6️⃣", "36-20e3");
        }

        static void Map(string emoji, string resourceName)
        {
            ResourceNames[emoji] = resourceName;
        }

        public static bool TryGet(string emoji, out Sprite sprite)
        {
            sprite = null;
            if (string.IsNullOrEmpty(emoji))
                return false;

            if (Cache.TryGetValue(emoji, out sprite) && sprite != null)
                return true;

            string resource = ResolveResourceName(emoji);
            if (string.IsNullOrEmpty(resource))
                return false;

            sprite = Resources.Load<Sprite>($"Emojis/{resource}");
            if (sprite == null)
            {
                Sprite[] all = Resources.LoadAll<Sprite>($"Emojis/{resource}");
                if (all != null && all.Length > 0)
                    sprite = all[0];
            }

            if (sprite == null)
                return false;

            Cache[emoji] = sprite;
            return true;
        }

        static string ResolveResourceName(string emoji)
        {
            if (ResourceNames.TryGetValue(emoji, out string mapped))
                return mapped;

            var builder = new StringBuilder();
            var enumerator = StringInfo.GetTextElementEnumerator(emoji);
            while (enumerator.MoveNext())
            {
                string element = enumerator.GetTextElement();
                int i = 0;
                while (i < element.Length)
                {
                    int code = char.ConvertToUtf32(element, i);
                    i += code > 0xFFFF ? 2 : 1;
                    if (code == 0xFE0F)
                        continue;
                    if (builder.Length > 0)
                        builder.Append('-');
                    builder.Append(code.ToString("x"));
                }
            }

            return builder.ToString();
        }
    }
}
