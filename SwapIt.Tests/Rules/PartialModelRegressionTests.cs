using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using Xunit;

namespace SwapIt.Tests.Rules
{
    public class PartialModelRegressionTests
    {
        [Fact]
        public void AllPartialCalls_MustNotHaveImplicitModelMismatch()
        {
            var plDirectory = FindSwapItPlDirectory();
            Assert.True(Directory.Exists(plDirectory), $"SwapIt.PL directory not found from {AppDomain.CurrentDomain.BaseDirectory}");

            var cshtmlFiles = Directory.GetFiles(plDirectory, "*.cshtml", SearchOption.AllDirectories);
            Assert.NotEmpty(cshtmlFiles);

            var viewModels = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
            foreach (var file in cshtmlFiles)
            {
                var content = File.ReadAllText(file);
                var match = Regex.Match(content, @"(?m)^\s*@model\s+([^\r\n]+)");
                viewModels[file] = match.Success ? match.Groups[1].Value.Trim() : null;
            }

            var failures = new List<string>();

            foreach (var file in cshtmlFiles)
            {
                var content = File.ReadAllText(file);
                var callingModel = viewModels[file];
                var relPath = Path.GetRelativePath(plDirectory, file);

                // 1. Check Html.Partial / PartialAsync / RenderPartialAsync
                var partialMatches = Regex.Matches(content, @"Html\.(?:Render)?Partial(?:Async)?\s*\(\s*[""']([^""']+)[""'](?:\s*,\s*([^,)\r\n]+(?:\([^)]*\))?[^,)\r\n]*))?");
                foreach (Match m in partialMatches)
                {
                    var target = m.Groups[1].Value.Trim();
                    var hasModelArg = m.Groups[2].Success && !string.IsNullOrWhiteSpace(m.Groups[2].Value);
                    CheckPartialCall(plDirectory, file, relPath, target, hasModelArg, callingModel, viewModels, failures);
                }

                // 2. Check <partial name="..." ... />
                var tagMatches = Regex.Matches(content, @"<partial\s+([^>]+)/?>", RegexOptions.IgnoreCase | RegexOptions.Singleline);
                foreach (Match m in tagMatches)
                {
                    var tagContent = m.Groups[1].Value;
                    var nameMatch = Regex.Match(tagContent, @"name=[""']([^""']+)[""']", RegexOptions.IgnoreCase);
                    if (!nameMatch.Success) continue;

                    var target = nameMatch.Groups[1].Value.Trim();
                    var hasModelAttr = Regex.IsMatch(tagContent, @"\b(?:model|for)=[""']([^""']+)[""']", RegexOptions.IgnoreCase);
                    CheckPartialCall(plDirectory, file, relPath, target, hasModelAttr, callingModel, viewModels, failures);
                }
            }

            Assert.True(failures.Count == 0,
                $"Found {failures.Count} partial call(s) with model mismatch bugs:\n" + string.Join("\n", failures));
        }

        private static void CheckPartialCall(
            string plDirectory,
            string callingFilePath,
            string callingRelPath,
            string target,
            bool hasModelArg,
            string? callingModel,
            Dictionary<string, string?> viewModels,
            List<string> failures)
        {
            var resolvedFile = ResolvePartial(plDirectory, callingFilePath, target);
            if (resolvedFile == null)
            {
                failures.Add($"[Unresolved Partial] {callingRelPath} -> '{target}' does not exist on disk.");
                return;
            }

            if (!viewModels.TryGetValue(resolvedFile, out var targetModel) || string.IsNullOrWhiteSpace(targetModel))
            {
                // Target partial declares no @model (or dynamic), so any or no model is accepted
                return;
            }

            // Target declares @model
            if (!hasModelArg)
            {
                // No model passed: Razor passes calling page's model
                if (string.IsNullOrWhiteSpace(callingModel))
                {
                    failures.Add($"[Missing Model] {callingRelPath} renders partial '{target}' without a model, but '{target}' expects '{targetModel}' and calling view has no @model.");
                }
                else if (!string.Equals(callingModel.TrimEnd('?'), targetModel.TrimEnd('?'), StringComparison.OrdinalIgnoreCase))
                {
                    failures.Add($"[Model Mismatch] {callingRelPath} (model: {callingModel}) renders partial '{target}' without a model, but '{target}' requires incompatible @model '{targetModel}'.");
                }
            }
        }

        private static string? ResolvePartial(string plDirectory, string callingFile, string partialName)
        {
            var pName = partialName.EndsWith(".cshtml", StringComparison.OrdinalIgnoreCase) ? partialName : partialName + ".cshtml";
            var callingDir = Path.GetDirectoryName(callingFile)!;

            if (partialName.StartsWith("~/") || partialName.StartsWith("/"))
            {
                var clean = partialName.TrimStart('~', '/');
                if (!clean.EndsWith(".cshtml", StringComparison.OrdinalIgnoreCase)) clean += ".cshtml";
                var abs = Path.Combine(plDirectory, clean);
                return File.Exists(abs) ? abs : null;
            }

            // 1. Same directory
            var candidate1 = Path.Combine(callingDir, pName);
            if (File.Exists(candidate1)) return candidate1;

            // 2. Area Shared
            var relCallingDir = Path.GetRelativePath(plDirectory, callingDir).Replace('\\', '/');
            if (relCallingDir.StartsWith("Areas/", StringComparison.OrdinalIgnoreCase))
            {
                var parts = relCallingDir.Split('/');
                var areaName = parts[1];
                var candidate2 = Path.Combine(plDirectory, "Areas", areaName, "Views", "Shared", pName);
                if (File.Exists(candidate2)) return candidate2;
            }

            // 3. Views/Shared
            var candidate3 = Path.Combine(plDirectory, "Views", "Shared", pName);
            if (File.Exists(candidate3)) return candidate3;

            return null;
        }

        private static string FindSwapItPlDirectory()
        {
            var dir = new DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory);
            while (dir != null)
            {
                var target = Path.Combine(dir.FullName, "SwapIt.PL");
                if (Directory.Exists(target))
                {
                    return target;
                }
                dir = dir.Parent;
            }

            // Fallback to relative to current working directory
            var current = Path.Combine(Directory.GetCurrentDirectory(), "SwapIt.PL");
            if (Directory.Exists(current))
            {
                return current;
            }

            return Path.Combine(Directory.GetCurrentDirectory(), "..", "SwapIt.PL");
        }
    }
}
