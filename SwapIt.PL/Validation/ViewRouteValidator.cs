using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;

namespace SwapIt.PL.Validation
{
    public static class ViewRouteValidator
    {
        public static void ValidateViewLinks(string contentRootPath, ILogger? logger = null)
        {
            var controllers = DiscoverControllers();
            var viewsDirectory = Path.Combine(contentRootPath, "Views");
            if (!Directory.Exists(viewsDirectory))
            {
                var candidate = Path.Combine(contentRootPath, "SwapIt.PL", "Views");
                if (Directory.Exists(candidate))
                {
                    viewsDirectory = candidate;
                }
            }

            var areasDirectory = Path.Combine(contentRootPath, "Areas");
            if (!Directory.Exists(areasDirectory))
            {
                var candidate = Path.Combine(contentRootPath, "SwapIt.PL", "Areas");
                if (Directory.Exists(candidate))
                {
                    areasDirectory = candidate;
                }
            }

            var cshtmlFiles = new List<string>();
            if (Directory.Exists(viewsDirectory))
            {
                cshtmlFiles.AddRange(Directory.GetFiles(viewsDirectory, "*.cshtml", SearchOption.AllDirectories));
            }
            if (Directory.Exists(areasDirectory))
            {
                cshtmlFiles.AddRange(Directory.GetFiles(areasDirectory, "*.cshtml", SearchOption.AllDirectories));
            }

            if (cshtmlFiles.Count == 0)
            {
                throw new InvalidOperationException($"View route validation could not locate any .cshtml files starting from '{contentRootPath}'.");
            }

            var failures = new List<string>();

            var tagRegex = new Regex(@"<[a-zA-Z0-9]+(?:\s+[^>]+)?>", RegexOptions.Compiled);
            var aspActionRegex = new Regex(@"\basp-action\s*=\s*""([^""]+)""", RegexOptions.Compiled | RegexOptions.IgnoreCase);
            var aspControllerRegex = new Regex(@"\basp-controller\s*=\s*""([^""]+)""", RegexOptions.Compiled | RegexOptions.IgnoreCase);
            var aspAreaRegex = new Regex(@"\basp-area\s*=\s*""([^""]*)""", RegexOptions.Compiled | RegexOptions.IgnoreCase);

            foreach (var filePath in cshtmlFiles)
            {
                var content = File.ReadAllText(filePath);
                var relPath = Path.GetRelativePath(contentRootPath, filePath);

                string defaultArea = "";
                string defaultController = "";

                var areaMatch = Regex.Match(relPath, @"Areas[\\/]([^\\/]+)[\\/]Views[\\/]([^\\/]+)", RegexOptions.IgnoreCase);
                if (areaMatch.Success)
                {
                    defaultArea = areaMatch.Groups[1].Value;
                    defaultController = areaMatch.Groups[2].Value;
                }
                else
                {
                    var viewMatch = Regex.Match(relPath, @"Views[\\/]([^\\/]+)", RegexOptions.IgnoreCase);
                    if (viewMatch.Success)
                    {
                        defaultController = viewMatch.Groups[1].Value;
                    }
                }

                if (string.Equals(defaultController, "Shared", StringComparison.OrdinalIgnoreCase))
                {
                    defaultController = "";
                }

                var matches = tagRegex.Matches(content);
                foreach (Match m in matches)
                {
                    var tag = m.Value;
                    var hasActionAttr = aspActionRegex.IsMatch(tag);
                    var hasControllerAttr = aspControllerRegex.IsMatch(tag);

                    if (!hasActionAttr && !hasControllerAttr)
                    {
                        continue;
                    }

                    var actionMatch = aspActionRegex.Match(tag);
                    var controllerMatch = aspControllerRegex.Match(tag);
                    var areaMatchTag = aspAreaRegex.Match(tag);

                    var action = actionMatch.Success ? actionMatch.Groups[1].Value.Trim() : "Index";
                    var controller = controllerMatch.Success ? controllerMatch.Groups[1].Value.Trim() : defaultController;
                    var area = areaMatchTag.Success ? areaMatchTag.Groups[1].Value.Trim() : defaultArea;

                    // Skip dynamic Razor expressions (e.g. @Model..., @(...) )
                    if (action.Contains('@') || controller.Contains('@') || area.Contains('@'))
                    {
                        continue;
                    }

                    if (string.IsNullOrWhiteSpace(controller))
                    {
                        continue;
                    }

                    var lineNum = content.Substring(0, m.Index).Split('\n').Length;

                    var key = $"{area}|{controller}".ToLowerInvariant();
                    if (!controllers.TryGetValue(key, out var actionSet))
                    {
                        failures.Add($"[{relPath}:{lineNum}] Controller '{controller}' (Area: '{area}') does not exist. Tag: {tag.Trim()}");
                    }
                    else if (!actionSet.Contains(action))
                    {
                        failures.Add($"[{relPath}:{lineNum}] Action '{action}' does not exist on controller '{controller}' (Area: '{area}'). Tag: {tag.Trim()}");
                    }
                }
            }

            if (failures.Count > 0)
            {
                var errorMsg = $"View route validation detected {failures.Count} invalid link(s):\n" + string.Join("\n", failures);
                logger?.LogError(errorMsg);
                throw new InvalidOperationException(errorMsg);
            }

            logger?.LogInformation("View route validation passed: all static view links resolved to valid controller actions.");
        }

        private static Dictionary<string, HashSet<string>> DiscoverControllers()
        {
            var dict = new Dictionary<string, HashSet<string>>(StringComparer.OrdinalIgnoreCase);

            var controllerTypes = typeof(ViewRouteValidator).Assembly.GetTypes()
                .Where(t => typeof(Controller).IsAssignableFrom(t) && !t.IsAbstract);

            foreach (var type in controllerTypes)
            {
                var areaAttr = type.GetCustomAttribute<AreaAttribute>();
                var area = areaAttr?.RouteValue ?? "";

                var controllerName = type.Name;
                if (controllerName.EndsWith("Controller", StringComparison.OrdinalIgnoreCase))
                {
                    controllerName = controllerName.Substring(0, controllerName.Length - "Controller".Length);
                }

                var key = $"{area}|{controllerName}".ToLowerInvariant();
                if (!dict.TryGetValue(key, out var actionSet))
                {
                    actionSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    dict[key] = actionSet;
                }

                var methods = type.GetMethods(BindingFlags.Instance | BindingFlags.Public)
                    .Where(m => !m.IsSpecialName && m.DeclaringType != typeof(Controller) && m.DeclaringType != typeof(object));

                foreach (var method in methods)
                {
                    if (method.GetCustomAttribute<NonActionAttribute>() != null)
                    {
                        continue;
                    }

                    var actionNameAttr = method.GetCustomAttribute<ActionNameAttribute>();
                    var actionName = actionNameAttr != null ? actionNameAttr.Name : method.Name;

                    actionSet.Add(actionName);
                }
            }

            return dict;
        }
    }
}
