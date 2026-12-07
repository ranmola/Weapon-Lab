using UnityEditor;
using UnityEngine;
using WeaponLab;

public static class ShopPreviewMenu
{
    private const string OpenPath = "Weapon Lab/Shop/Open shop (Play Mode)";
    private const string ClosePath = "Weapon Lab/Shop/Close shop (Play Mode)";

    [MenuItem(OpenPath)]
    public static void Open()
    {
        var shop = GetShop();
        if (shop == null) return;
        if (!shop.BeginSession(out string reason)) Debug.LogWarning(reason, shop);
    }

    [MenuItem(ClosePath)]
    public static void Close()
    {
        var shop = GetShop();
        if (shop != null) shop.EndSession();
    }

    [MenuItem(OpenPath, true)]
    [MenuItem(ClosePath, true)]
    private static bool CanUse() => GetShop() != null;

    private static ShopManager GetShop()
    {
        if (!EditorApplication.isPlaying || EditorApplication.isCompiling) return null;
        var shops = Object.FindObjectsByType<ShopManager>(FindObjectsSortMode.None);
        return shops.Length == 1 && shops[0].isActiveAndEnabled ? shops[0] : null;
    }
}
