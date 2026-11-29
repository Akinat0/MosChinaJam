using System;
using System.Linq;
using TradeSim.UI;
using TradeSim.Network;
using UnityEngine;
public static class OpponentActivityScenarios
{
    static int checks;
    static void Check(bool value,string message) { checks++; if(!value) throw new Exception(message); }
    public static string RunServerState()
    {
        checks=0;
        var player=GameSession.Instance.GetLocalPlayer();
        var previous=player.ActivityZone.Value;
        int changed=0;
        void OnChanged(PlayerActivityZone a,PlayerActivityZone b) { changed++; }
        player.ActivityZone.OnValueChanged+=OnChanged;
        try
        {
            player.RequestActivityServerRpc(PlayerActivityZone.Inventory);
            Check(player.ActivityZone.Value==PlayerActivityZone.Inventory,"Owner RPC sets authoritative state");
            player.RequestActivityServerRpc(PlayerActivityZone.Inventory);
            Check(changed==1,"Repeated state does not replicate");
            player.RequestActivityServerRpc((PlayerActivityZone)255);
            Check(player.ActivityZone.Value==PlayerActivityZone.Inventory && changed==1,"Invalid enum rejected");
            player.RequestActivityServerRpc(PlayerActivityZone.EmojiChat);
            Check(player.ActivityZone.Value==PlayerActivityZone.EmojiChat && changed==2,"Changed state replicates");
        }
        finally { player.ActivityZone.OnValueChanged-=OnChanged; player.RequestActivityServerRpc(previous); }
        return checks+" server activity checks passed";
    }
    public static string Run()
    {
        checks=0;
        var gate=new ChangedValueThrottle<PlayerActivityZone>();
        Check(gate.TryTake(PlayerActivityZone.None,0),"First value immediate");
        Check(!gate.TryTake(PlayerActivityZone.None,0.1),"Unchanged values do not repeat");
        Check(!gate.TryTake(PlayerActivityZone.Inventory,0.2),"No update before one second");
        Check(!gate.TryTake(PlayerActivityZone.Craft,0.8),"Intermediate change is coalesced");
        Check(gate.TryTake(PlayerActivityZone.Trade,1),"Latest state at one second");
        Check(!gate.TryTake(PlayerActivityZone.Trade,2),"No heartbeat");
        Check(gate.TryTake(PlayerActivityZone.EmojiChat,2.01),"Change after cooldown immediate");
        Check(!gate.TryTake(PlayerActivityZone.None,2.2),"Outside also throttled");
        Check(!gate.TryTake(PlayerActivityZone.EmojiChat,3.2),"Return to sent state cancels pending change");
        Check(gate.TryTake(PlayerActivityZone.None,3.21),"Outside eventually sent");
        gate.Reset(); Check(gate.TryTake(PlayerActivityZone.Inventory,3.22),"New session gets first value");
        var textGate=new ChangedValueThrottle<string>();
        Check(textGate.TryTake("Русский думает",0),"First text immediate");
        Check(!textGate.TryTake("Китаец думает",0.9),"Receiver display also throttled");
        Check(textGate.TryTake("Китаец выбирает эмодзи",1),"Receiver shows latest text");
        var view=UnityEngine.Object.FindAnyObjectByType<OpponentActivityView>();
        Check(view!=null,"View exists");
        var phrases=new[]{"думает","смотрит в инвентарь","думает, что создать","думает, что обменять","выбирает эмодзи"};
        for(byte seat=0;seat<2;seat++) for(int i=0;i<5;i++)
            Check(view.FormatStatus(seat,(PlayerActivityZone)i)==(seat==0?"Русский":"Китаец")+" "+phrases[i],"Role and zone text");
        string[] names={"InventoryGrid","LeftColumn","ActivityArea","ChatScroll","ChatCompose","EmojiScroll"};
        var zones=new[]{PlayerActivityZone.Inventory,PlayerActivityZone.Craft,PlayerActivityZone.Trade,PlayerActivityZone.EmojiChat,PlayerActivityZone.EmojiChat,PlayerActivityZone.EmojiChat};
        for(int i=0;i<names.Length;i++)
        {
            var rect=GameObject.Find(names[i]).GetComponent<RectTransform>();
            var point=RectTransformUtility.WorldToScreenPoint(null,rect.TransformPoint(rect.rect.center));
            Check(view.DetectZone(point)==zones[i],"Zone hit test: "+names[i]);
        }
        Check(view.DetectZone(new Vector2(-100,-100))==PlayerActivityZone.None,"Outside zones");
        return checks+" opponent activity checks passed";
    }
}
