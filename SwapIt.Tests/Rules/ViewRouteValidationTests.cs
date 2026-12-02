using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Xunit;

namespace SwapIt.Tests.Rules
{
    public class ViewRouteValidationTests
    {
        [Fact]
        public void AllViewLinks_MustResolveToExistingControllerAndAction()
        {
            var plDirectory = FindSwapItPlDirectory();
            Assert.True(Directory.Exists(plDirectory), $"SwapIt.PL directory not found from {AppDomain.CurrentDomain.BaseDirectory}");

            var controllers = DiscoverControllers(plDirectory);
            Assert.NotEmpty(controllers);

            var viewsDirectory = Path.Combine(plDirectory, "Views");
            var areasDirectory = Path.Combine(plDirectory, "Areas");

            var cshtmlFiles = new List<string>();
            if (Directory.Exists(viewsDirectory))
            {
                cshtmlFiles.AddRange(Directory.GetFiles(viewsDirectory, "*.cshtml", SearchOption.AllDirectories));
            }
            if (Directory.Exists(areasDirectory))
            {
                cshtmlFiles.AddRange(Directory.GetFiles(areasDirectory, "*.cshtml", SearchOption.AllDirectories));
            }
            Assert.NotEmpty(cshtmlFiles);

            var failures = new List<string>();

            var tagRegex = new Regex(@"<[a-zA-Z0-9]+(?:\s+[^>]+)?>", RegexOptions.Compiled);
            var aspActionRegex = new Regex(@"\basp-action\s*=\s*""([^""]+)""", RegexOptions.Compiled | RegexOptions.IgnoreCase);
            var aspControllerRegex = new Regex(@"\basp-controller\s*=\s*""([^""]+)""", RegexOptions.Compiled | RegexOptions.IgnoreCase);
            var aspAreaRegex = new Regex(@"\basp-area\s*=\s*""([^""]*)""", RegexOptions.Compiled | RegexOptions.IgnoreCase);

            foreach (var filePath in cshtmlFiles)
            {
                var content = File.ReadAllText(filePath);
                var relPath = Path.GetRelativePath(plDirectory, filePath);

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
                        failures.Add($"[{relPath}:{lineNum}] Target controller '{controller}' (Area: '{area}') does not exist. Tag: {tag.Trim()}");
                    }
                    else if (!actionSet.Contains(action))
                    {
                        failures.Add($"[{relPath}:{lineNum}] Target action '{action}' does not exist on controller '{controller}' (Area: '{area}'). Tag: {tag.Trim()}");
                    }
                }
            }

            Assert.True(failures.Count == 0,
                $"Found {failures.Count} invalid view link(s) that point to non-existent controller or action:\n" + string.Join("\n", failures));
        }

        private static Dictionary<string, HashSet<string>> DiscoverControllers(string plDirectory)
        {
            var dict = new Dictionary<string, HashSet<string>>(StringComparer.OrdinalIgnoreCase);

            var rootControllers = Path.Combine(plDirectory, "Controllers");
            var adminControllers = Path.Combine(plDirectory, "Areas", "Admin", "Controllers");

            ParseControllerFolder(rootControllers, "", dict);
            ParseControllerFolder(adminControllers, "Admin", dict);

            return dict;
        }

        private static void ParseControllerFolder(string folderPath, string area, Dictionary<string, HashSet<string>> dict)
        {
            if (!Directory.Exists(folderPath)) return;

            var csFiles = Directory.GetFiles(folderPath, "*Controller.cs", SearchOption.TopDirectoryOnly);
            foreach (var file in csFiles)
            {
                var baseName = Path.GetFileNameWithoutExtension(file);
                if (baseName.Equals("BaseController", StringComparison.OrdinalIgnoreCase) ||
                    baseName.Equals("AdminBaseController", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                var controllerName = baseName.EndsWith("Controller", StringComparison.OrdinalIgnoreCase)
                    ? baseName.Substring(0, baseName.Length - "Controller".Length)
                    : baseName;

                var key = $"{area}|{controllerName}".ToLowerInvariant();
                if (!dict.TryGetValue(key, out var actionSet))
                {
                    actionSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    dict[key] = actionSet;
                }

                var lines = File.ReadAllLines(file);
                for (int i = 0; i < lines.Length; i++)
                {
                    var line = lines[i];

                    // Match public action methods: public [async] [Task<]IActionResult[>] ActionName(...)
                    var actionMatch = Regex.Match(line, @"public\s+(?:async\s+)?(?:Task<)?I?Action(?:Result)?>?\s+([A-Za-z0-9_]+)\s*\(");
                    if (actionMatch.Success)
                    {
                        var actionName = actionMatch.Groups[1].Value;

                        // Check preceding lines for [ActionName("...")] or [NonAction]
                        bool isNonAction = false;
                        for (int j = Math.Max(0, i - 4); j < i; j++)
                        {
                            if (Regex.IsMatch(lines[j], @"\[NonAction\]", RegexOptions.IgnoreCase))
                            {
                                isNonAction = true;
                                break;
                            }
                            var anMatch = Regex.Match(lines[j], @"\[ActionName\s*\(\s*""([^""]+)""\s*\)\]", RegexOptions.IgnoreCase);
                            if (anMatch.Success)
                            {
                                actionName = anMatch.Groups[1].Value;
                            }
                        }

                        if (!isNonAction)
                        {
                            actionSet.Add(actionName);
                        }
                    }
                }
            }
        }

        private static string FindSwapItPlDirectory()
        {
            var current = AppDomain.CurrentDomain.BaseDirectory;
            while (!string.IsNullOrEmpty(current))
            {
                var candidate = Path.Combine(current, "SwapIt.PL");
                if (Directory.Exists(candidate))
                {
                    return candidate;
                }

                var parent = Directory.GetParent(current);
                if (parent == null) break;
                current = parent.FullName;
            }

            return string.Empty;
        }
    }
}
