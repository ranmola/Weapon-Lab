using System;
using UnityEngine;

namespace WeaponLab
{
    internal static class ShopNotifications
    {
        internal static void Publish(Action handlers, UnityEngine.Object context)
        {
            if (handlers == null) return;
            foreach (Action handler in handlers.GetInvocationList())
            {
                try { handler(); }
                catch (Exception exception)
                {
                    Debug.LogWarning("Shop observer failed after commit: " + exception.Message, context);
                }
            }
        }
    }
}
