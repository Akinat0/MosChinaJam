namespace TradeSim.Network
{
    public static class HotseatRuntime
    {
        public static bool Enabled { get; set; }

        public static void Clear()
        {
            Enabled = false;
        }
    }
}
