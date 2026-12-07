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

public static class Task005ERefreshVerification
{
    public static string Result = "Not run";
    private static readonly List<string> results = new List<string>();
    private static readonly List<ShopItemDefinition> fixtures = new List<ShopItemDefinition>();
    private static readonly string[] buffIds = { "rapid-fire", "scatter", "penetration", "damage", "range" };
    private static ShopManager shop;
    private static PlayerAutoWeapon weapon;
    private static PlayerMovement movement;
    private static EnemySpawner spawner;
    private static void Check(bool ok, string name) => results.Add((ok ? "PASS " : "FAIL ") + name);
    private static object Field(object target, string name) => target.GetType().GetField(name, BindingFlags.NonPublic | BindingFlags.Instance).GetValue(target);
    private static void Probe(Action<string> action) => typeof(ShopManager).GetField("refreshProbe", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(shop, action);
    private static int Count(ShopKind kind) { shop.TryGetRefreshState(kind, out int count, out _, out _); return count; }
    private static int Version(ShopKind kind) { shop.TryGetRefreshState(kind, out _, out int version, out _); return version; }
    private static int Cost(ShopKind kind) { if (!shop.TryGetNextRefreshCost(kind, out int cost, out string reason)) throw new Exception(reason); return cost; }
    private static ShopRefreshQuote Quote(ShopKind kind)
    {
        if (!shop.TryPreviewRefresh(shop.SessionId, kind, out var quote, out string reason)) throw new Exception(reason);
        return quote;
    }
    private static bool Refresh(ShopRefreshQuote quote) => shop.TryRefresh(quote.SessionId, quote.Kind, quote.Version, out _);
    private static bool Refresh(ShopKind kind) => Refresh(Quote(kind));
    private static int Rank(string id) { shop.Buffs.TryGetBuff(id, out _, out int level, out _); return level; }
    private static void Counters(ShopKind kind, int count, int version)
    {
        ((int[])Field(shop, "refreshCounts"))[(int)kind] = count;
        ((int[])Field(shop, "refreshVersions"))[(int)kind] = version;
    }
    private static ShopItemDefinition Item(string id, string buff, ShopPayment payment = ShopPayment.Gold, bool once = false)
    {
        var item = ScriptableObject.CreateInstance<ShopItemDefinition>(); fixtures.Add(item);
        var so = new SerializedObject(item); so.FindProperty("id").stringValue = id;
        so.FindProperty("buff").objectReferenceValue = AssetDatabase.LoadAssetAtPath<BuffDefinition>("Assets/Data/Buffs/" + buff + ".asset");
        so.FindProperty("shop").enumValueIndex = payment == ShopPayment.Gold ? 0 : 1;
        so.FindProperty("payment").enumValueIndex = (int)payment; so.FindProperty("price").intValue = 1;
        so.FindProperty("oncePerRun").boolValue = once; so.ApplyModifiedPropertiesWithoutUndo(); return item;
    }
    private static void Catalog(ShopItemDefinition[] items)
    {
        var so = new SerializedObject(shop); var array = so.FindProperty("items"); array.arraySize = items.Length;
        for (int i = 0; i < items.Length; i++) array.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
        so.ApplyModifiedPropertiesWithoutUndo();
    }
    private static void ClearCombat()
    {
        foreach (var reward in Object.FindObjectsByType<EnemyKillReward>()) reward.SuppressReward();
        foreach (var enemy in Object.FindObjectsByType<EnemyHealth>()) Object.DestroyImmediate(enemy.gameObject);
        foreach (var projectile in Object.FindObjectsByType<Projectile>()) Object.DestroyImmediate(projectile.gameObject);
    }
    private static void Fresh(params ShopItemDefinition[] items)
    {
        Probe(null); shop.enabled = true; shop.EndSession(); shop.ResetForNewRun(out _);
        ClearCombat(); movement.enabled = false; weapon.enabled = false; spawner.enabled = false; Time.timeScale = 1;
        shop.Wallet.ResetForNewRun(); shop.Health.ResetForNewRun(); shop.Buffs.ResetForNewRun(out _); Catalog(items);
    }
    private static void Open() { if (!shop.BeginSession(out string reason)) throw new Exception(reason); }
    private static string Offers(ShopKind kind)
    {
        string value = "";
        foreach (var offer in shop.GetOffers(kind)) value += offer.Id + ":" + offer.ItemId + ":" + offer.Sold + ":" + shop.WasBoughtOnce(offer.ItemId) + ";";
        return value;
    }
    private static string Snapshot()
    {
        string value = shop.SessionId + "/" + shop.Wallet.Balance + "/" + shop.Health.CurrentHealth + "/" + shop.Health.MaxHealth + "/" +
            shop.Health.SacrificedMaxHealth + "/" + shop.Health.IsDead + "/" + Field(shop.Health, "invulnerableUntil") + "/" +
            JsonUtility.ToJson(weapon.EffectiveStats) + "/" + Field(weapon, "nextAttackTime");
        foreach (var id in buffIds) value += "/" + Rank(id);
        foreach (ShopKind kind in Enum.GetValues(typeof(ShopKind))) value += "/" + Count(kind) + "/" + Version(kind) + "/" + Offers(kind);
        return value;
    }
    private static ShopOffer Offer(ShopItemDefinition item)
    {
        foreach (var offer in shop.GetOffers(item.Shop)) if (offer.Item == item) return offer;
        throw new Exception("Offer missing: " + item.Id);
    }
    private static bool Buy(ShopOffer offer) => shop.TryPurchase(shop.SessionId, offer.Id, out _);
    private static void Click(string name, bool down = true)
    {
        var go = GameObject.Find(name); var data = new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left };
        if (down) ExecuteEvents.Execute(go, data, ExecuteEvents.pointerDownHandler);
        ExecuteEvents.Execute(go, data, ExecuteEvents.pointerUpHandler);
        ExecuteEvents.Execute(go, data, ExecuteEvents.pointerClickHandler);
    }

