using Unity.Collections;

namespace TradeSim.Core
{
    public static class ItemIds
    {
        public static string Normalize(FixedString64Bytes value) => Normalize(value.ToString());

        public static string Normalize(FixedString128Bytes value) => Normalize(value.ToString());

        public static string Normalize(FixedString512Bytes value) => Normalize(value.ToString());

        public static string Normalize(string value)
        {
            if (string.IsNullOrEmpty(value))
                return string.Empty;
            return value.Trim('\0', ' ', '\r', '\n');
        }
    }
}
