namespace AppShell.Avalonia.Generators.Emission;

using System.Collections.Immutable;
using System.Text;
using Analysis;

internal static class ViewTemplateSource
{
    internal static string Build(ImmutableArray<ViewRegistration> entries)
    {
        if (entries.IsDefaultOrEmpty)
        {
            return string.Empty;
        }

        var cases = new StringBuilder();
        var matches = new List<string>();
        foreach (var entry in entries.Where(item => item.Mapping is not null)
                     .OrderBy(item => item.ViewModel, StringComparer.Ordinal))
        {
            var condition = $"type == typeof({entry.ViewModel})";
            matches.Add($"if ({condition}) return true;");
            cases.AppendLine($$"""
                               if ({{condition}})
                               {
                                   var viewModel = ({{entry.ViewModel}})data;
                                   return {{entry.Mapping}};
                               }
                               """);
        }

        var match = string.Join("\n", matches);
        return $$"""
                 #nullable enable
                 internal sealed class AppShellViews : global::Avalonia.Controls.Templates.IDataTemplate
                 {
                     public bool Match(object? data)
                     {
                         var type = data?.GetType();
                         {{match}}
                         return false;
                     }

                     public global::Avalonia.Controls.Control? Build(object? data)
                     {
                         if (data is null)
                         {
                             return null;
                         }

                         var type = data.GetType();
                         {{cases}}
                         return null;
                     }
                 }
                 """;
    }
}
