using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

// Explicitly invoked through MCP in Play Mode; never runs automatically.
public static class Task001MovementVerification
{
    public static string Run()
    {
        if (!Application.isPlaying) return "FAIL: Requires Play Mode";
        var player = GameObject.Find("Player");
        var movement = player.GetComponent<WeaponLab.PlayerMovement>();
        var body = player.GetComponent<Rigidbody2D>();
        var originalKeyboard = Keyboard.current;
        var keyboard = InputSystem.AddDevice<Keyboard>();
        var simulation = Physics2D.simulationMode;
        var position = body.position;
        var wasEnabled = movement.enabled;
        var serialized = new SerializedObject(movement);
        var speed = serialized.FindProperty("moveSpeed").floatValue;
        var results = new List<string>();
        try
        {
            movement.enabled = false;
            keyboard.MakeCurrent();
            Physics2D.simulationMode = SimulationMode2D.Script;
            var keys = new[] { new[] { Key.W }, new[] { Key.A }, new[] { Key.S }, new[] { Key.D },
                new[] { Key.W, Key.D }, new[] { Key.W, Key.A }, new[] { Key.S, Key.D }, new[] { Key.S, Key.A } };
            var directions = new[] { Vector2.up, Vector2.left, Vector2.down, Vector2.right,
                new Vector2(1,1).normalized, new Vector2(-1,1).normalized,
                new Vector2(1,-1).normalized, new Vector2(-1,-1).normalized };
            for (int i = 0; i < keys.Length; i++)
            {
                body.position = Vector2.zero;
                Step(player, keyboard, keys[i], 25);
                var expected = directions[i] * speed * 0.5f;
                results.Add((Vector2.Distance(body.position, expected) < 0.03f ? "PASS" : "FAIL") +
                    ": direction " + i + " displacement=" + body.position + " expected=" + expected);
            }
            Step(player, keyboard, new Key[0], 5);
            var stopped = body.position;
            Step(player, keyboard, new Key[0], 25);
            results.Add((Vector2.Distance(body.position, stopped) < 0.001f && body.linearVelocity.sqrMagnitude < 0.001f ? "PASS" : "FAIL") + ": release stops movement");
            for (int i = 0; i < keys.Length; i++)
            {
                body.position = Vector2.zero;
                Step(player, keyboard, keys[i], 400);
                var p = body.position;
                var arena = Object.FindAnyObjectByType<WeaponLab.EnemySpawner>().ArenaBounds;
                var half = player.GetComponent<Collider2D>().bounds.extents;
                bool inside = p.x >= arena.xMin + half.x - .02f && p.x <= arena.xMax - half.x + .02f &&
                    p.y >= arena.yMin + half.y - .02f && p.y <= arena.yMax - half.y + .02f;
                bool reached = (Mathf.Abs(directions[i].x) < .1f || Mathf.Abs(p.x - (directions[i].x > 0 ? arena.xMax - half.x : arena.xMin + half.x)) < .2f) &&
                    (Mathf.Abs(directions[i].y) < .1f || Mathf.Abs(p.y - (directions[i].y > 0 ? arena.yMax - half.y : arena.yMin + half.y)) < .2f);
                results.Add((inside && reached ? "PASS" : "FAIL") + ": boundary " + i + " position=" + p);
            }
            serialized.Update();
            serialized.FindProperty("moveSpeed").floatValue = 8f;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            body.position = Vector2.zero;
            Step(player, keyboard, new[] { Key.D }, 25);
            results.Add((Mathf.Abs(body.position.x - 4f) < 0.03f ? "PASS" : "FAIL") + ": Inspector speed=8 displacement=" + body.position);
        }
        finally
        {
            serialized.Update();
            serialized.FindProperty("moveSpeed").floatValue = speed;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            body.position = position;
            body.linearVelocity = Vector2.zero;
            Physics2D.simulationMode = simulation;
            InputSystem.RemoveDevice(keyboard);
            if (originalKeyboard != null) originalKeyboard.MakeCurrent();
            movement.enabled = wasEnabled;
        }
        return string.Join("\n", results);
    }

    private static void Step(GameObject player, Keyboard keyboard, Key[] keys, int ticks)
    {
        InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));
        InputSystem.Update();
        player.SendMessage("Update");
        for (int i = 0; i < ticks; i++)
        {
            player.SendMessage("FixedUpdate");
            Physics2D.Simulate(0.02f);
        }
    }
}
