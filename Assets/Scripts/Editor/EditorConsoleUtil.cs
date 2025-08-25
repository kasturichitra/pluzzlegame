//#if UNITY_EDITOR
using System;
using System.Reflection;
using UnityEditor;

public static class EditorConsoleUtil
{
    // Clears the Console window (same as pressing the "Clear" button)
    public static void ClearConsole()
    {
        // UnityEditor.LogEntries is internal; use reflection to call Clear
        var logEntries = Type.GetType("UnityEditor.LogEntries, UnityEditor.dll");
        var clearMethod = logEntries?.GetMethod("Clear", BindingFlags.Static | BindingFlags.Public);
        clearMethod?.Invoke(null, null);
    }

    // Optional: menu item for convenience
    [MenuItem("Tools/Console/Clear %#l")] // Ctrl/Cmd+Shift+L
    private static void ClearConsoleMenu()
    {
        ClearConsole();
    }
}
//#endif
