using System;
using System.Collections.Generic;
using System.Reflection;
using Module = BOCCHI.Modules.Module;

namespace BOCCHI.Ui;

public static class MainWindowSections
{
    public sealed class Entry
    {
        public Module Module { get; init; } = null!;

        public string DisplayName { get; init; } = "";

        public Func<bool> Get { get; init; } = () => true;

        public Action<bool> Set { get; init; } = _ => { };
    }

    public static List<Entry> Collect(Plugin plugin)
    {
        var result = new List<Entry>();

        foreach (var m in plugin.Modules.GetModulesByMainOrder())
        {
            if (m is not Module module)
            {
                continue;
            }

            var config = module.Config;
            if (config == null)
            {
                continue;
            }

            var prop = config.GetType().GetProperty("ShowInMainWindow", BindingFlags.Public | BindingFlags.Instance);
            if (prop == null || prop.PropertyType != typeof(bool) || !prop.CanRead || !prop.CanWrite)
            {
                continue;
            }

            var captured = config;
            var name = ResolveDisplayName(module);

            result.Add(new Entry
            {
                Module = module,
                DisplayName = name,
                Get = () => (bool)(prop.GetValue(captured) ?? false),
                Set = v =>
                {
                    prop.SetValue(captured, v);
                    module.PluginConfig.Save();
                },
            });
        }

        return result;
    }

    private static string ResolveDisplayName(Module module)
    {
        var title = module.T("panel.title");
        if (string.IsNullOrWhiteSpace(title) || title.StartsWith("modules.") || title.StartsWith("[["))
        {
            var name = module.GetType().Name;
            if (name.EndsWith("Module"))
            {
                name = name[..^"Module".Length];
            }

            return SplitCamelCase(name);
        }

        return title;
    }

    private static string SplitCamelCase(string input)
    {
        if (string.IsNullOrEmpty(input))
        {
            return input;
        }

        var sb = new System.Text.StringBuilder(input.Length + 4);
        for (var i = 0; i < input.Length; i++)
        {
            if (i > 0 && char.IsUpper(input[i]) && !char.IsUpper(input[i - 1]))
            {
                sb.Append(' ');
            }

            sb.Append(input[i]);
        }

        return sb.ToString();
    }
}
