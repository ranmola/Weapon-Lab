using System;
using System.Collections.Generic;
using System.Reflection;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using WeaponLab;
using Object = UnityEngine.Object;

public static class Task005DShopVerification
{
    public static string Result = "Not run";
    private static readonly List<string> results = new List<string>();
    private static readonly List<ShopItemDefinition> fixtures = new List<ShopItemDefinition>();
    private static ShopManager shop;
    private static PlayerAutoWeapon weapon;
    private static PlayerMovement movement;
    private static EnemySpawner spawner;
    private static readonly string[] buffIds = { "rapid-fire", "scatter", "penetration", "damage", "range" };
    private static void Check(bool ok, string name) => results.Add((ok ? "PASS " : "FAIL ") + name);
    private static object Field(object target, string name) => target.GetType().GetField(name, BindingFlags.NonPublic | BindingFlags.Instance).GetValue(target);
    private static void Probe(Action<string> action) => typeof(ShopManager).GetField("commitProbe", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(shop, action);
    private static int Rank(string id)
    {
        if (!shop.Buffs.TryGetBuff(id, out _, out int level, out string reason)) throw new Exception(reason);
        return level;
    }
    private static void ClearCombat()
    {
        foreach (var r in Object.FindObjectsByType<EnemyKillReward>()) r.SuppressReward();
        foreach (var e in Object.FindObjectsByType<EnemyHealth>()) Object.DestroyImmediate(e.gameObject);
        foreach (var p in Object.FindObjectsByType<Projectile>()) Object.DestroyImmediate(p.gameObject);
    }
    private static ShopItemDefinition Item(string id, string buff, ShopPayment payment, int price, bool once = false)
    {
        var item = ScriptableObject.CreateInstance<ShopItemDefinition>(); fixtures.Add(item);
        var so = new SerializedObject(item);
        so.FindProperty("id").stringValue = id;
        so.FindProperty("buff").objectReferenceValue = AssetDatabase.LoadAssetAtPath<BuffDefinition>("Assets/Data/Buffs/" + buff + ".asset");
        so.FindProperty("shop").enumValueIndex = payment == ShopPayment.Gold ? 0 : 1;
        so.FindProperty("payment").enumValueIndex = (int)payment;
        so.FindProperty("price").intValue = price; so.FindProperty("oncePerRun").boolValue = once;
        so.ApplyModifiedPropertiesWithoutUndo(); return item;
    }
    private static void Catalog(ShopItemDefinition[] items)
    {
        var so = new SerializedObject(shop); var array = so.FindProperty("items"); array.arraySize = items.Length;
        for (int i = 0; i < items.Length; i++) array.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
        so.ApplyModifiedPropertiesWithoutUndo();
    }
    private static void Fresh(params ShopItemDefinition[] items)
    {
        Probe(null); shop.enabled = true; shop.EndSession(); shop.ResetForNewRun(out _);
        ClearCombat(); movement.enabled = false; weapon.enabled = false; spawner.enabled = false; Time.timeScale = 1;
        shop.Wallet.ResetForNewRun(); shop.Health.ResetForNewRun(); shop.Buffs.ResetForNewRun(out _);
        Catalog(items);
    }
    private static void Open()
    {
        if (!shop.BeginSession(out string reason)) throw new Exception(reason);
    }
    private static ShopOffer Offer(ShopItemDefinition item)
    {
        foreach (var offer in shop.GetOffers(item.Shop)) if (offer.Item == item) return offer;
        throw new Exception("Expected offer " + item.Id);
    }
    private static bool Buy(ShopOffer offer) => shop.TryPurchase(shop.SessionId, offer.Id, out _);
    private static string Snapshot()
    {
        string value = shop.Wallet.Balance + "/" + shop.Health.CurrentHealth + "/" + shop.Health.MaxHealth + "/" +
            shop.Health.SacrificedMaxHealth + "/" + shop.Health.IsDead + "/" + Field(shop.Health, "invulnerableUntil") + "/" +
            JsonUtility.ToJson(weapon.EffectiveStats) + "/" + Field(weapon, "nextAttackTime") + "/" + Field(weapon, "statsApplied") + "/" + Field(weapon, "useLegacyStats");
        foreach (var id in buffIds) value += "/" + Rank(id);
        foreach (ShopKind kind in Enum.GetValues(typeof(ShopKind))) foreach (var offer in shop.GetOffers(kind))
            value += "/" + offer.Id + "/" + offer.Sold + "/" + shop.WasBoughtOnce(offer.ItemId);
        return value;
    }

    public static async void Run(string reportPath = "Reports/Task005D_ShopResults.txt", string warningPath = "Reports/Task005D_ExpectedNotifications.txt")
    {
        if (!Application.isPlaying || Result == "Running") return;
        Result = "Running"; results.Clear(); fixtures.Clear();
        shop = Object.FindAnyObjectByType<ShopManager>();
        weapon = shop.Health.GetComponent<PlayerAutoWeapon>(); movement = shop.Health.GetComponent<PlayerMovement>();
        spawner = Object.FindAnyObjectByType<EnemySpawner>();
        var originalCatalog = new List<ShopItemDefinition>(); var ss = new SerializedObject(shop); var array = ss.FindProperty("items");
        for (int i = 0; i < array.arraySize; i++) originalCatalog.Add((ShopItemDefinition)array.GetArrayElementAtIndex(i).objectReferenceValue);
        bool oldMovement = movement.enabled, oldWeapon = weapon.enabled, oldSpawner = spawner.enabled;
        bool background = Application.runInBackground; float oldScale = Time.timeScale;
        var body = shop.Health.GetComponent<Rigidbody2D>(); var position = body.position;
        Application.runInBackground = true;
        int expectedWarnings = 0;
        Application.LogCallback log = (message, stack, type) =>
        {
            if (type == LogType.Warning && message.Contains("Shop observer failed after commit: ExpectedNotificationFailure")) expectedWarnings++;
        };
        Application.logMessageReceived += log;
        try
        {
            Fresh(originalCatalog.ToArray());
            Check(shop.ValidateCatalog(out _), "actual test item catalog valid"); Open();
            bool three = true;
            foreach (ShopKind kind in Enum.GetValues(typeof(ShopKind)))
            {
                var ids = new HashSet<string>(); foreach (var offer in shop.GetOffers(kind)) ids.Add(offer.BuffId);
                three &= shop.GetOffers(kind).Count == 3 && ids.Count == 3;
            }
            Check(three && GameObject.Find("DualShopPanel").activeInHierarchy, "actual two shops display three distinct Buff offers each");
            Check(GameObject.Find("ShopResources").GetComponent<Text>().text.Contains("测试商品"), "demo UI marks test products and pending prices");
            var first = shop.GetOffers(ShopKind.Gold)[0]; shop.Wallet.Add(first.Item.Price); Check(Buy(first), "actual configured test item can be purchased");
            string session = shop.SessionId; string firstId = first.Id; shop.SetVisible(false);
            Check(shop.IsOpen && !shop.IsVisible && Time.timeScale == 0, "hiding UI preserves active paused session");
            Open(); Check(shop.SessionId == session && shop.GetOffers(ShopKind.Gold)[0].Id == firstId && first.Sold, "reopening same session preserves offers and sold state");
            shop.EndSession(); Open();
            Check(!shop.TryPurchase(session, firstId, out _) && !shop.TryPurchase(shop.SessionId, firstId, out _), "old session and old offer identity rejected");
            var gold = Item("fixture-gold", "damage", ShopPayment.Gold, 4);
            var blood = Item("fixture-blood", "range", ShopPayment.CurrentHealth, 2);
            Fresh(gold); Open(); Check(shop.GetOffers(ShopKind.Gold).Count == 1 && shop.GetOffers(ShopKind.Blood).Count == 0, "short candidate pool and empty other shop");
            Fresh(); Open(); Check(shop.GetOffers(ShopKind.Gold).Count == 0 && shop.GetOffers(ShopKind.Blood).Count == 0, "empty configured pool remains usable"); shop.EndSession();
            Fresh(gold, blood);
            foreach (var id in buffIds)
            {
                shop.Buffs.TryGetBuff(id, out var definition, out _, out _);
                for (int i = 0; i < definition.MaximumLevel; i++) shop.Buffs.TryAddBuff(id, out _);
            }
            Open(); Check(shop.GetOffers(ShopKind.Gold).Count == 0 && shop.GetOffers(ShopKind.Blood).Count == 0, "all Buffs maxed produces empty offers without deadlock");
            var variant = Item("fixture-same-buff", "damage", ShopPayment.Gold, 1);
            Fresh(gold, variant); Open(); Check(shop.GetOffers(ShopKind.Gold).Count == 1, "same-shop deduplication uses Buff ID across distinct product IDs");
            var once = Item("fixture-once", "range", ShopPayment.Gold, 1, true);
            Fresh(once); shop.Wallet.Add(1); Open(); Buy(Offer(once)); shop.EndSession(); Open();
            Check(shop.WasBoughtOnce(once.Id) && shop.GetOffers(ShopKind.Gold).Count == 0 && Rank("range") == 1, "one-time record survives shop phases and Buff persists");
            shop.ResetForNewRun(out _); Open(); Check(shop.GetOffers(ShopKind.Gold).Count == 1 && !shop.WasBoughtOnce(once.Id), "shop new-run reset clears once-only purchase record");

            // Invalid static data must fail before any session or payment state changes.
            var invalid = Item("invalid", "damage", ShopPayment.Gold, 0);
            Fresh(invalid); Check(!shop.BeginSession(out var reason) && !string.IsNullOrEmpty(reason), "nonpositive price rejected");
            var settings = new SerializedObject(invalid); settings.FindProperty("price").intValue = 1; settings.FindProperty("weight").floatValue = float.NaN; settings.ApplyModifiedPropertiesWithoutUndo();
            Check(!shop.BeginSession(out reason), "non-finite weight rejected");
            settings.Update(); settings.FindProperty("weight").floatValue = 0; settings.ApplyModifiedPropertiesWithoutUndo(); Check(!shop.BeginSession(out reason), "zero weight rejected");
            settings.Update(); settings.FindProperty("weight").floatValue = 1; settings.FindProperty("payment").intValue = (int)ShopPayment.CurrentHealth; settings.ApplyModifiedPropertiesWithoutUndo();
            Check(!shop.BeginSession(out reason), "shop/payment conflict rejected");
            settings.Update(); settings.FindProperty("payment").intValue = 0; settings.FindProperty("buff").objectReferenceValue = null; settings.ApplyModifiedPropertiesWithoutUndo();
            Check(!shop.BeginSession(out reason), "missing Buff reference rejected");
            Fresh(gold, gold); Check(!shop.BeginSession(out reason) && reason.Contains("Duplicate"), "duplicate item ID rejected");
            Fresh(new ShopItemDefinition[] { null }); Check(!shop.BeginSession(out reason), "null item rejected");

            Fresh(gold); Open(); string before = Snapshot(); int events = 0;
            Action count = () => events++; shop.Wallet.Changed += count; shop.Health.Changed += count; shop.Buffs.Changed += count; shop.Changed += count;
            Check(!Buy(Offer(gold)) && Snapshot() == before && events == 0, "insufficient Gold leaves all business state and events untouched");
            shop.Wallet.Changed -= count; shop.Health.Changed -= count; shop.Buffs.Changed -= count; shop.Changed -= count;
            shop.Wallet.Add(4); var offerGold = Offer(gold);
            Check(Buy(offerGold) && shop.Wallet.Balance == 0 && Rank("damage") == 1 && weapon.Damage == 2 && offerGold.Sold, "Gold purchase pays exactly to zero and applies one Buff");
            before = Snapshot(); Check(!Buy(offerGold) && Snapshot() == before, "rapid duplicate click cannot deduct or increment twice");
            var hpNine = Item("hp-nine", "damage", ShopPayment.CurrentHealth, 9);
            Fresh(hpNine); Open(); Check(Buy(Offer(hpNine)) && shop.Health.CurrentHealth == 1 && !shop.Health.IsDead, "current HP purchase preserves one");
            var hpTen = Item("hp-ten", "damage", ShopPayment.CurrentHealth, 10);
            Fresh(hpTen); Open(); before = Snapshot(); Check(!Buy(Offer(hpTen)) && Snapshot() == before, "current HP floor failure is atomic");
            var maxSeven = Item("max-seven", "damage", ShopPayment.MaxHealth, 7);
            Fresh(maxSeven); Open(); Check(Buy(Offer(maxSeven)) && shop.Health.MaxHealth == 3 && shop.Health.CurrentHealth == 3 && shop.Health.SacrificedMaxHealth == 7, "max HP purchase preserves three, clamps current and records sacrifice");
            var maxEight = Item("max-eight", "damage", ShopPayment.MaxHealth, 8);
            Fresh(maxEight); Open(); before = Snapshot(); Check(!Buy(Offer(maxEight)) && Snapshot() == before, "maximum HP floor failure is atomic");
            Fresh(blood); shop.Health.TakeDamage(1); shop.Health.Heal(1); float immune = (float)Field(shop.Health, "invulnerableUntil"); Open();
            Check(Buy(Offer(blood)) && (float)Field(shop.Health, "invulnerableUntil") == immune && !shop.Health.IsDead, "life payment preserves combat immunity deadline and death state");
            int paidHealth = shop.Health.CurrentHealth; shop.Health.TakeDamage(1); Check(shop.Health.CurrentHealth == paidHealth, "preexisting immunity still blocks combat damage after purchase");
            shop.EndSession(); await Task.Delay(850); shop.Health.TakeDamage(1); Check(shop.Health.CurrentHealth == paidHealth - 1, "combat damage resumes after actual immunity time expires");
            Fresh(gold); shop.Wallet.Add(10); Open(); shop.Health.TakeDamage(100); before = Snapshot(); Check(!Buy(Offer(gold)) && Snapshot() == before, "dead player purchase rejected without mutation");
            Fresh(gold); shop.Wallet.Add(4); Open(); Check(shop.CanPurchase(shop.SessionId, Offer(gold).Id, out _), "Gold preview valid before resource change");
            shop.Wallet.TrySpend(4); before = Snapshot(); Check(!Buy(Offer(gold)) && Snapshot() == before, "final check rejects resource change since preview");
            var gs = Item("gold-scatter", "scatter", ShopPayment.Gold, 1);
            var bs = Item("blood-scatter", "scatter", ShopPayment.CurrentHealth, 1);
            Fresh(gs, bs); shop.Wallet.Add(2); Open(); Check(Buy(Offer(gs)) && !shop.CanPurchase(shop.SessionId, Offer(bs).Id, out _), "buying cap-one Buff immediately invalidates other shop offer");
            Fresh(gs); shop.Wallet.Add(2); Open(); shop.CanPurchase(shop.SessionId, Offer(gs).Id, out _); shop.Buffs.TryAddBuff("scatter", out _);
            before = Snapshot(); Check(!Buy(Offer(gs)) && Snapshot() == before, "final check rejects Buff cap changed since preview");

            // Every observer must see payment, Buff, weapon and sold state already committed.
            var atomic = Item("atomic", "damage", ShopPayment.Gold, 3, true);
            Fresh(atomic, blood); shop.Wallet.Add(5); Open(); var target = Offer(atomic); var other = Offer(blood);
            bool coherent = true, reentryRejected = true, mutationRejected = true; int observed = 0;
            Action observe = () =>
            {
                observed++; coherent &= shop.Wallet.Balance == 2 && Rank("damage") == 1 && weapon.Damage == 2 && target.Sold && shop.WasBoughtOnce(atomic.Id);
                reentryRejected &= !shop.TryPurchase(shop.SessionId, other.Id, out _);
                mutationRejected &= !shop.Wallet.Add(1) && !shop.Buffs.TryAddBuff("range", out _);
            };
            shop.Wallet.Changed += observe; shop.Buffs.Changed += observe; shop.Changed += observe;
            bool success = Buy(target);
            shop.Wallet.Changed -= observe; shop.Buffs.Changed -= observe; shop.Changed -= observe;
            Check(success && coherent && observed == 3, "all resource, Buff and shop observers read complete committed transaction");
            Check(reentryRejected && mutationRejected && Rank("range") == 0, "cross-shop reentry and direct participant mutation blocked throughout notifications");
            Check(Buy(other), "lock released after notifications for next shop purchase");

            foreach (var payment in new[] { ShopPayment.CurrentHealth, ShopPayment.MaxHealth })
            {
                var healthItem = Item("coherent-" + payment, "damage", payment, 2, true);
                Fresh(healthItem); Open(); var healthOffer = Offer(healthItem);
                bool healthCoherent = true; int healthObserved = 0;
                Action healthObserver = () =>
                {
                    healthObserved++;
                    healthCoherent &= shop.Health.CurrentHealth == 8 && shop.Health.MaxHealth == (payment == ShopPayment.MaxHealth ? 8 : 10) &&
                        shop.Health.SacrificedMaxHealth == (payment == ShopPayment.MaxHealth ? 2 : 0) && Rank("damage") == 1 &&
                        weapon.Damage == 2 && healthOffer.Sold && shop.WasBoughtOnce(healthItem.Id);
                };
                shop.Health.Changed += healthObserver; shop.Buffs.Changed += healthObserver; shop.Changed += healthObserver;
                success = Buy(healthOffer);
                shop.Health.Changed -= healthObserver; shop.Buffs.Changed -= healthObserver; shop.Changed -= healthObserver;
                Check(success && healthCoherent && healthObserved == 3, "all observers see complete " + payment + " purchase including sacrifice and weapon");
            }

            foreach (ShopPayment payment in Enum.GetValues(typeof(ShopPayment)))
            foreach (string phase in new[] { "AfterPayment", "AfterBuff", "AfterState" })
            {
                var rollback = Item("rollback-" + payment + phase, "rapid-fire", payment, 2, true);
                Fresh(rollback); shop.Wallet.Add(10); shop.Health.TakeDamage(1); shop.Health.Heal(1); Open();
                typeof(PlayerAutoWeapon).GetField("nextAttackTime", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(weapon, Time.time + 100);
                before = Snapshot(); events = 0; shop.Wallet.Changed += count; shop.Health.Changed += count; shop.Buffs.Changed += count; shop.Changed += count;
                Probe(at => { if (at == phase) throw new InvalidOperationException("ExpectedCommitFailure " + phase); });
                bool failed = !Buy(Offer(rollback)); Probe(null);
                shop.Wallet.Changed -= count; shop.Health.Changed -= count; shop.Buffs.Changed -= count; shop.Changed -= count;
                Check(failed && Snapshot() == before && events == 0, "exact rollback " + payment + " " + phase + " includes HP sacrifice, immunity, cooldown and once/sold state");
                Check(Buy(Offer(rollback)), "purchase works after rollback " + payment + " " + phase);
            }

            Fresh(atomic, blood); shop.Wallet.Add(5); Open(); target = Offer(atomic); other = Offer(blood);
            int goldNotified = 0, buffNotified = 0, shopNotified = 0;
            Action throwing = () => throw new InvalidOperationException("ExpectedNotificationFailure");
            Action goldNext = () => goldNotified++; Action buffNext = () => buffNotified++; Action shopNext = () => shopNotified++;
            shop.Wallet.Changed += throwing; shop.Wallet.Changed += goldNext; shop.Buffs.Changed += throwing; shop.Buffs.Changed += buffNext; shop.Changed += throwing; shop.Changed += shopNext;
            success = Buy(target);
            shop.Wallet.Changed -= throwing; shop.Wallet.Changed -= goldNext; shop.Buffs.Changed -= throwing; shop.Buffs.Changed -= buffNext; shop.Changed -= throwing; shop.Changed -= shopNext;
            Check(success && target.Sold && shop.Wallet.Balance == 2 && Rank("damage") == 1 && expectedWarnings == 3 && goldNotified == 1 && buffNotified == 1 && shopNotified == 1, "three injected observer exceptions logged and isolated; committed purchase remains successful and all later notifications run");
            Check(Buy(other), "purchase works after notification exceptions");

            Fresh(gold, blood); shop.Wallet.Add(6); Open();
            ExecuteEvents.Execute(GameObject.Find("ShopCard0"), new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left }, ExecuteEvents.pointerClickHandler);
            ExecuteEvents.Execute(GameObject.Find("ShopCard3"), new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left }, ExecuteEvents.pointerClickHandler);
            Check(shop.GetOffers(ShopKind.Gold)[0].Sold && shop.GetOffers(ShopKind.Blood)[0].Sold && shop.Wallet.Balance == 2 && shop.Health.CurrentHealth == 8 && Rank("damage") == 1 && Rank("range") == 1, "EventSystem buys Gold and current-HP products in one shop phase");
            Check(GameObject.Find("GoldText").GetComponent<Text>().text == "Gold 2" && GameObject.Find("HealthText").GetComponent<Text>().text == "HP 8 / 10" && GameObject.Find("ShopItemLabel0").GetComponent<Text>().text.Contains("Sold"), "UI prices, ranks, sold state and both HUDs synchronize");
            ExecuteEvents.Execute(GameObject.Find("ShopContinue"), new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left }, ExecuteEvents.pointerClickHandler);
            Check(!shop.IsOpen && !GameObject.Find("ProgressionCanvas").transform.Find("DualShopPanel").gameObject.activeSelf, "continue UI event ends session and closes panel");

            Fresh(gold); movement.enabled = false; weapon.enabled = true; spawner.enabled = false; Time.timeScale = 0.4f;
            Open(); Check(Time.timeScale == 0 && !movement.enabled && !weapon.enabled && !spawner.enabled, "opening freezes time and all battle participants");
            shop.EndSession(); Check(Time.timeScale == 0.4f && !movement.enabled && weapon.enabled && !spawner.enabled, "closing restores original disabled components and nondefault timescale");
            Open(); shop.enabled = false; Check(!shop.IsOpen && Time.timeScale == 0.4f && weapon.enabled, "ShopManager disable releases session pause"); shop.enabled = true;
            Open(); var ui = Object.FindAnyObjectByType<ShopUI>(); ui.enabled = false;
            Check(!shop.IsOpen && Time.timeScale == 0.4f, "ShopUI disable ends session instead of leaving invisible pause"); ui.enabled = true;
            Fresh(atomic); shop.Wallet.Add(5); Open();
            Action disableDuringNotify = () => shop.enabled = false; shop.Wallet.Changed += disableDuringNotify;
            success = Buy(Offer(atomic)); shop.Wallet.Changed -= disableDuringNotify;
            Check(success && !shop.IsOpen && Time.timeScale == 1, "disable during purchase notification defers close until complete and releases pause"); shop.enabled = true;

            // Purchased damage rank two yields a real three-damage shot against a generated normal enemy.
            var chainItem = Item("chain-damage", "damage", ShopPayment.Gold, 1);
            Fresh(chainItem); shop.Wallet.Add(2); Open(); Buy(Offer(chainItem)); shop.EndSession(); Open(); Buy(Offer(chainItem)); shop.EndSession();
            Check(Rank("damage") == 2 && weapon.Damage == 3 && shop.Wallet.Balance == 0, "two shop-phase purchases produce damage three");
            var spawnerSettings = new SerializedObject(spawner); float normal = spawnerSettings.FindProperty("normalWeight").floatValue; float fast = spawnerSettings.FindProperty("fastWeight").floatValue;
            spawnerSettings.FindProperty("normalWeight").floatValue = 1; spawnerSettings.FindProperty("fastWeight").floatValue = 0; spawnerSettings.ApplyModifiedPropertiesWithoutUndo();
            if (!spawner.TrySpawn()) throw new Exception("Expected legal chain enemy spawn.");
            var enemy = spawner.transform.GetChild(spawner.transform.childCount - 1).GetComponent<EnemyHealth>();
            enemy.GetComponent<Rigidbody2D>().position = new Vector2(2, 0); body.position = Vector2.zero;
            var chase = new SerializedObject(enemy.GetComponent<EnemyChase>()); chase.FindProperty("moveSpeed").floatValue = 0; chase.ApplyModifiedPropertiesWithoutUndo(); Physics2D.SyncTransforms();
            weapon.enabled = true; await Task.Delay(1000); weapon.enabled = false;
            Check(enemy == null && shop.Wallet.Balance == 2 && GameObject.Find("GoldText").GetComponent<Text>().text == "Gold 2", "PHYSICS purchase -> close shop -> auto shot -> upgraded Trigger kill -> reward and Gold HUD");
            spawnerSettings.Update(); spawnerSettings.FindProperty("normalWeight").floatValue = normal; spawnerSettings.FindProperty("fastWeight").floatValue = fast; spawnerSettings.ApplyModifiedPropertiesWithoutUndo();
        }
        catch (Exception exception) { results.Add("FAIL exception " + exception); }
        finally
        {
            Probe(null); shop.enabled = true; shop.EndSession(); Catalog(originalCatalog.ToArray()); shop.ResetForNewRun(out _);
            ClearCombat(); shop.Wallet.ResetForNewRun(); shop.Health.ResetForNewRun(); shop.Buffs.ResetForNewRun(out _);
            foreach (var fixture in fixtures) Object.DestroyImmediate(fixture);
            body.position = position; body.linearVelocity = Vector2.zero;
            movement.enabled = oldMovement; weapon.enabled = oldWeapon; spawner.enabled = oldSpawner;
            Time.timeScale = oldScale; Application.runInBackground = background; Application.logMessageReceived -= log;
            Result = string.Join("\n", results);
            System.IO.File.WriteAllText(reportPath, Result);
            System.IO.File.WriteAllText(warningPath, "Expected isolated Shop observer warnings: " + expectedWarnings);
        }
    }
}
