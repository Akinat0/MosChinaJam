// Run in Game Play Mode: unity command script run --file Tests/CraftRecipeListScenarios.cs --entry CraftRecipeListScenarios.Run
using System;
using System.Linq;
using System.Collections.Generic;
using TradeSim.Core;
using TradeSim.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public static class CraftRecipeListScenarios
{
    static int checks;
    static void Check(bool value,string message) { checks++; if(!value) throw new Exception(message); }
    public static string Run()
    {
        checks=0;
        var recipes=GameContent.GetAllRecipes();
        Check(recipes.Count==3,"All three game recipes");
        Check(recipes[0].result.itemId=="juicer" && recipes[1].result.itemId=="lemon_juice" && recipes[2].result.itemId=="orange_juice","Stable order");
        var level=GameContent.Level01; var previous=level.allowedRecipes;
        var invalid=ScriptableObject.CreateInstance<CraftRecipe>();
        try
        {
            level.allowedRecipes=new List<CraftRecipe>{recipes[0],null,invalid,recipes[0]};
            Check(GameContent.GetAllRecipes().Count==3,"Skip duplicates and invalid recipes");
        }
        finally { level.allowedRecipes=previous; UnityEngine.Object.DestroyImmediate(invalid); }
        var list=UnityEngine.Object.FindAnyObjectByType<CraftRecipeListView>();
        Check(list!=null,"List is installed");
        var scroll=list.GetComponentInChildren<ScrollRect>();
        Check(scroll.vertical && !scroll.horizontal && scroll.viewport.GetComponent<RectMask2D>()!=null,"Vertical masked scroll");
        Check(scroll.verticalScrollbar!=null,"Scrollbar assigned");
        var rows=list.GetComponentsInChildren<CraftRecipeRowView>();
        Check(rows.Length==3,"Three rows built");
        var icons=list.GetComponentsInChildren<RecipeItemIconView>();
        Check(icons.Length==9,"Nine recipe icons");
        var pointer=new PointerEventData(EventSystem.current);
        foreach(var icon in icons)
        {
            Check(ExecuteEvents.GetEventHandler<IDragHandler>(icon.gameObject)==scroll.gameObject,"Icon drag routes to scroll");
            Check(ExecuteEvents.GetEventHandler<IDropHandler>(icon.gameObject)==null,"Icon cannot receive items");
            icon.OnPointerEnter(pointer);
            var tooltip=UnityEngine.Object.FindAnyObjectByType<ItemTooltipView>();
            Check(tooltip!=null,"Tooltip visible");
            var text=tooltip.GetComponentsInChildren<TMPro.TMP_Text>();
            Check(text.First(t=>t.name=="Title").text==icon.Item.displayName && text.First(t=>t.name=="Description").text==icon.Item.description,"Tooltip uses config");
            Check(tooltip.transform.parent==list.GetComponentInParent<Canvas>().transform,"Tooltip outside mask");
            icon.OnPointerExit(pointer);
        }
        list.Initialize(null);
        Check(list.GetComponentsInChildren<CraftRecipeRowView>().Length==3,"Initialize does not duplicate rows");
        var extra=new List<GameObject>();
        try
        {
            for(int i=0;i<12;i++) extra.Add(UnityEngine.Object.Instantiate(rows[0].gameObject,scroll.content));
            Canvas.ForceUpdateCanvases();
            Check(scroll.content.rect.height>scroll.viewport.rect.height,"Overflow content taller than viewport");
            scroll.verticalNormalizedPosition=1;
            var before=scroll.content.anchoredPosition.y;
            pointer.scrollDelta=new Vector2(0,-4);
            scroll.OnScroll(pointer);
            Check(scroll.content.anchoredPosition.y>before,"Mouse wheel scrolls");
            var mid=scroll.content.anchoredPosition.y;
            pointer.position=RectTransformUtility.WorldToScreenPoint(null,scroll.viewport.position);
            scroll.OnInitializePotentialDrag(pointer); scroll.OnBeginDrag(pointer);
            pointer.position+=new Vector2(0,40); scroll.OnDrag(pointer); scroll.OnEndDrag(pointer);
            Check(scroll.content.anchoredPosition.y>mid,"Pointer drag scrolls");
        }
        finally
        {
            foreach(var obj in extra) UnityEngine.Object.DestroyImmediate(obj);
            Canvas.ForceUpdateCanvases(); scroll.verticalNormalizedPosition=1;
        }
        return checks+" recipe list checks passed";
    }
}
