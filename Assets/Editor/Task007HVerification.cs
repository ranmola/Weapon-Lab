using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using WeaponLab;
using Object = UnityEngine.Object;

// Explicit editor-only controlled sample. Never attached to the saved scene.
public sealed class Task007HRecorder : MonoBehaviour
{
    public string Segment = "Player";
    public bool Recording = true;
    public string Prefix = "";
    public readonly List<string> Frames = new List<string>();
    private int index;
    private IEnumerator Start()
    {
        while (Recording)
        {
            yield return new WaitForEndOfFrame();
            var texture = ScreenCapture.CaptureScreenshotAsTexture();
            var target = RenderTexture.GetTemporary(960, 540);
            Graphics.Blit(texture, target);
            var previous = RenderTexture.active;
            RenderTexture.active = target;
            var frame = new Texture2D(960, 540, TextureFormat.RGB24, false);
            frame.ReadPixels(new Rect(0, 0, 960, 540), 0, 0);
            frame.Apply();
            RenderTexture.active = previous;
            string path = "Captures/Task007H/Frames/" + Prefix + (index++).ToString("D4") + "_" + Segment + ".jpg";
            File.WriteAllBytes(path, frame.EncodeToJPG(84));
            Frames.Add(path + "," + Time.frameCount + "," + Time.timeAsDouble.ToString("F6") + "," + Time.realtimeSinceStartupAsDouble.ToString("F6"));
            Destroy(texture); Destroy(frame); RenderTexture.ReleaseTemporary(target);
            yield return new WaitForSecondsRealtime(.085f);
        }
    }
}

public static class Task007HVerification
{
    public static string Result = "Not run";
    private static StageManager stage;
    private static ShopManager shop;
    private static EnemySpawner spawner;
    private static PlayerHealth health;
    private static PlayerAutoWeapon weapon;
    private static ActorAnimation player;
    private static CombatPresentation feedback;
    private static Task007HRecorder recorder;
    private static readonly List<string> rows = new List<string>();
    private static readonly BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
    private static Keyboard keyboard;

