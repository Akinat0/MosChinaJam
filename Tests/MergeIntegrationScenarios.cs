// Run on a fresh hotseat session in Game, using unity command script run.
using System;
using TradeSim.Network;
public static class MergeIntegrationScenarios
{
    static int checks;
    static void Check(bool value, string message) { checks++; if (!value) throw new Exception(message); }
    static bool Move(PlayerNetworkState p,int source,int target) => p.ServerMove(source,target,source==PlayerNetworkState.Result?p.CraftPreview()?.result.itemId??"":p.ReadSlot(source),p.ReadSlot(target));
    static void Exchange(GameSession s,PlayerNetworkState a,PlayerNetworkState b)
    {
        a.RequestConfirmTradeServerRpc(true,s.TradeEpoch.Value);
        b.RequestConfirmTradeServerRpc(true,s.TradeEpoch.Value);
    }
    public static string RunHotseat()
    {
        checks=0;
        var s=GameSession.Instance;
        Check(s!=null && s.IsHotseat && s.IsServer,"Fresh hotseat session required");
        var a=s.GetPlayerBySeat(0); var b=s.GetPlayerBySeat(1);
        Check(a!=null && b!=null && a!=b,"Two separate seats");
        Check(a.OwnerClientId==b.OwnerClientId && a.UsesHostLoadout && !b.UsesHostLoadout,"Same owner, different roles");
        Check(a.ReadSlot(0)=="orange" && b.ReadSlot(0)=="lemon","Separate starting inventories");
        Check(Move(a,0,PlayerNetworkState.CraftA),"Stage A ingredient");
        s.PassHotseatTurn();
        Check(s.GetLocalPlayer()==b && b.ReadSlot(PlayerNetworkState.CraftA)=="","Switch to B");
        s.PassHotseatTurn();
        Check(s.GetLocalPlayer()==a && a.ReadSlot(PlayerNetworkState.CraftA)=="orange","A retains craft container");
        Check(Move(a,PlayerNetworkState.CraftA,PlayerNetworkState.Offer),"A offer");
        ushort old=s.TradeEpoch.Value;
        Check(Move(b,0,PlayerNetworkState.Offer),"B offer");
        a.RequestConfirmTradeServerRpc(true,old);
        Check(!a.TradeConfirmed.Value,"Stale confirmation rejected");
        a.RequestConfirmTradeServerRpc(true,s.TradeEpoch.Value);
        Check(a.TradeConfirmed.Value && !Move(a,PlayerNetworkState.Offer,0),"Confirmed offer locked");
        b.RequestConfirmTradeServerRpc(true,s.TradeEpoch.Value);
        Check(a.ReadSlot(0)=="lemon" && b.ReadSlot(0)=="orange","Trade transfers both offers");
        Check(a.ReadSlot(PlayerNetworkState.Offer)=="" && b.ReadSlot(PlayerNetworkState.Offer)=="","Offers emptied without duplication");
        Check(Move(a,0,PlayerNetworkState.Quest) && !s.LevelComplete.Value,"First quest alone does not win");
        Check(Move(b,0,PlayerNetworkState.Quest) && s.LevelComplete.Value,"Both submissions win");
        s.ServerReceiveEmoji(a.ChatIdentity,"👍");
        s.ServerReceiveEmoji(b.ChatIdentity,"🍋");
        Check(s.ChatLog.Count==2,"Messages present before level change");
        var emoji = UnityEngine.Object.FindAnyObjectByType<TradeSim.UI.EmojiButtonView>();
        emoji.GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
        var send = System.Linq.Enumerable.First(UnityEngine.Object.FindObjectsByType<UnityEngine.UI.Button>(), b=>b.name=="SendChatButton");
        Check(send.interactable,"Draft present before level change");
        s.ServerAdvanceLevel();
        Check(!send.interactable,"Level transition clears draft");
        Check(s.ChatLog.Count==0,"Level transition clears shared chat");
        Check(!s.LevelComplete.Value && !a.QuestComplete.Value && !b.QuestComplete.Value,"Both quests reset");
        Check(a.ReadSlot(0)=="box" && b.ReadSlot(0)=="screw","Level two uses seat roles");
        Check(Move(b,0,PlayerNetworkState.Offer),"Donate screw");
        Exchange(s,a,b);
        Check(a.ReadSlot(2)=="screw" && b.ReadSlot(PlayerNetworkState.Offer)=="","One-sided transfer");
        Check(Move(a,0,PlayerNetworkState.CraftA) && Move(a,2,PlayerNetworkState.CraftB),"Stage juicer recipe");
        Check(Move(a,PlayerNetworkState.Result,0) && a.ReadSlot(0)=="juicer","Craft juicer");
        Check(Move(a,0,PlayerNetworkState.CraftA) && Move(a,1,PlayerNetworkState.CraftB),"Stage orange juice");
        Check(Move(a,PlayerNetworkState.Result,0) && a.ReadSlot(PlayerNetworkState.CraftA)=="juicer","Tool survives");
        Check(Move(a,0,PlayerNetworkState.Offer) && Move(b,1,PlayerNetworkState.Offer),"Exchange juice for lemon");
        Exchange(s,a,b);
        Check(a.ReadSlot(0)=="lemon" && b.ReadSlot(0)=="orange_juice","Trade output for ingredient");
        Check(Move(a,0,PlayerNetworkState.CraftB) && Move(a,PlayerNetworkState.Result,0),"Craft lemon juice");
        Check(!Move(b,0,PlayerNetworkState.Quest+1),"Unknown quest rejected");
        Check(Move(a,0,PlayerNetworkState.Quest) && Move(b,0,PlayerNetworkState.Quest),"Submit both juices");
        Check(s.LevelComplete.Value,"Complete second level");
        s.ServerReceiveEmoji(a.ChatIdentity,"👍"); s.ServerReceiveEmoji(b.ChatIdentity,"🍋");
        Check(s.ChatLog[s.ChatLog.Count-2].ToString().StartsWith("0:") && s.ChatLog[s.ChatLog.Count-1].ToString().StartsWith("1:"),"Separate hotseat chat identities");
        return checks+" merge integration checks passed";
    }
}
