// Standalone logic test only. This file is outside Assets and never enters Unity.
// The production PlayerHealth source is compiled directly with controllable Time.
namespace UnityEngine
{
    public class Object { }
    public class MonoBehaviour : Object { public T GetComponent<T>() where T : class => null; }
    public static class Debug
    {
        public static void LogWarning(object message, Object context) => System.Console.WriteLine(message);
    }
    public sealed class SerializeField : System.Attribute { }
    public sealed class MinAttribute : System.Attribute
    {
        public MinAttribute(float minimum) { }
    }
    public static class Time { public static float time; }
    public static class Mathf
    {
        public static int Max(int a, int b) => System.Math.Max(a, b);
        public static float Max(float a, float b) => System.Math.Max(a, b);
        public static int Min(int a, int b) => System.Math.Min(a, b);
    }
}
namespace WeaponLab
{
    // This legacy harness covers health without an attached combat Buff component.
    public sealed class BuffManager
    {
        internal bool TryAbsorbCombatDamage() => false;
        internal void ClearHealingAtFullHealth() { }
        internal void PublishPurchaseChange() { }
    }
}
