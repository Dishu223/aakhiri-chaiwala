#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace ChaiThela.EditorTools.Systemic
{
    /// <summary>
    /// Diagnostic utility that audits every [MenuItem("Chai Thela/...")] method registered
    /// in the Unity Editor via TypeCache, logging exact menu path, priority, and declaring type.
    /// Useful for catching duplicate, orphaned, or mis-prioritized menu entries after merges.
    /// </summary>
    public static class ChaiThelaMenuCleanupTool
    {
        private const string MenuPrefix = "Chai Thela/";

        [MenuItem("Chai Thela/3. Legacy (Archive)/Audit & List Active Menu Tools", false, 110)]
        public static void AuditActiveMenuTools()
        {
            var entries = new List<(string path, int priority, string owner)>();
            var methods = TypeCache.GetMethodsWithAttribute<MenuItem>();

            for (int i = 0; i < methods.Count; i++)
            {
                MethodInfo mi = methods[i];
                var attrs = mi.GetCustomAttributes<MenuItem>(false);
                foreach (var attr in attrs)
                {
                    if (attr == null || string.IsNullOrEmpty(attr.menuItem)) continue;
                    if (!attr.menuItem.StartsWith(MenuPrefix)) continue;
                    if (attr.validate) continue;

                    string owner = mi.DeclaringType != null ? $"{mi.DeclaringType.FullName}.{mi.Name}" : mi.Name;
                    entries.Add((attr.menuItem, attr.priority, owner));
                }
            }

            entries = entries
                .OrderBy(e => e.priority)
                .ThenBy(e => e.path)
                .ToList();

            var sb = new StringBuilder();
            sb.AppendLine($"[MenuAudit] Found {entries.Count} active '{MenuPrefix}*' menu item(s):");
            var seen = new HashSet<string>();
            int duplicates = 0;

            for (int i = 0; i < entries.Count; i++)
            {
                var e = entries[i];
                bool isDup = !seen.Add(e.path);
                if (isDup) duplicates++;
                string dupFlag = isDup ? "  [DUPLICATE!]" : "";
                sb.AppendLine($"  [{e.priority,3}] {e.path}  ->  {e.owner}{dupFlag}");
            }

            if (duplicates > 0)
                Debug.LogWarning(sb.ToString() + $"[MenuAudit] Detected {duplicates} duplicate menu path(s). Clean up obsolete scripts.");
            else
                Debug.Log(sb.ToString() + "[MenuAudit] Menu hierarchy is clean (0 duplicates).");
        }
    }
}
#endif
