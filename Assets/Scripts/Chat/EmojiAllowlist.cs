using System.Collections.Generic;
using UnityEngine;

namespace TradeSim.Chat
{
    [CreateAssetMenu(menuName = "TradeSim/Emoji Allowlist", fileName = "EmojiAllowlist")]
    public class EmojiAllowlist : ScriptableObject
    {
        public List<string> emojis = new();

        readonly HashSet<string> _set = new();

        public void Rebuild()
        {
            _set.Clear();
            foreach (var emoji in emojis)
            {
                if (!string.IsNullOrEmpty(emoji))
                    _set.Add(emoji);
            }
        }

        public bool IsAllowed(string emoji)
        {
            if (_set.Count == 0)
                Rebuild();
            return _set.Contains(emoji);
        }

        public IReadOnlyList<string> All => emojis;
    }
}
