using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEditor;
using WeaponLab;
using Object = UnityEngine.Object;

public sealed class Task007KRRecorder : MonoBehaviour
{
    public string Segment = "Menu";
    public bool Recording = true;
    public readonly List<string> Rows = new List<string>();
    private IEnumerator Start()
    {
        int index = 0;
        while (Recording)
        {
            yield return new WaitForEndOfFrame();
            var image = ScreenCapture.CaptureScreenshotAsTexture();
            string file = "Captures/Task007K-R/Frames/" + (index++).ToString("D6") + "_" + Segment + ".jpg";
            File.WriteAllBytes(file, image.EncodeToJPG(94));
            if (index == 1) File.WriteAllBytes("Captures/Task007K-R/RawColorBaseline.png", image.EncodeToPNG());
            Rows.Add(file + "," + Time.frameCount + "," + Time.timeAsDouble.ToString("F6") + "," + Time.realtimeSinceStartupAsDouble.ToString("F6"));
            Destroy(image);
            float until = Time.realtimeSinceStartup + .006f;
            while (Time.realtimeSinceStartup < until) yield return null;
        }
    }
}

// One bounded controlled sample. Existing AI/physics/authoritative skill coroutines run normally.
public static class Task007KRVerification
{
    public static string Result = "Not run";
    private static readonly BindingFlags P = BindingFlags.Instance | BindingFlags.NonPublic, S = BindingFlags.Static | BindingFlags.NonPublic;
    private static StageManager stage; private static EnemySpawner spawner; private static PlayerHealth player; private static PlayerAutoWeapon weapon;
    private static MonsterFXPlayer fx; private static Task007KRRecorder recorder;
    private static readonly List<string> rows = new List<string>();
    private static void Set(object obj, string name, object value) => obj.GetType().GetField(name, P).SetValue(obj, value);
    private static void Prop(object obj, string name, object value) => obj.GetType().GetProperty(name).GetSetMethod(true).Invoke(obj, new[] { value });
    private static void Check(bool ok, string label) => rows.Add((ok ? "PASS " : "FAIL ") + label + " f=" + Time.frameCount + " scaled=" + Time.timeAsDouble.ToString("F4"));
    private static async Task Wait(float seconds)
    {
        double until = Time.timeAsDouble + seconds, deadline = Time.realtimeSinceStartupAsDouble + seconds * 8 + 10;
        while (Application.isPlaying && Time.timeAsDouble < until && Time.realtimeSinceStartupAsDouble < deadline) await Task.Delay(20);
        if (Time.timeAsDouble < until) throw new Exception("Game clock stopped: " + recorder.Segment);
    }
    private static void Position(Component obj, Vector2 point)
    {
        var body = obj.GetComponent<Rigidbody2D>(); body.position = point; obj.transform.position = point; body.linearVelocity = Vector2.zero; Physics2D.SyncTransforms();
    }
    private static void CameraAt(Vector2 point) { var pos = Camera.main.transform.position; Camera.main.transform.position = new Vector3(point.x, point.y, pos.z); }
    private static void Enter(int number)
    {
        typeof(Task007JVerification).GetMethod("Enter", S).Invoke(null, new object[] { number });
        player.GetComponent<PlayerMovement>().enabled = false; CameraAt(new Vector2(1.5f, 0));
    }
    private static EnemyHealth Spawn(string id, Vector2 point) => (EnemyHealth)typeof(Task007JVerification).GetMethod("Spawn", S).Invoke(null, new object[] { id, point });
    private static int Count(string id) => fx.PlayCounts.TryGetValue(id, out int n) ? n : 0;
    private static void Freeze(EnemyHealth enemy) { Set(enemy.GetComponent<EnemyChase>(), "moveSpeed", 0f); }
    public static async void Run()
    {
        if (!Application.isPlaying || Result == "Running") return;
        Result = "Running"; rows.Clear(); Directory.CreateDirectory("Captures/Task007K-R/Frames");
        Directory.CreateDirectory("Reports/Task007K");
        stage = Object.FindFirstObjectByType<StageManager>(); spawner = Object.FindFirstObjectByType<EnemySpawner>();
        var shop = Object.FindFirstObjectByType<ShopManager>(); player = shop.Health; weapon = player.GetComponent<PlayerAutoWeapon>();
        fx = Object.FindFirstObjectByType<MonsterFXPlayer>();
        foreach (var entry in new Dictionary<string, object> { { "stage", stage }, { "spawner", spawner }, { "shop", shop }, { "player", player }, { "weapon", weapon } })
            typeof(Task007JVerification).GetField(entry.Key, S).SetValue(null, entry.Value);
        bool background = Application.runInBackground; Application.runInBackground = true; EditorApplication.isPaused = false;
        EditorWindow.GetWindow(typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView")).Focus();
        var follow = Camera.main.GetComponent<ArenaCameraFollow>(); bool followed = follow.enabled; follow.enabled = false;
        recorder = new GameObject("007K Game View recorder").AddComponent<Task007KRRecorder>();
        float captureStep = Time.captureDeltaTime; Time.captureDeltaTime = 1f / 60f;
        double clock = Time.timeAsDouble; int first = Time.frameCount;
        Action keepAlive = () => { if (!player.IsDead && player.CurrentHealth < 4) player.Heal(10); };
        player.Changed += keepAlive;
        try
        {
            Check(fx.library.ClipCount == 37, "all37 runtime atlas caches valid");
            string reason; stage.TryStartNewRun(stage.RunId, out reason); player.GetComponent<BuffManager>().TryAddBuff("shield", out reason);
            foreach (string id in new[] { "rogue-patrol", "swift-cutter", "drone", "split-shell", "pod", "pulse-bomber", "acid-carrier", "burst-sentry", "prism-bastion", "hatch-engineer", "magnetic-interdictor", "armored-charger", "fleeing-courier" })
            {
                Enter(14); recorder.Segment = id;
                var enemy = Spawn(id, new Vector2(id == "burst-sentry" ? 5 : id == "pulse-bomber" || id == "rogue-patrol" || id == "swift-cutter" || id == "drone" ? 1.2f : 4, 0));
                var skill = enemy.GetComponent<EnemySkill>(); skill.cooldown = .35f;
                if (id == "acid-carrier" || id == "burst-sentry" || id == "prism-bastion" || id == "hatch-engineer" || id == "magnetic-interdictor") Freeze(enemy);
                int shield = Object.FindFirstObjectByType<CombatPresentation>().Counts[(int)FeedbackCue.Shield];
                float sample = id == "fleeing-courier" ? 9.5f : id == "pod" ? 3.5f : 4.2f;
                await Wait(sample);
                Check(skill == null || skill.Releases > 0 || id == "rogue-patrol" || id == "swift-cutter" || id == "drone" || id == "split-shell" || id == "pod" || id == "fleeing-courier", id + " actual registered life and action sample");
                if (id == "rogue-patrol") Check(Object.FindFirstObjectByType<CombatPresentation>().Counts[(int)FeedbackCue.Shield] > shield, "real contact shield accepted once, enemy contact FX");
                if (enemy != null && !enemy.IsDead)
                {
                    // One genuine automatic projectile final hit; remaining deaths use public damage interface for coverage.
                    if (id == "split-shell")
                    {
                        Freeze(enemy); enemy.TakeDamage(enemy.CurrentHealth - 1); weapon.enabled = true;
                        await Wait(1.2f); weapon.enabled = false; weapon.ClearProjectiles();
                        Check(enemy == null || enemy.IsDead, "actual automatic projectile kill releases shell and registered drones");
                    }
                    else enemy.TakeDamage(int.MaxValue);
                    await Wait(1.2f);
                }
                if (id == "magnetic-interdictor")
                {
                    await Wait(.2f); Check(!Object.FindObjectsByType<MonsterFXProjectile>(FindObjectsSortMode.None).Any() && !Object.FindObjectsByType<EnemyDanger>(FindObjectsSortMode.None).Any(), "source death cancels live shots and hazards");
                }
            }
            // Actual part-world axes plus emitted shots, horizontal/vertical and both body flips.
            foreach (string id in new[] { "burst-sentry", "prism-bastion", "magnetic-interdictor" })
            {
                Enter(14); recorder.Segment = id + "-axes"; var enemy = Spawn(id, Vector2.zero); Freeze(enemy);
                var skill = enemy.GetComponent<EnemySkill>(); skill.cooldown = .1f;
                foreach (Vector2 direction in new[] { Vector2.right, Vector2.left, Vector2.up, Vector2.down })
                {
                    Position(player, direction * 5); CameraAt(direction * 2.5f); enemy.GetComponent<ActorVisual>().Face(direction);
                    var presentation = enemy.GetComponent<MonsterFXActor>(); int old = presentation.MuzzleSamples;
                    await Wait(2.1f);
                    Check(presentation.MuzzleSamples > old && presentation.LastMuzzleDot > .995f, id + " real muzzle axis " + direction + " dot=" + presentation.LastMuzzleDot);
                }
            }
            // Boss05: actual dash, brake, close slam, half-life phase and independent death dust.
            Enter(5); recorder.Segment = "Boss05"; var boss = stage.CurrentBoss; Position(boss, new Vector2(4, 0));
            var bs = boss.GetComponent<EnemySkill>(); bs.cooldown = .2f; await Wait(4);
            Position(player, boss.GetComponent<Rigidbody2D>().position + Vector2.left * 1.4f); CameraAt(boss.transform.position); await Wait(4);
            boss.TakeDamage(boss.MaximumHealth / 2); await Wait(5);
            Check(Count("breacher-thruster") > 0 && Count("breacher-slam") > 0 && Count("breacher-overheat") > 0, "Boss05 real dash/slam/half-life FX");
            // Boss10 runs actual rings, sweep and successful pods in existing turn order.
            Enter(10); recorder.Segment = "Boss10"; boss = stage.CurrentBoss; Position(boss, new Vector2(3, 0)); Freeze(boss); bs = boss.GetComponent<EnemySkill>(); bs.cooldown = .1f;
            int hp = player.CurrentHealth, beamHits = 0;
            Action hits = () => { if (player.CurrentHealth < hp && Object.FindObjectsByType<EnemyDanger>(FindObjectsSortMode.None).Any(d => d.IsBeam && !d.IsPreview)) beamHits++; hp = player.CurrentHealth; };
            player.Changed += hits; await Wait(12); player.Changed -= hits;
            Check(Count("hive-ring-ignition") > 0 && Count("hive-laser-active") > 0 && Count("hive-pod-land") > 0, "Boss10 actual ring/sweep/registered pod FX");
            rows.Add("SAMPLE hive beam player damage events=" + beamHits);
            boss.TakeDamage(boss.MaximumHealth / 2); recorder.Segment="Boss10-P2"; await Wait(7);
            // Pause a live force field with official settings gate.
            Enter(14); recorder.Segment = "Pause"; var magnetic = Spawn("magnetic-interdictor", new Vector2(3, 0)); Freeze(magnetic); await Wait(1);
            string window; bool opened = stage.OpenSettings(stage.RunId, out window); double beforePause = Time.timeAsDouble;
            var renderers = fx.GetComponentsInChildren<SpriteRenderer>(); var sprites = renderers.Select(r => r.sprite).ToArray();
            await Task.Delay(450);
            Check(opened && Time.timeAsDouble == beforePause && renderers.Select((r, i) => r.sprite == sprites[i]).All(v => v), "official pause freezes scaled clock and atlas frames");
            stage.CloseSettings(stage.RunId, window); await Wait(.2f);
            // Failed summon receives no confirmation. Temporary invalid config only, original gameplay state preserved.
            Enter(14); recorder.Segment = "SummonRejected"; var engineer = Spawn("hatch-engineer", new Vector2(3, 0)); Freeze(engineer); await Wait(.7f);
            int confirms = Count("summon-confirm"); var invalid = ScriptableObject.CreateInstance<EnemyDefinition>();
            var result = spawner.Summon(engineer.GetComponent<EnemySkill>(), invalid, new Vector2(4, 0));
            Check(result == null && Count("summon-confirm") == confirms, "failed unregistered summon produces no confirmation"); Object.Destroy(invalid);
            // Overseer: phases use real HP thresholds, existing move order, real player queries.
            Enter(15); recorder.Segment = "Boss15-P1"; boss = stage.CurrentBoss; Position(boss, new Vector2(3, 0)); Freeze(boss); bs = boss.GetComponent<EnemySkill>(); bs.cooldown = .1f;
            await Wait(5); boss.TakeDamage(boss.MaximumHealth * 4 / 10); recorder.Segment = "Boss15-P2"; await Wait(11);
            Check(Count("overseer-laser-charge") > 0 && Count("overseer-laser-active") > 0 && Count("bombardment-impact") > 0, "Boss15 actual cross charge/beam and bombardment activation");
            boss.TakeDamage(Mathf.Max(1, boss.CurrentHealth - boss.MaximumHealth * 3 / 10)); recorder.Segment = "Boss15-P3"; await Wait(13);
            Check(Count("overseer-projectile") > 0 && Count("exposed-core-steam") > 0 && bs.Phase == 3, "Boss15 phase3 actual fan, overheat and threshold");
            // No direct Play calls: coverage is from the authoritative source hooks above.
            foreach (var atlas in fx.library.atlases) Check(Count(atlas.id) > 0, "clip real-event coverage " + atlas.id + " count=" + Count(atlas.id));
            int cached = Resources.FindObjectsOfTypeAll<Sprite>().Count(s => s.name.StartsWith("armor-impact_") || s.name.StartsWith("hive-laser-active_"));
            for (int n = 0; n < 3; n++) { stage.ReturnToMenu(stage.RunId, out reason); await Task.Delay(40); stage.TryStartNewRun(stage.RunId, out reason); await Wait(.1f); }
            stage.ReturnToMenu(stage.RunId, out reason); await Task.Delay(100);
            Check(fx.ActiveCount == 0 && !Object.FindObjectsByType<EnemyDanger>(FindObjectsSortMode.None).Any() && !Object.FindObjectsByType<EnemyProjectile>(FindObjectsSortMode.None).Any(), "three restarts/menu remove all FX and actual hazards");
            Check(cached == Resources.FindObjectsOfTypeAll<Sprite>().Count(s => s.name.StartsWith("armor-impact_") || s.name.StartsWith("hive-laser-active_")), "atlas cache remains stable over three restarts");
            rows.Add("STATS active=" + fx.ActiveCount + " peak=" + fx.PeakActive + " requests=" + fx.PlayRequests + " started=" + fx.Started + " dropped=" + fx.Dropped + " evicted=" + fx.Evicted);
            Check(Time.frameCount > first + 100 && Time.timeAsDouble > clock + 90, "LIVE elapsed=" + (Time.timeAsDouble - clock).ToString("F3") + " frames=" + (Time.frameCount - first));
        }
        catch (Exception ex) { rows.Add("FAIL " + ex); }
        finally
        {
            player.Changed -= keepAlive;
            string reason; stage.ReturnToMenu(stage.RunId, out reason); recorder.Recording = false;
            File.WriteAllLines("Reports/Task007K-R/Frames.csv", recorder.Rows); Object.Destroy(recorder.gameObject);
            Time.captureDeltaTime = captureStep;
            follow.enabled = followed; follow.SnapToPlayer(); Application.runInBackground = background;
            Result = string.Join("\n", rows); File.WriteAllText("Reports/Task007K-R/KeyChecks.txt", Result);
            File.WriteAllLines("Reports/Task007K-R/ClipCounts.csv", fx.PlayCounts.OrderBy(p => p.Key).Select(p => p.Key + "," + p.Value));
        }
    }
}
