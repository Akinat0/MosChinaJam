// Run in Play Mode after starting a local host and spawning GameSession:
// unity command script run --file Tests/ItemSlotScenarios.cs --entry ItemSlotScenarios.Run
using System;
using System.Linq;
using TradeSim.UI;
using UnityEngine.EventSystems;
using TradeSim.Core;
using TradeSim.Network;
using Unity.Collections;
using UnityEngine;

public static class ItemSlotScenarios
{
    static int checks;
    static void Check(bool value, string message) { checks++; if (!value) throw new Exception(message); }
    static bool Move(PlayerNetworkState p, int from, int to) => p.ServerMove(from, to, from == PlayerNetworkState.Result ? p.CraftPreview()?.result.itemId ?? "" : p.ReadSlot(from), p.ReadSlot(to));
    public static string Run()
    {
        checks = 0;
        var session = GameSession.Instance;
        var p = session.GetLocalPlayer();
        Check(p != null && p.IsServer, "A local host is required");
        p.ServerResetForLevel();
        Check(Move(p,0,1), "inventory move");
        Check(p.ReadSlot(0) == "" && p.ReadSlot(1) == "orange", "move conserves item");
        p.ServerSetSlot(0,"lemon");
        Check(Move(p,0,1) && p.ReadSlot(1)=="lemon" && p.ReadSlot(0)=="orange", "occupied slots swap");
        Check(!Move(p,0,PlayerNetworkState.PartnerOffer) && p.ReadSlot(0)=="orange", "partner offer rejects");
        Check(!Move(p,0,PlayerNetworkState.Result) && p.ReadSlot(0)=="orange", "result rejects input");
        Check(!Move(p,0,PlayerNetworkState.Quest), "wrong quest item rejects");
        Check(!p.ServerMove(0,2,"screw", ""), "stale source rejects");
        Check(Move(p,1,PlayerNetworkState.Quest) && p.ReadSlot(1)=="" && p.QuestComplete.Value, "quest consumes and completes");
        Check(UnityEngine.Object.FindObjectsByType<TMPro.TMP_Text>().First(t=>t.name=="QuestStatus").text=="Задание выполнено", "quest HUD updates with completion");
        p.ServerSetSlot(1,"lemon");
        Check(!Move(p,1,PlayerNetworkState.Quest) && p.ReadSlot(1)=="lemon", "quest cannot be submitted twice");
        Check(Move(p,0,PlayerNetworkState.Offer), "offer has own container");
        Check(p.ReadSlot(0)=="" && p.ReadSlot(PlayerNetworkState.Offer)=="orange", "offer transfer conserves item");
        Check(Move(p,PlayerNetworkState.Offer,0), "offer returns");
        session.ServerAdvanceLevel();
        Check(!p.QuestComplete.Value && p.ReadSlot(PlayerNetworkState.Offer)=="", "level resets containers and quest");
        p.ServerSetSlot(2,"screw");
        Check(Move(p,0,PlayerNetworkState.CraftA) && Move(p,2,PlayerNetworkState.CraftB), "stage ingredients");
        Check(p.CraftPreview()?.result.itemId=="juicer", "preview recipe");
        Check(!Move(p,PlayerNetworkState.Result,1) && p.CraftPreview()!=null, "occupied result destination preserves ingredients");
        Check(Move(p,PlayerNetworkState.Result,0), "craft commits into inventory");
        Check(p.ReadSlot(0)=="juicer" && p.ReadSlot(PlayerNetworkState.CraftA)=="" && p.ReadSlot(PlayerNetworkState.CraftB)=="", "craft consumes both ordinary inputs");
        Check(Move(p,0,PlayerNetworkState.CraftA) && Move(p,1,PlayerNetworkState.CraftB), "stage tool and orange");
        Check(Move(p,PlayerNetworkState.Result,0), "juice craft");
        Check(p.ReadSlot(0)=="orange_juice" && p.ReadSlot(PlayerNetworkState.CraftA)=="juicer" && p.ReadSlot(PlayerNetworkState.CraftB)=="", "tool survives craft");
        Check(!Move(p,PlayerNetworkState.Result,1), "cannot duplicate exhausted recipe");
        p.ServerSetSlot(1,"lemon");
        Check(Move(p,1,PlayerNetworkState.CraftB), "stage recipe for drag cancellation");
        var slots = UnityEngine.Object.FindObjectsByType<ItemSlotView>();
        var resultSlot = slots.First(s => s.Address == PlayerNetworkState.Result);
        var forbidden = slots.First(s => s.Address == PlayerNetworkState.PartnerOffer);
        var pointer = new PointerEventData(EventSystem.current);
        resultSlot.OnBeginDrag(pointer);
        resultSlot.OnEndDrag(pointer);
        Check(p.ReadSlot(PlayerNetworkState.CraftB)=="lemon" && p.CraftPreview()!=null, "cancelled result drag preserves ingredients");
        resultSlot.OnBeginDrag(pointer);
        forbidden.OnDrop(pointer);
        resultSlot.OnEndDrag(pointer);
        Check(p.ReadSlot(PlayerNetworkState.CraftB)=="lemon" && p.CraftPreview()!=null, "forbidden result drop preserves ingredients");
        return checks + " slot checks passed";
    }
}
