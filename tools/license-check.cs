#!/usr/bin/env dotnet
// Licenstjek: afviser NuGet-pakker (også transitive), som ikke er gratis/open source.
// Kør efter "dotnet restore":  dotnet run tools/license-check.cs
// Undtagelser skrives i tools/license-exceptions.json som
//   { "Pakke/1.2.3": { "license": "<præcis licens som tjekket viser>", "reason": "begrundelse" } }
// En undtagelse gælder kun den version og den licens. Ændres en af dem, fejler tjekket igen.
// "dotnet run tools/license-check.cs --self-test" tester fortolkningen af licensudtryk.
#:property PublishAot=false
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Xml.Linq;

string[] allowed =
[
    "MIT", "MIT-0", "Apache-2.0", "BSD-2-Clause", "BSD-3-Clause", "0BSD", "ISC", "Zlib",
    "PostgreSQL", "MS-PL", "Unlicense", "MPL-2.0", "BSL-1.0", "CC0-1.0", "Python-2.0", "X11",
];

// Ældre pakker angiver kun en URL. Tilføj kun URL'er, hvor licensen er verificeret.
var knownLicenseUrls = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
{
    ["https://github.com/dotnet/corefx/blob/master/LICENSE.TXT"] = "MIT",
    ["https://github.com/dotnet/runtime/blob/main/LICENSE.TXT"] = "MIT",
};

var root = Directory.GetCurrentDirectory();
var exceptionsFile = Path.Combine(root, "tools", "license-exceptions.json");
var exceptions = File.Exists(exceptionsFile)
    ? JsonSerializer.Deserialize<Dictionary<string, LicenseException>>(File.ReadAllText(exceptionsFile),
        new JsonSerializerOptions { PropertyNameCaseInsensitive = true })!
    : [];

if (args.Contains("--self-test"))
    return SelfTest();

var assetsFiles = new[] { "src", "tests" }
    .Select(d => Path.Combine(root, d))
    .Where(Directory.Exists)
    .SelectMany(d => Directory.EnumerateFiles(d, "project.assets.json", SearchOption.AllDirectories))
    .ToList();

if (assetsFiles.Count == 0)
{
    Console.Error.WriteLine("Ingen project.assets.json fundet. Kør 'dotnet restore' først.");
    return 2;
}

var packages = new SortedDictionary<string, (string Id, string Version, string Folder)>(StringComparer.OrdinalIgnoreCase);
foreach (var file in assetsFiles)
{
    using var doc = JsonDocument.Parse(File.ReadAllText(file));
    var folder = doc.RootElement.GetProperty("packageFolders").EnumerateObject().First().Name;
    foreach (var lib in doc.RootElement.GetProperty("libraries").EnumerateObject())
    {
        if (lib.Value.GetProperty("type").GetString() != "package") continue;
        var parts = lib.Name.Split('/');
        packages[lib.Name] = (parts[0], parts[1], Path.Combine(folder, lib.Value.GetProperty("path").GetString()!));
    }
}

var failures = new List<string>();
foreach (var (key, (id, version, folder)) in packages)
{
    var license = ReadLicense(folder, id);
    var ok = license is not null && IsAllowed(license);
    if (!ok && license is not null && exceptions.TryGetValue(key, out var ex) && ex.License == license)
    {
        Console.WriteLine($"UNDTAGET  {key,-70} {license}  ({ex.Reason})");
        continue;
    }
    Console.WriteLine($"{(ok ? "OK      " : "AFVIST  ")}  {key,-70} {license ?? "ukendt licens"}");
    if (!ok) failures.Add($"{key}: {license ?? "ukendt licens"}");
}

Console.WriteLine();
if (failures.Count > 0)
{
    Console.Error.WriteLine($"Licenstjek fejlede for {failures.Count} pakke(r):");
    failures.ForEach(f => Console.Error.WriteLine("  " + f));
    return 1;
}
Console.WriteLine($"Licenstjek OK: {packages.Count} pakker.");
return 0;

bool IsAllowed(string expression)
{
    // Bevidst simpel og streng SPDX-fortolkning:
    //   "A", "A OR B" (én skal være tilladt), "A AND B" (alle skal være tilladt), "A WITH undtagelse".
    // Parenteser eller blandet AND/OR afvises, så forrangsregler aldrig kan give et falsk OK.
    // Sådanne pakker må i stedet godkendes manuelt i license-exceptions.json.
    var expr = expression.Trim();
    if (expr.Length == 0 || expr.Contains('(') || expr.Contains(')')) return false;
    var hasOr = Regex.IsMatch(expr, @"\sOR\s", RegexOptions.IgnoreCase);
    var hasAnd = Regex.IsMatch(expr, @"\sAND\s", RegexOptions.IgnoreCase);
    if (hasOr && hasAnd) return false;

    var terms = Regex.Split(expr, hasOr ? @"\s+OR\s+" : @"\s+AND\s+", RegexOptions.IgnoreCase)
        .Select(t => Regex.Replace(t.Trim(), @"\s+WITH\s+\S+$", "", RegexOptions.IgnoreCase))
        .Select(t => allowed.Contains(t, StringComparer.OrdinalIgnoreCase));
    return hasOr ? terms.Any(x => x) : terms.All(x => x);
}

int SelfTest()
{
    (string Expr, bool Expected)[] cases =
    [
        ("MIT", true), ("Apache-2.0", true), ("mit", true), ("PostgreSQL", true),
        ("MIT OR GPL-3.0-only", true), ("GPL-3.0-only OR MIT", true),
        ("MIT AND BSD-3-Clause", true), ("MIT AND GPL-3.0-only", false),
        ("Apache-2.0 WITH LLVM-exception", true),
        ("GPL-3.0-only", false), ("LicenseRef-Proprietary", false), ("", false),
        ("GPL-3.0-only AND (MIT OR Apache-2.0)", false),
        ("GPL-3.0-only AND MIT OR Apache-2.0", false),
        ("(MIT)", false), ("licenseUrl: https://example.com/eula", false),
        ("BUSL-1.1", false), ("SSPL-1.0", false),
    ];
    var bad = cases.Where(c => IsAllowed(c.Expr) != c.Expected).ToList();
    bad.ForEach(c => Console.Error.WriteLine($"FEJL: '{c.Expr}' gav {!c.Expected}, forventet {c.Expected}"));
    Console.WriteLine(bad.Count == 0 ? $"Selvtest OK: {cases.Length} tilfælde." : $"Selvtest fejlede: {bad.Count}.");
    return bad.Count == 0 ? 0 : 1;
}

string? ReadLicense(string folder, string id)
{
    var nuspec = Directory.Exists(folder)
        ? Directory.EnumerateFiles(folder, "*.nuspec").FirstOrDefault()
        : null;
    if (nuspec is null) return null;

    var meta = XDocument.Load(nuspec).Root?.Elements().FirstOrDefault(e => e.Name.LocalName == "metadata");
    var license = meta?.Elements().FirstOrDefault(e => e.Name.LocalName == "license");
    if (license is not null && (string?)license.Attribute("type") == "expression")
        return license.Value.Trim();

    var url = meta?.Elements().FirstOrDefault(e => e.Name.LocalName == "licenseUrl")?.Value.Trim();
    if (url is null) return null;

    var m = Regex.Match(url, @"^https?://licenses\.nuget\.org/(.+)$");
    if (m.Success) return Uri.UnescapeDataString(m.Groups[1].Value);
    return knownLicenseUrls.TryGetValue(url, out var spdx) ? spdx : $"licenseUrl: {url}";
}

sealed record LicenseException(string License, string Reason);