    private static object Field(object owner, string name) => owner.GetType().GetField(name, Private).GetValue(owner);
    private static void Set(object owner, string name, object value) => owner.GetType().GetField(name, Private).SetValue(owner, value);
    private static void Check(bool ok, string name) => rows.Add((ok ? "PASS " : "FAIL ") + name + " @ frame=" + Time.frameCount + " t=" + Time.timeAsDouble.ToString("F3"));
    private static void Position(Rigidbody2D body, Vector2 position)
    {
        body.position = position;
        body.transform.position = position;
        body.linearVelocity = Vector2.zero;
        Physics2D.SyncTransforms();
    }
    private static async Task Wait(Func<bool> condition, float seconds)
    {
        float began = Time.realtimeSinceStartup;
        while (!condition() && Time.realtimeSinceStartup - began < seconds) await Task.Delay(15);
    }
    private static void Isolate()
    {
        spawner.enabled = false;
        weapon.enabled = false;
        health.GetComponent<PlayerMovement>().enabled = false;
    }
    private static void Enter(int number)
    {
        typeof(StageManager).GetMethod("EnterTransition", Private).Invoke(stage, new object[] { false });
        var configs = (StageConfig[])Field(stage, "stages");
        typeof(StageManager).GetMethod("BeginBattle", Private).Invoke(stage, new object[] { configs.Single(c => c.Number == number) });
        typeof(StageManager).GetMethod("Notify", Private).Invoke(stage, null);
        Isolate();
        Position(health.GetComponent<Rigidbody2D>(), new Vector2(0, -2));
        Camera.main.GetComponent<ArenaCameraFollow>().SnapToPlayer();
        if (stage.CurrentBoss != null) Position(stage.CurrentBoss.GetComponent<Rigidbody2D>(), new Vector2(0, 1.5f));
    }
    private static EnemyHealth Spawn(string field, Vector2 position)
    {
        var prefab = (EnemyChase)Field(spawner, field);
        var prior = spawner.GetComponentsInChildren<EnemyChase>();
        bool ok = (bool)typeof(EnemySpawner).GetMethod("SpawnPrefab", Private).Invoke(spawner, new object[] { prefab });
        if (!ok) throw new Exception("Controlled spawn failed: " + field);
        var enemy = spawner.GetComponentsInChildren<EnemyChase>().Except(prior).Single();
        Position(enemy.GetComponent<Rigidbody2D>(), position);
        return enemy.GetComponent<EnemyHealth>();
    }
    private static void Click(GameObject target)
    {
        var pointer = new PointerEventData(EventSystem.current);
        ExecuteEvents.Execute(target, pointer, ExecuteEvents.pointerDownHandler);
        ExecuteEvents.Execute(target, pointer, ExecuteEvents.pointerClickHandler);
    }
    private static async Task Keys(params Key[] keys)
    {
        InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));
        await Task.Delay(350);
    }

    public static async void Run()
    {
        if (!Application.isPlaying || Result == "Running") return;
        Result = "Running";
        rows.Clear();
        stage = Object.FindFirstObjectByType<StageManager>();
        shop = Object.FindFirstObjectByType<ShopManager>();
        spawner = Object.FindFirstObjectByType<EnemySpawner>();
        health = shop.Health;
        weapon = health.GetComponent<PlayerAutoWeapon>();
        player = health.GetComponent<ActorAnimation>();
        feedback = Object.FindFirstObjectByType<CombatPresentation>();
        var pages = Object.FindFirstObjectByType<GamePages>();
        var resultPage = (GameObject)Field(pages, "result");
        bool background = Application.runInBackground;
        var previousKeyboard = Keyboard.current;
        Application.runInBackground = true;
        keyboard = InputSystem.AddDevice<Keyboard>();
        keyboard.MakeCurrent();
        Directory.CreateDirectory("Captures/Task007H/Frames");
        recorder = new GameObject("007H temporary recorder").AddComponent<Task007HRecorder>();
        int initialFrame = Time.frameCount;
        double initialClock = Time.timeAsDouble;
        double began = Time.realtimeSinceStartupAsDouble;
        try
        {
            EditorWindow.GetWindow(typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView")).Focus();
            Click(pages.transform.Find("MainMenu/Start").gameObject);
            Isolate();
            Check(stage.State == RunStageState.Combat && player.Parts.Length == 6, "main-menu UI starts run with independent six-part player rig");
            await Task.Delay(1200);
            shop.Buffs.TryAddBuff("shield", out _);
            shop.Buffs.TryAddBuff("scatter", out _);
            for (int i = 0; i < 5; i++) shop.Buffs.TryAddBuff("damage", out _);
            Enter(1);
            var normal = Spawn("normalPrefab", new Vector2(2, -2));
            var fast = Spawn("fastPrefab", new Vector2(-2, 0));
            var elite = Spawn("elitePrefab", new Vector2(3, 1));
            elite.InitializeHealth(24);
            Check(normal.GetComponent<ActorAnimation>().Cycle != fast.GetComponent<ActorAnimation>().Cycle, "enemy walk phases differ without gameplay Random use");
            health.GetComponent<PlayerMovement>().enabled = true;
            weapon.enabled = true;
            int shots = player.ShotActions;
            int cues = feedback.Counts[(int)FeedbackCue.Shot];
            await Keys(Key.D);
            await Keys(Key.W);
            await Keys(Key.A);
            await Keys();
            Check(player.ShotActions > shots && player.ShotActions - shots == feedback.Counts[(int)FeedbackCue.Shot] - cues, "real moving scatter fire causes one recoil action per successful volley");
            await Wait(() => normal == null && fast == null && elite == null, 5);
            Check(normal == null && fast == null && elite == null, "normal/fast/24HP elite actually killed by automatic projectile collision");
            weapon.enabled = false;
            health.GetComponent<PlayerMovement>().enabled = false;
            // Independent precondition: previous kills may have consumed the shield or left projectiles.
            health.ResetForNewRun();
            Enter(1);
            weapon.ClearProjectiles();
            var contact = Spawn("normalPrefab", health.GetComponent<Rigidbody2D>().position + Vector2.right * 1.2f);
            var contactMotion = contact.GetComponent<ActorAnimation>();
            int hp = health.CurrentHealth;
            await Wait(() => !shop.Buffs.ShieldAvailable, 2);
            Check(health.CurrentHealth == hp && contactMotion.ContactActions == 1, "real normal Trigger shield block plays exactly one contact attack");
            int actions = contactMotion.ContactActions;
            await Task.Delay(250);
            Check(contactMotion.ContactActions == actions, "invulnerability repeated contacts do not replay attack feedback");
            await Wait(() => health.CurrentHealth < hp, 1);
            Check(health.CurrentHealth == hp - 1 && contactMotion.ContactActions > actions, "next accepted real contact after invulnerability plays hurt and attack");
            health.Heal(10);
            weapon.enabled = true;
            await Wait(() => contact == null, 2);
            Check(contact == null, "contact enemy remains shootable and leaves gameplay immediately on kill");
            await Task.Delay(500);
            Check(Object.FindObjectsByType<ActorDeathVisual>().Length == 0, "short render-only death carriers finish and recycle");

            recorder.Segment = "Boss05";
            Enter(5);
            var boss = stage.CurrentBoss;
            var attack = boss.GetComponent<BossAttack>();
            var motion = boss.GetComponent<ActorAnimation>();
            Set(attack, "timer", .2f);
            await Wait(() => attack.State == BossMoveState.Warning, 1);
            await Task.Delay(50);
            stage.OpenSettings(stage.RunId, out string window);
            var pose = motion.Parts[0].transform.localPosition;
            float phase = motion.Cycle;
            await Task.Delay(350);
            Check(motion.Cycle == phase && motion.Parts[0].transform.localPosition == pose && attack.State == BossMoveState.Warning, "settings freezes warning/body/locomotion on current frame");
            stage.CloseSettings(stage.RunId, window);
            await Wait(() => attack.State == BossMoveState.Dashing, 2);
            Check(attack.State == BossMoveState.Dashing && boss.GetComponent<EnemyChase>().enabled, "Boss05 warning-to-dash keeps target-identification component enabled");
            await Task.Delay(150);
            Check(Object.FindObjectsByType<ActorDeathVisual>().Length > 0, "real Boss dash produces short pose-snapshot trails");
            await Wait(() => attack.State == BossMoveState.Recovery, 1);
            Check(attack.State == BossMoveState.Recovery, "Boss05 reaches braking/recovery animation");
            weapon.enabled = true;
            await Wait(() => boss.CurrentHealth < boss.MaximumHealth, 2);
            Check(boss.CurrentHealth < boss.MaximumHealth, "auto weapon real collision damages animated Boss05");
            await Task.Delay(2000);

            recorder.Segment = "Boss10";
            health.ResetForNewRun();
            Enter(10);
            boss = stage.CurrentBoss;
            attack = boss.GetComponent<BossAttack>();
            motion = boss.GetComponent<ActorAnimation>();
            Set(attack, "timer", .2f);
            await Wait(() => motion.RingActions > 0, 2);
            Check(motion.RingActions == 1 && attack.LastRingCount == 12, "explicit FireRing event captures same-fixed-frame release and twelve projectiles");
            await Task.Delay(3500);
            Check(motion.RingActions == 1, "release is event-driven without duplicate polling pulses");
            await Wait(() => motion.RingActions >= 2, 2);
            Check(motion.RingActions == 2, "next real ring plays a second independent release action");

            recorder.Segment = "Boss15";
            health.ResetForNewRun();
            Enter(15);
            boss = stage.CurrentBoss;
            attack = boss.GetComponent<BossAttack>();
            motion = boss.GetComponent<ActorAnimation>();
            Set(attack, "timer", .2f);
            await Wait(() => attack.State == BossMoveState.Dashing, 2);
            Check(attack.State == BossMoveState.Dashing, "Boss15 first actual move is dash");
            await Wait(() => attack.State == BossMoveState.Cooling, 2);
            int phaseCues = feedback.Counts[(int)FeedbackCue.Phase];
            boss.TakeDamage(boss.CurrentHealth - boss.MaximumHealth / 2);
            await Wait(() => attack.SecondPhase, .5f);
            Check(attack.SecondPhase && feedback.Counts[(int)FeedbackCue.Phase] == phaseCues + 1, "actual half-health transition emits one phase-two strengthening action");
            await Wait(() => motion.RingActions == 1, 5);
            Check(motion.RingActions == 1 && attack.LastRingCount == 16, "Boss15 alternates actual ring move with phase-two sixteen-shot release");
            await Task.Delay(450);
            boss.TakeDamage(boss.CurrentHealth - 6);
            weapon.enabled = true;
            await Wait(() => stage.State == RunStageState.Loot, 2);
            Check(stage.State == RunStageState.Loot, "real projectile finishes controlled low-HP Boss15 and enters Loot");
            Check(Object.FindObjectsByType<EnemyProjectile>().Length == 0, "Boss death clears its attack projectiles while visual death remains independent");
            await Task.Delay(800);

            recorder.Segment = "PlayerDeath";
            stage.TryStartNewRun(stage.RunId, out _);
            Isolate();
            Position(health.GetComponent<Rigidbody2D>(), Vector2.zero);
            Camera.main.GetComponent<ArenaCameraFollow>().SnapToPlayer();
            health.TakeDamage(100);
            Check(stage.State == RunStageState.Failed && stage.ResultStage == 1 && !resultPage.activeSelf && player.DeathPlaying, "public lethal damage immediately commits failure snapshot and delays only result-page visibility");
            await Task.Delay(170);
            Check(player.DeathPlaying && Object.FindObjectsByType<ActorDeathVisual>().Any(d => d.PlayerDeath), "player power-down continues under terminal timescale zero on explicit unscaled clock");
            await Task.Delay(400);
            Check(!player.DeathPlaying && resultPage.activeSelf, "failure page appears after 0.44-second death performance");
            Click(pages.transform.Find("Result/Retry").gameObject);
            Isolate();
            Check(health.CurrentHealth == 10 && !player.DeathPlaying && !resultPage.activeSelf, "UI retry restores live player rig and hides result");
            health.TakeDamage(100);
            await Task.Delay(40);
            string oldRun = stage.RunId;
            stage.TryStartNewRun(stage.RunId, out _);
            Isolate();
            await Task.Delay(600);
            Check(stage.RunId != oldRun && !player.DeathPlaying && !resultPage.activeSelf && Object.FindObjectsByType<ActorDeathVisual>().Length == 0, "restart during death invalidates old-run visuals and delayed page request");
            player.enabled = false;
            await Task.Delay(80);
            player.enabled = true;
            Check(!player.DeathPlaying && player.Parts.All(p => p.transform.parent.localRotation == Quaternion.identity), "disable/enable resets visual joints and restores live source ownership");
            stage.ReturnToMenu(stage.RunId, out _);
            await Task.Delay(500);
            Check(stage.State == RunStageState.Preparing && health.CurrentHealth == 10 && shop.Wallet.Balance == 0 && feedback.ActiveDeathVisuals == 0, "return-menu cleans visuals, trails and resets run resources");
            Check(Time.frameCount > initialFrame + 100 && Time.timeAsDouble > initialClock + 10, "live advancement frames=" + (Time.frameCount-initialFrame) + " scaledSeconds=" + (Time.timeAsDouble-initialClock).ToString("F3") + " realSeconds=" + (Time.realtimeSinceStartupAsDouble-began).ToString("F3"));
        }
        catch (Exception exception) { rows.Add("FAIL " + exception); }
        finally
        {
            stage.ReturnToMenu(stage.RunId, out _);
            spawner.enabled = true;
            recorder.Recording = false;
            await Task.Delay(180);
            File.WriteAllLines("Reports/Task007H/Frames.csv", new[] { "path,frame,scaledTime,realtime" }.Concat(recorder.Frames));
            Object.Destroy(recorder.gameObject);
            InputSystem.RemoveDevice(keyboard);
            previousKeyboard?.MakeCurrent();
            Application.runInBackground = background;
            Result = string.Join("\n", rows);
            File.WriteAllText("Reports/Task007H/KeyChecks.txt", Result);
        }
    }
    public static async void RecheckAffected()
    {
        if (!Application.isPlaying || Result == "Running") return;
        Result = "Running";
        rows.Clear();
        stage = Object.FindFirstObjectByType<StageManager>();
        shop = Object.FindFirstObjectByType<ShopManager>();
        spawner = Object.FindFirstObjectByType<EnemySpawner>();
        health = shop.Health;
        weapon = health.GetComponent<PlayerAutoWeapon>();
        player = health.GetComponent<ActorAnimation>();
        feedback = Object.FindFirstObjectByType<CombatPresentation>();
        bool background = Application.runInBackground;
        Application.runInBackground = true;
        recorder = new GameObject("007H affected-check recorder").AddComponent<Task007HRecorder>();
        recorder.Prefix = "R_";
        recorder.Segment = "Contact";
        int frame = Time.frameCount;
        double began = Time.timeAsDouble;
        try
        {
            EditorWindow.GetWindow(typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView")).Focus();
            stage.TryStartNewRun(stage.RunId, out _);
            shop.Buffs.TryAddBuff("shield", out _);
            Enter(1);
            weapon.ClearProjectiles();
            var normal = Spawn("normalPrefab", new Vector2(1.2f, -2));
            var motion = normal.GetComponent<ActorAnimation>();
            await Wait(() => motion.ContactActions > 0, 2);
            Check(health.CurrentHealth == 10 && !shop.Buffs.ShieldAvailable && motion.ContactActions == 1,
                "isolated real normal contact consumes shield and triggers one attack pose");
            int actions = motion.ContactActions;
            await Task.Delay(200);
            Check(health.CurrentHealth == 10 && motion.ContactActions == actions,
                "same invulnerability window blocks both damage and repeat attack feedback");
            await Wait(() => health.CurrentHealth < 10, 1);
            Check(health.CurrentHealth == 9 && motion.ContactActions == 2,
                "after real 0.75-second window normal contact triggers hurt and second attack");
            normal.RetireWithoutRewards();
            await Task.Delay(40);
            foreach (string prefab in new[] { "fastPrefab", "elitePrefab" })
            {
                health.ResetForNewRun();
                var enemy = Spawn(prefab, new Vector2(1.2f, -2));
                var actor = enemy.GetComponent<ActorAnimation>();
                await Wait(() => actor.ContactActions > 0, 2);
                Check(health.CurrentHealth == 9 && actor.ContactActions == 1,
                    prefab + " actual Trigger accepted damage drives its attack pose");
                enemy.RetireWithoutRewards();
                await Task.Delay(40);
            }
            await Task.Delay(500);
            Check(Object.FindObjectsByType<ActorDeathVisual>().Length == 0,
                "no-reward retirement has no kill animation carrier");

            recorder.Segment = "Pause";
            health.ResetForNewRun();
            Enter(5);
            var boss = stage.CurrentBoss;
            var attack = boss.GetComponent<BossAttack>();
            motion = boss.GetComponent<ActorAnimation>();
            boss.GetComponentInChildren<EnemyContactDamage>().enabled = false;
            Set(attack, "timer", .1f);
            await Wait(() => attack.State == BossMoveState.Warning, 1);
            await Task.Delay(50);
            stage.OpenSettings(stage.RunId, out string window);
            float cycle = motion.Cycle;
            Vector3 pose = motion.Parts[0].transform.localPosition;
            Quaternion angle = motion.Parts[1].transform.parent.localRotation;
            double clock = Time.timeAsDouble;
            await Task.Delay(300);
            Check(motion.Cycle == cycle && motion.Parts[0].transform.localPosition == pose &&
                motion.Parts[1].transform.parent.localRotation == angle && Time.timeAsDouble == clock &&
                attack.State == BossMoveState.Warning,
                "settings pauses actual animation joints, warning state and scaled clock without an extra visual tick");
            stage.CloseSettings(stage.RunId, window);
            await Wait(() => attack.State == BossMoveState.Dashing, 2);
            Check(attack.State == BossMoveState.Dashing && motion.Cycle != cycle,
                "settings closes and resumes the same warning into actual dash");

            recorder.Segment = "Boss15";
            health.ResetForNewRun();
            Enter(15);
            boss = stage.CurrentBoss;
            attack = boss.GetComponent<BossAttack>();
            motion = boss.GetComponent<ActorAnimation>();
            boss.GetComponentInChildren<EnemyContactDamage>().enabled = false;
            Set(attack, "timer", .1f);
            await Wait(() => attack.State == BossMoveState.Dashing, 2);
            Check(attack.State == BossMoveState.Dashing, "isolated Boss15 actual dash action");
            await Wait(() => attack.State == BossMoveState.Cooling, 2);
            int count = feedback.Counts[(int)FeedbackCue.Phase];
            boss.TakeDamage(boss.CurrentHealth - boss.MaximumHealth / 2);
            await Wait(() => attack.SecondPhase, .5f);
            await Wait(() => motion.RingActions == 1, 5);
            Check(attack.SecondPhase && motion.RingActions == 1 && attack.LastRingCount == 16 &&
                feedback.Counts[(int)FeedbackCue.Phase] == count + 1 && stage.State == RunStageState.Combat,
                "isolated Boss15 phase-two strengthening once and real sixteen-shot ring release");
            await Task.Delay(150);
            boss.TakeDamage(boss.CurrentHealth - 1);
            weapon.enabled = true;
            await Wait(() => stage.State == RunStageState.Loot, 2);
            Check(stage.State == RunStageState.Loot && health.CurrentHealth > 0,
                "actual automatic projectile kills controlled one-HP Boss15 and enters safe Loot");
            Check(Object.FindObjectsByType<EnemyProjectile>().Length == 0,
                "kill clears Boss15 real projectiles while independent death pose fades");
            await Task.Delay(650);
            Check(feedback.ActiveDeathVisuals == 0, "Boss death visual recycles after 0.5 seconds");
            stage.ReturnToMenu(stage.RunId, out _);
            Check(stage.State == RunStageState.Preparing && health.CurrentHealth == 10 && shop.Wallet.Balance == 0,
                "affected-only check restores clean main menu");
            Check(Time.frameCount > frame + 100 && Time.timeAsDouble > began + 5,
                "affected-check LIVE frames=" + (Time.frameCount-frame) + " scaledSeconds=" + (Time.timeAsDouble-began).ToString("F3"));
        }
        catch (Exception exception) { rows.Add("FAIL " + exception); }
        finally
        {
            stage.ReturnToMenu(stage.RunId, out _);
            spawner.enabled = true;
            recorder.Recording = false;
            await Task.Delay(180);
            File.WriteAllLines("Reports/Task007H/AffectedFrames.csv", new[] { "path,frame,scaledTime,realtime" }.Concat(recorder.Frames));
            Object.Destroy(recorder.gameObject);
            Application.runInBackground = background;
            Result = string.Join("\n", rows);
            File.WriteAllText("Reports/Task007H/AffectedChecks.txt", Result);
        }
    }

}