    public static async void Run(string reportPath = "Reports/Task005E_RefreshResults.txt", string warningPath = "Reports/Task005E_ExpectedNotifications.txt")
    {
        if (!Application.isPlaying || Result == "Running") return;
        Result = "Running"; results.Clear(); fixtures.Clear();
        shop = Object.FindAnyObjectByType<ShopManager>(); weapon = shop.Health.GetComponent<PlayerAutoWeapon>();
        movement = shop.Health.GetComponent<PlayerMovement>(); spawner = Object.FindAnyObjectByType<EnemySpawner>();
        var original = new List<ShopItemDefinition>(); var ss = new SerializedObject(shop); var array = ss.FindProperty("items");
        for (int i = 0; i < array.arraySize; i++) original.Add((ShopItemDefinition)array.GetArrayElementAtIndex(i).objectReferenceValue);
        bool oldMovement = movement.enabled, oldWeapon = weapon.enabled, oldSpawner = spawner.enabled;
        bool background = Application.runInBackground; float scale = Time.timeScale;
        var body = shop.Health.GetComponent<Rigidbody2D>(); var position = body.position;
        var spawnerSettings = new SerializedObject(spawner); float normal = spawnerSettings.FindProperty("normalWeight").floatValue, fast = spawnerSettings.FindProperty("fastWeight").floatValue;
        Application.runInBackground = true;
        int expectedWarnings = 0;
        Application.LogCallback logger = (message, stack, type) => { if (type == LogType.Warning && message.Contains("ExpectedRefreshNotification")) expectedWarnings++; };
        Application.logMessageReceived += logger;
        try
        {
            var gold = Item("refresh-gold", "damage");
            var blood = Item("refresh-blood", "damage", ShopPayment.CurrentHealth);
            Fresh(original.ToArray()); shop.Health.TrySpendCurrentHealth(9); Open();
            Check(Count(ShopKind.Gold) == 0 && Count(ShopKind.Blood) == 0 && Cost(ShopKind.Gold) == 0 && Cost(ShopKind.Blood) == 0, "both new-session refreshes start free and independent");
            string before = Snapshot(); var random = UnityEngine.Random.state;
            for (int i = 0; i < 20; i++) { Quote(ShopKind.Gold); Quote(ShopKind.Blood); }
            Check(Snapshot() == before && random.Equals(UnityEngine.Random.state), "preview is read-only and consumes no randomness");
            int goldEvents = 0, healthEvents = 0, buffEvents = 0, shopEvents = 0;
            Action ge = () => goldEvents++; Action he = () => healthEvents++; Action be = () => buffEvents++; Action se = () => shopEvents++;
            shop.Wallet.Changed += ge; shop.Health.Changed += he; shop.Buffs.Changed += be; shop.Changed += se;
            var firstGold = Quote(ShopKind.Gold); var firstBlood = Quote(ShopKind.Blood); string oldBlood = Offers(ShopKind.Blood); string oldGold = Offers(ShopKind.Gold); string session = shop.SessionId;
            Check(Refresh(firstGold) && shop.Wallet.Balance == 0 && shop.Health.CurrentHealth == 1 && shop.SessionId == session && Offers(ShopKind.Gold) != oldGold && Offers(ShopKind.Blood) == oldBlood, "zero-Gold free refresh replaces only Gold offers and retains session");
            Check(goldEvents == 0 && healthEvents == 0 && buffEvents == 0 && shopEvents == 1, "free branch publishes only shop state change");
            Check(Refresh(firstBlood) && shop.Health.CurrentHealth == 1 && Count(ShopKind.Blood) == 1 && Count(ShopKind.Gold) == 1, "Blood free request remains valid after other-shop refresh at one HP");
            before = Snapshot(); Check(!shop.TryRefresh(firstGold.SessionId, firstGold.Kind, firstGold.Version, out var reason) && reason.Contains("stale") && Snapshot() == before, "same old refresh request cannot execute at a new price");
            shop.Wallet.Changed -= ge; shop.Health.Changed -= he; shop.Buffs.Changed -= be; shop.Changed -= se;

            Fresh(gold, blood); shop.Wallet.Add(30); Open(); Refresh(ShopKind.Gold); Refresh(ShopKind.Blood);
            for (int n = 1; n <= 3; n++)
            {
                int balance = shop.Wallet.Balance, hp = shop.Health.CurrentHealth; oldBlood = Offers(ShopKind.Blood); int bloodVersion = Version(ShopKind.Blood);
                var quote = Quote(ShopKind.Gold);
                Check(quote.Cost == 5 * n && Refresh(quote) && shop.Wallet.Balance == balance - 5 * n && Count(ShopKind.Gold) == n + 1 && Offers(ShopKind.Blood) == oldBlood && Version(ShopKind.Blood) == bloodVersion, "actual Gold fee " + 5 * n + " and Blood state preserved");
                oldGold = Offers(ShopKind.Gold); int goldVersion = Version(ShopKind.Gold);
                quote = Quote(ShopKind.Blood);
                Check(quote.Cost == 1 && Refresh(quote) && shop.Health.CurrentHealth == hp - 1 && Count(ShopKind.Blood) == n + 1 && Offers(ShopKind.Gold) == oldGold && Version(ShopKind.Gold) == goldVersion, "actual Blood fee one for paid refresh " + n + " and Gold state preserved");
            }
            Check(shop.Wallet.Balance == 0 && Cost(ShopKind.Gold) == 20 && Cost(ShopKind.Blood) == 1, "Gold 5+10+15 pays exactly to zero with independent next fees");
            before = Snapshot(); Check(!shop.TryRefresh(shop.SessionId, ShopKind.Gold, Version(ShopKind.Gold), out _) && Snapshot() == before, "insufficient Gold does not advance count or replace offers");
            Fresh(gold, blood); Open(); Refresh(ShopKind.Blood); shop.Health.TrySpendCurrentHealth(8);
            Check(Refresh(ShopKind.Blood) && shop.Health.CurrentHealth == 1, "paid Blood refresh can leave exactly one HP");
            before = Snapshot(); Check(!shop.TryRefresh(shop.SessionId, ShopKind.Blood, Version(ShopKind.Blood), out _) && Snapshot() == before, "one-HP paid refresh rejected atomically");
            Fresh(gold, blood); shop.Health.TryReduceMaxHealth(2); shop.Health.TakeDamage(1); shop.Health.Heal(1); float immunity = (float)Field(shop.Health, "invulnerableUntil");
            Open(); Refresh(ShopKind.Blood); Refresh(ShopKind.Blood);
            Check(shop.Health.CurrentHealth == 7 && shop.Health.MaxHealth == 8 && shop.Health.SacrificedMaxHealth == 2 && !shop.Health.IsDead && (float)Field(shop.Health, "invulnerableUntil") == immunity, "Blood refresh preserves max HP, sacrifice, death and combat immunity");
            before = Snapshot(); shop.SetVisible(false); Open(); Check(Snapshot() == before && Time.timeScale == 0, "hide/show and repeated Begin preserve counts, quote and pause");
            session = shop.SessionId; int hpBefore = shop.Health.CurrentHealth; shop.EndSession(); Open();
            Check(shop.SessionId != session && Count(ShopKind.Gold) == 0 && Count(ShopKind.Blood) == 0 && Cost(ShopKind.Gold) == 0 && Cost(ShopKind.Blood) == 0 && shop.Health.CurrentHealth == hpBefore && shop.Health.SacrificedMaxHealth == 2, "new shop phase resets free opportunities and preserves run health");
            shop.ResetForNewRun(out _); Check(!shop.IsOpen && shop.SessionId == null && Count(ShopKind.Gold) == 0 && Version(ShopKind.Blood) == 0, "shop new-run reset clears refresh state and session");
            Check(!shop.TryPreviewRefresh("closed", ShopKind.Gold, out _, out _) && !shop.TryRefresh("closed", ShopKind.Gold, 0, out _), "closed-session preview and refresh rejected");

            Fresh(gold, blood); Open();
            Check(!shop.TryPreviewRefresh(shop.SessionId, (ShopKind)99, out _, out _) && !shop.TryRefresh(shop.SessionId, (ShopKind)99, 0, out _) && !shop.TryGetRefreshState((ShopKind)99, out _, out _, out _), "invalid shop kind rejected safely");
            Check(!shop.TryPreviewRefresh("stale", ShopKind.Gold, out _, out _) && !shop.TryRefresh("stale", ShopKind.Gold, 0, out _), "stale session rejected");
            shop.Health.TakeDamage(100); before = Snapshot(); Check(!shop.TryPreviewRefresh(shop.SessionId, ShopKind.Gold, out _, out _) && !shop.TryRefresh(shop.SessionId, ShopKind.Gold, 0, out _) && Snapshot() == before, "dead player refresh rejected without mutation");
            Fresh(gold, blood); shop.Wallet.Add(int.MaxValue); Open();
            Counters(ShopKind.Gold, int.MaxValue / 5, 17); Check(Cost(ShopKind.Gold) == 2147483645, "largest supported Gold quote uses exact integer fee");
            Counters(ShopKind.Gold, int.MaxValue / 5 + 1, 17); before = Snapshot(); Check(!shop.TryPreviewRefresh(shop.SessionId, ShopKind.Gold, out _, out _) && !shop.TryRefresh(shop.SessionId, ShopKind.Gold, 17, out _) && Snapshot() == before, "fee integer overflow explicitly rejected");
            Counters(ShopKind.Gold, 0, int.MaxValue); Check(!shop.TryRefresh(shop.SessionId, ShopKind.Gold, int.MaxValue, out _), "refresh version capacity rejected");
            Counters(ShopKind.Blood, int.MaxValue, 0); Check(!shop.TryRefresh(shop.SessionId, ShopKind.Blood, 0, out _), "Blood count capacity rejected");

            var sameBuff = Item("same-buff-variant", "damage");
            Fresh(gold, sameBuff, blood); Open(); Check(Refresh(ShopKind.Gold) && shop.GetOffers(ShopKind.Gold).Count == 1, "refresh deduplicates by Buff ID and shows fewer than three");
            var once = Item("refresh-once", "range", ShopPayment.Gold, true);
            Fresh(gold, once, blood); shop.Wallet.Add(3); Open(); Buy(Offer(once)); var bloodOffer = Offer(blood); Buy(bloodOffer);
            oldBlood = Offers(ShopKind.Blood); var acquired = weapon.EffectiveStats;
            Check(Refresh(ShopKind.Gold) && shop.GetOffers(ShopKind.Gold).Count == 1 && shop.GetOffers(ShopKind.Gold)[0].Item == gold && shop.WasBoughtOnce(once.Id) && Rank("range") == 1 && acquired.Equals(weapon.EffectiveStats) && Offers(ShopKind.Blood) == oldBlood && bloodOffer.Sold, "refresh preserves Buffs and once record while filtering purchased once item and retaining other-store sold state");
            Fresh(gold, blood); shop.Wallet.Add(3); Open(); var oldOffer = Offer(gold); Buy(oldOffer); Refresh(ShopKind.Gold); var newOffer = Offer(gold);
            Check(newOffer.Id != oldOffer.Id && newOffer.Item == oldOffer.Item && Buy(newOffer) && Rank("damage") == 2, "normal eligible product can reappear and be bought for another rank");
            var capped = Item("capped-scatter", "scatter"); Fresh(capped, blood); shop.Wallet.Add(2); Open(); Buy(Offer(capped));
            before = Snapshot(); random = UnityEngine.Random.state;
            Check(!shop.TryRefresh(shop.SessionId, ShopKind.Gold, 0, out _) && Snapshot() == before && random.Equals(UnityEngine.Random.state) && Count(ShopKind.Gold) == 0, "empty candidate refresh preserves sold offers and free opportunity");
            Fresh(); Open(); before = Snapshot(); Check(!shop.TryRefresh(shop.SessionId, ShopKind.Blood, 0, out _) && Snapshot() == before, "empty configured pool rejects refresh without consuming state");
            Fresh(gold, blood); shop.Wallet.Add(10); Open(); oldOffer = Offer(gold); bloodOffer = Offer(blood); Refresh(ShopKind.Gold);
            Check(!shop.TryPurchase(shop.SessionId, oldOffer.Id, out _) && Buy(bloodOffer), "replaced product request rejected while unrefreshed other-store offer remains purchasable");
            Fresh(gold, blood); shop.Wallet.Add(5); Open(); Refresh(ShopKind.Gold); var paid = Quote(ShopKind.Gold); shop.Wallet.TrySpend(5); before = Snapshot();
            Check(!Refresh(paid) && Snapshot() == before, "resources changed after quote are checked at execution");

            // Free, Gold and current-HP branches publish complete state without touching Buffs.
            for (int mode = 0; mode < 3; mode++)
            {
                Fresh(gold, blood); shop.Wallet.Add(20); Open(); var kind = mode == 2 ? ShopKind.Blood : ShopKind.Gold;
                if (mode > 0) Refresh(kind);
                var q = Quote(kind); var otherKind = kind == ShopKind.Gold ? ShopKind.Blood : ShopKind.Gold;
                string otherState = Offers(otherKind), targetState = Offers(kind); int balance = shop.Wallet.Balance, hp = shop.Health.CurrentHealth;
                bool coherent = true, protectedState = true; int seen = 0, buffChanges = 0;
                Action observer = () =>
                {
                    seen++;
                    coherent &= Count(kind) == q.SuccessfulRefreshes + 1 && Version(kind) == q.Version + 1 && Cost(kind) == (kind == ShopKind.Gold ? 5 * (q.SuccessfulRefreshes + 1) : 1) &&
                        Offers(kind) != targetState && Offers(otherKind) == otherState && shop.Wallet.Balance == balance - (kind == ShopKind.Gold ? q.Cost : 0) && shop.Health.CurrentHealth == hp - (kind == ShopKind.Blood ? q.Cost : 0);
                    protectedState &= !shop.TryPurchase(shop.SessionId, shop.GetOffers(otherKind)[0].Id, out _) &&
                        !shop.TryRefresh(shop.SessionId, otherKind, Version(otherKind), out _) && !shop.Wallet.Add(1) && !shop.Health.TrySpendCurrentHealth(1) &&
                        !shop.Buffs.TryAddBuff("range", out _) && !shop.ResetForNewRun(out _) && !shop.TryPreviewRefresh(shop.SessionId, kind, out _, out _);
                };
                Action buffChanged = () => buffChanges++;
                shop.Changed += observer; shop.Wallet.Changed += observer; shop.Health.Changed += observer; shop.Buffs.Changed += buffChanged;
                bool success = Refresh(q);
                shop.Changed -= observer; shop.Wallet.Changed -= observer; shop.Health.Changed -= observer; shop.Buffs.Changed -= buffChanged;
                Check(success && coherent && seen == (q.Cost == 0 ? 1 : 2) && buffChanges == 0, "complete notification state and correct event channels for refresh mode " + mode);
                Check(protectedState, "purchase, cross-refresh, direct mutation, preview and reset reentry blocked for refresh mode " + mode);
            }
            Fresh(gold, blood); shop.Wallet.Add(2); Open(); bool blocked = true;
            Action purchaseObserver = () => blocked &= !shop.TryRefresh(shop.SessionId, ShopKind.Blood, 0, out _);
            shop.Wallet.Changed += purchaseObserver; shop.Buffs.Changed += purchaseObserver; shop.Changed += purchaseObserver;
            bool bought = Buy(Offer(gold)); shop.Wallet.Changed -= purchaseObserver; shop.Buffs.Changed -= purchaseObserver; shop.Changed -= purchaseObserver;
            Check(bought && blocked && Count(ShopKind.Blood) == 0, "purchase notifications cannot reenter refresh");

            for (int mode = 0; mode < 3; mode++)
            foreach (string phase in new[] { "AfterPayment", "AfterOffers", "AfterCounters" })
            {
                Fresh(gold, blood); shop.Wallet.Add(20); shop.Health.TryReduceMaxHealth(2); shop.Health.TakeDamage(1); shop.Health.Heal(1); Open();
                var kind = mode == 2 ? ShopKind.Blood : ShopKind.Gold; if (mode > 0) Refresh(kind);
                var q = Quote(kind); before = Snapshot(); random = UnityEngine.Random.state; int events = 0; Action changed = () => events++;
                shop.Wallet.Changed += changed; shop.Health.Changed += changed; shop.Buffs.Changed += changed; shop.Changed += changed;
                Probe(at => { if (at == phase) throw new InvalidOperationException("ExpectedRefreshCommitFailure " + phase); });
                bool failed = !Refresh(q); Probe(null);
                shop.Wallet.Changed -= changed; shop.Health.Changed -= changed; shop.Buffs.Changed -= changed; shop.Changed -= changed;
                Check(failed && Snapshot() == before && random.Equals(UnityEngine.Random.state) && events == 0, "exact refresh rollback mode " + mode + " " + phase + " preserves offers, fees, free opportunity, resources, Buffs and cooldown");
                Check(Refresh(q), "same quote remains usable after rollback mode " + mode + " " + phase);
            }
            foreach (var phase in new[] { "BeforeGeneration", "AfterGeneration" })
            {
                Fresh(gold, blood); Open(); var q = Quote(ShopKind.Gold); before = Snapshot(); random = UnityEngine.Random.state;
                Probe(at => { if (at == phase) throw new InvalidOperationException("ExpectedGenerationFailure"); });
                bool failed = !Refresh(q); Probe(null);
                Check(failed && Snapshot() == before && random.Equals(UnityEngine.Random.state) && Refresh(q), "generation failure restores state and free chance at " + phase);
            }

            for (int mode = 0; mode < 3; mode++)
            {
                Fresh(gold, blood); shop.Wallet.Add(20); Open(); var kind = mode == 2 ? ShopKind.Blood : ShopKind.Gold; if (mode > 0) Refresh(kind);
                var q = Quote(kind); int shopNotices = 0, resourceNotices = 0;
                Action throwing = () => throw new InvalidOperationException("ExpectedRefreshNotification");
                Action nextShop = () => shopNotices++; Action nextResource = () => resourceNotices++;
                shop.Changed += throwing; shop.Changed += nextShop;
                if (mode == 1) { shop.Wallet.Changed += throwing; shop.Wallet.Changed += nextResource; }
                if (mode == 2) { shop.Health.Changed += throwing; shop.Health.Changed += nextResource; }
                bool success = Refresh(q);
                shop.Changed -= throwing; shop.Changed -= nextShop;
                if (mode == 1) { shop.Wallet.Changed -= throwing; shop.Wallet.Changed -= nextResource; }
                if (mode == 2) { shop.Health.Changed -= throwing; shop.Health.Changed -= nextResource; }
                Check(success && Count(kind) == q.SuccessfulRefreshes + 1 && shopNotices == 1 && resourceNotices == (mode == 0 ? 0 : 1), "observer exception isolation retains refresh success and subsequent notices mode " + mode);
                Check(Buy(Offer(gold)), "purchase still works after refresh notification failure mode " + mode);
            }
            Check(expectedWarnings == 5, "all five injected refresh observer warnings recorded");
            Fresh(gold, blood); movement.enabled = false; weapon.enabled = true; spawner.enabled = false; Time.timeScale = 0.4f; Open();
            Action close = () => { if (shop.IsOpen) shop.EndSession(); }; shop.Changed += close; var closingQuote = Quote(ShopKind.Gold); bool closed = Refresh(closingQuote); shop.Changed -= close;
            Check(closed && !shop.IsOpen && Time.timeScale == 0.4f && !movement.enabled && weapon.enabled && !spawner.enabled, "close during refresh notification defers until commit and restores original pause snapshot");
            Fresh(gold, blood); Open(); Action disable = () => shop.enabled = false; shop.Changed += disable; closingQuote = Quote(ShopKind.Blood); closed = Refresh(closingQuote); shop.Changed -= disable; shop.enabled = true;
            Check(closed && !shop.IsOpen && Time.timeScale == 1, "disable during refresh notification completes then releases pause");

            Fresh(gold, blood); shop.Wallet.Add(100); Open();
            var pointer = new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left };
            ExecuteEvents.Execute(GameObject.Find("ShopCard0"), pointer, ExecuteEvents.pointerDownHandler);
            Refresh(ShopKind.Gold); await Task.Delay(80); before = Snapshot(); Click("ShopCard0", false);
            Check(Snapshot() == before && Rank("damage") == 0 && !Offer(gold).Sold, "old card pointer-down then refresh then pointer-up/click cannot buy replacement");
            shop.EndSession(); Open();
            ExecuteEvents.Execute(GameObject.Find("GoldRefresh"), pointer, ExecuteEvents.pointerDownHandler);
            Refresh(ShopKind.Gold); await Task.Delay(80); before = Snapshot(); Click("GoldRefresh", false);
            Check(Snapshot() == before && Count(ShopKind.Gold) == 1, "old refresh press cannot replay against new price/version");
            Click("GoldRefresh"); Check(Count(ShopKind.Gold) == 2 && shop.Wallet.Balance == 95 && GameObject.Find("RefreshLabel0").GetComponent<Text>().text.Contains("10"), "new Gold refresh UI press pays five and shows next fee ten");
            Click("BloodRefresh"); Click("BloodRefresh");
            Check(Count(ShopKind.Blood) == 2 && shop.Health.CurrentHealth == 9 && Count(ShopKind.Gold) == 2 && GameObject.Find("HealthText").GetComponent<Text>().text == "HP 9 / 10" && GameObject.Find("GoldText").GetComponent<Text>().text == "Gold 95", "Blood UI independently performs free then one-HP refresh and syncs HUD");
            Check(Time.timeScale == 0 && !movement.enabled && !weapon.enabled && !spawner.enabled, "hide/show and refresh maintain existing battle pause");

            Fresh(gold, blood); shop.Wallet.Add(1); Open(); Refresh(ShopKind.Gold); Buy(Offer(gold)); shop.EndSession();
            Check(weapon.Damage == 2 && shop.Wallet.Balance == 0, "refreshed replacement purchase applies Buff before leaving shop");
            var settings = new SerializedObject(spawner); settings.FindProperty("normalWeight").floatValue = 1; settings.FindProperty("fastWeight").floatValue = 0; settings.ApplyModifiedPropertiesWithoutUndo();
            if (!spawner.TrySpawn()) throw new Exception("Expected legal physical-chain target.");
            var enemy = spawner.transform.GetChild(spawner.transform.childCount - 1).GetComponent<EnemyHealth>(); enemy.GetComponent<Rigidbody2D>().position = new Vector2(2, 0); body.position = Vector2.zero;
            var chase = new SerializedObject(enemy.GetComponent<EnemyChase>()); chase.FindProperty("moveSpeed").floatValue = 0; chase.ApplyModifiedPropertiesWithoutUndo(); Physics2D.SyncTransforms();
            weapon.enabled = true; await Task.Delay(1700); weapon.enabled = false;
            Check(enemy == null && shop.Wallet.Balance == 2 && GameObject.Find("GoldText").GetComponent<Text>().text == "Gold 2", "PHYSICS refresh -> replacement purchase -> end shop -> automatic shots -> upgraded Trigger kill -> reward");
        }
        catch (Exception exception) { results.Add("FAIL exception " + exception); }
        finally
        {
            Probe(null); shop.enabled = true; shop.EndSession(); Catalog(original.ToArray()); shop.ResetForNewRun(out _);
            ClearCombat(); shop.Wallet.ResetForNewRun(); shop.Health.ResetForNewRun(); shop.Buffs.ResetForNewRun(out _);
            foreach (var fixture in fixtures) Object.DestroyImmediate(fixture);
            spawnerSettings.Update(); spawnerSettings.FindProperty("normalWeight").floatValue = normal; spawnerSettings.FindProperty("fastWeight").floatValue = fast; spawnerSettings.ApplyModifiedPropertiesWithoutUndo();
            body.position = position; body.linearVelocity = Vector2.zero; movement.enabled = oldMovement; weapon.enabled = oldWeapon; spawner.enabled = oldSpawner;
            Time.timeScale = scale; Application.runInBackground = background; Application.logMessageReceived -= logger;
            Result = string.Join("\n", results); System.IO.File.WriteAllText(reportPath, Result);
            System.IO.File.WriteAllText(warningPath, "Expected isolated refresh observer warnings: " + expectedWarnings);
        }
    }
}
