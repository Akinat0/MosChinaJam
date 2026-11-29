#if UNITY_EDITOR
using System.Collections.Generic;
using TradeSim.Core;
using TradeSim.Levels;
using TradeSim.Network;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace TradeSim.EditorTools
{
    // Explicit content rebuild only. Runtime content is read from the editable assets.
    public static class CampaignContentBuilder
    {
        public static void Create()
        {
            foreach (var path in new[] { "Assets/ScriptableObjects", "Assets/ScriptableObjects/Items", "Assets/ScriptableObjects/Recipes", "Assets/ScriptableObjects/Levels", "Assets/Resources", "Assets/Art", "Assets/Art/Items" })
                if (!AssetDatabase.IsValidFolder(path)) AssetDatabase.CreateFolder(System.IO.Path.GetDirectoryName(path).Replace('\\','/'), System.IO.Path.GetFileName(path));
            var items = new List<ItemDefinition>();
            var byId = new Dictionary<string, ItemDefinition>();
            ItemDefinition Item(string id, string name, float r, float g, float b, string tag = null)
            {
                var item = TradeSimBootstrap.CreateItem(id, name, new Color(r,g,b), tag);
                items.Add(item); byId.Add(id,item); return item;
            }
            Item("rice", "Рис", .95f,.92f,.80f);
            Item("noodles", "Лапша", .95f,.75f,.35f);
            Item("tofu", "Тофу", .92f,.88f,.72f);
            Item("sugar_cane", "Тростник", .45f,.72f,.25f);
            Item("lychee", "Личи", .90f,.35f,.50f);
            Item("bread", "Хлеб", .62f,.34f,.15f);
            Item("cucumber", "Огурец", .20f,.60f,.20f);
            Item("potato", "Картофель", .72f,.53f,.30f);
            Item("cranberry", "Клюква", .75f,.08f,.18f);
            Item("sour_cream", "Сметана", 1,.98f,.90f);
            Item("knife", "Нож", .55f,.65f,.75f,"tool");
            Item("knife_handle", "Ручка ножа", .40f,.22f,.12f);
            Item("knife_blade", "Лезвие ножа", .72f,.78f,.84f);
            Item("tofu_noodles", "Лапша с тофу", .90f,.70f,.40f);
            Item("tofu_rice", "Рис с тофу", .88f,.83f,.62f);
            Item("lychee_on_cane", "Личи на тростнике", .80f,.42f,.42f);
            Item("mashed_potatoes_sour_cream", "Пюре со сметаной", .96f,.85f,.55f);
            Item("cucumber_sandwich", "Бутерброд с огурцом", .55f,.65f,.25f);
            Item("smashed_cucumber", "Битый огурец", .35f,.75f,.30f);
            Item("sugar", "Сахар", .98f,.98f,1);
            var database = TradeSimBootstrap.CreateItemDatabase(items.ToArray());
            var recipes = new List<CraftRecipe>();
            void Recipe(string a,string b,string result) => recipes.Add(TradeSimBootstrap.CreateRecipe(a+"_"+b+"_"+result,byId[a],byId[b],byId[result]));
            Recipe("knife_handle","knife_blade","knife");
            Recipe("noodles","tofu","tofu_noodles");
            Recipe("rice","tofu","tofu_rice");
            Recipe("sugar_cane","lychee","lychee_on_cane");
            Recipe("potato","sour_cream","mashed_potatoes_sour_cream");
            Recipe("cucumber","bread","cucumber_sandwich");
            Recipe("cucumber","knife","smashed_cucumber");
            Recipe("sugar_cane","knife","sugar");
            var catalog = AssetDatabase.LoadAssetAtPath<GameContentCatalog>("Assets/Resources/GameContentCatalog.asset");
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<GameContentCatalog>();
                AssetDatabase.CreateAsset(catalog,"Assets/Resources/GameContentCatalog.asset");
            }
            catalog.levels = new List<LevelDefinition>(); catalog.recipes = recipes;
            List<ItemDefinition> Loadout(string[] ids)
            {
                var list = new List<ItemDefinition>();
                foreach (var id in ids) list.Add(byId[id]);
                return list;
            }
            void Level(int number, string name, string[] chinese, string[] russian, string chineseGoal, string russianGoal)
            {
                string id = $"level{number:00}_{name}";
                string path = $"Assets/ScriptableObjects/Levels/Level{number:00}_{name}.asset";
                var level = AssetDatabase.LoadAssetAtPath<LevelDefinition>(path);
                if (level == null) { level = ScriptableObject.CreateInstance<LevelDefinition>(); AssetDatabase.CreateAsset(level,path); }
                level.levelId = id; level.maxSlots = 8; level.allowOneSidedTrade = true;
                level.clientLoadout = new RoleLoadout { startingItems = Loadout(chinese), questItems = Loadout(new[]{chineseGoal}) };
                level.hostLoadout = new RoleLoadout { startingItems = Loadout(russian), questItems = Loadout(new[]{russianGoal}) };
                level.allowedRecipes = new List<CraftRecipe>(recipes);
                EditorUtility.SetDirty(level); catalog.levels.Add(level);
            }
            var chineseFood = new[]{"rice","noodles","tofu","sugar_cane","lychee"};
            var russianFood = new[]{"bread","cucumber","potato","cranberry","sour_cream"};
            var blades = new[]{"knife_blade","knife_blade","sugar_cane","lychee"};
            var handles = new[]{"knife_handle","knife_handle","cucumber","cranberry"};
            Level(1,"RiceCucumber", new[]{"rice"},new[]{"cucumber"},"cucumber","rice");
            Level(2,"TofuSourCream",chineseFood,russianFood,"sour_cream","tofu");
            Level(3,"FoodDishes",chineseFood,russianFood,"mashed_potatoes_sour_cream","lychee_on_cane");
            Level(4,"KnifePartsA",blades,handles,"sugar","smashed_cucumber");
            Level(5,"KnifePartsB",blades,handles,"sugar","smashed_cucumber");
            Level(6,"SharedKnife",new[]{"knife"},new[]{"cucumber","sugar_cane"},"sugar","smashed_cucumber");
            Level(7,"FinalExchange",new[]{"knife_blade","sugar_cane"},new[]{"knife_handle","cucumber"},"smashed_cucumber","sugar_cane");
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();

            // Keep the session prefab's initial references on the active campaign.
            const string sessionPath = "Assets/Resources/Network/GameSession.prefab";
            var sessionRoot = PrefabUtility.LoadPrefabContents(sessionPath);
            try
            {
                var session = new SerializedObject(sessionRoot.GetComponent<GameSession>());
                session.FindProperty("level").objectReferenceValue = catalog.levels[0];
                session.FindProperty("itemDatabase").objectReferenceValue = database;
                session.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(sessionRoot,sessionPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(sessionRoot); }
            GameContent.Build();
        }
    }
}
#endif
