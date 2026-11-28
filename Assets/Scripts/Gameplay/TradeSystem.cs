using TradeSim.Core;
using TradeSim.Levels;
using TradeSim.Network;

namespace TradeSim.Gameplay
{
    public static class TradeSystem
    {
        public static bool CanExecute(
            LevelDefinition level,
            PlayerNetworkState host,
            PlayerNetworkState client)
        {
            if (level == null || host == null || client == null)
                return false;

            string hostOffer = ItemIds.Normalize(host.OfferedItemId.Value);
            string clientOffer = ItemIds.Normalize(client.OfferedItemId.Value);
            bool hostGives = !string.IsNullOrEmpty(hostOffer);
            bool clientGives = !string.IsNullOrEmpty(clientOffer);

            if (!hostGives && !clientGives)
                return false;

            bool oneSided = hostGives ^ clientGives;
            if (oneSided && !level.allowOneSidedTrade)
                return false;

            return host.TradeConfirmed.Value && client.TradeConfirmed.Value;
        }
    }
}
