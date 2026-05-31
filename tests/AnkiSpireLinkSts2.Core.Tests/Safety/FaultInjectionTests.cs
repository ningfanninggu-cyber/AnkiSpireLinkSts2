extern alias ModAssembly;

using System.Reflection;
using System.Runtime.Loader;
using System.Text.Json;
using ModAssembly::AnkiSpireLinkSts2.Mod.Sts2;

namespace AnkiSpireLinkSts2.Core.Tests.Safety;

public class FaultInjectionTests
{
    static FaultInjectionTests()
    {
        AssemblyLoadContext.Default.Resolving += (_, assemblyName) => LoadAssemblyFromKnownSts2Paths(assemblyName.Name);
    }

    [Fact]
    public void MalformedConfigIsBackedUpAndReplacedWithReadableDefaults()
    {
        string directory = Path.Combine(Path.GetTempPath(), "AnkiSpireLinkSts2-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        string path = Path.Combine(directory, "AnkiSpireLinkSts2.config");
        File.WriteAllText(path, "{ this is not valid json");

        InvokeConfigLoad(path, _ => null);

        using JsonDocument repaired = JsonDocument.Parse(File.ReadAllText(path));
        JsonElement root = repaired.RootElement;
        Assert.Equal("AnkiReview", root.GetProperty("TriggerMode").GetString());
        Assert.Equal("", root.GetProperty("DeckName").GetString());
        Assert.Equal(0, root.GetProperty("InitialCardWaitTimeoutSeconds").GetInt32());
        Assert.Equal(4, root.GetProperty("ConfigSchemaVersion").GetInt32());
        Assert.Equal(8, root.GetProperty("AnkiReviewRelicChancePercent").GetInt32());
        Assert.Equal(8, root.GetProperty("AnkiAgainRelicChancePercent").GetInt32());
        Assert.Equal(8, root.GetProperty("AnkiHardRelicChancePercent").GetInt32());
        Assert.Equal(8, root.GetProperty("AnkiGoodRelicChancePercent").GetInt32());
        Assert.Equal(8, root.GetProperty("AnkiEasyRelicChancePercent").GetInt32());
        Assert.Equal(8, root.GetProperty("RewardOnlyLightPracticeRelicChancePercent").GetInt32());
        AssertNoLegacyConfigProperties(root);

        string backup = Assert.Single(Directory.GetFiles(directory, "AnkiSpireLinkSts2.config.invalid-*"));
        Assert.Equal("{ this is not valid json", File.ReadAllText(backup));
    }

    [Fact]
    public void LegacyConfigFieldsAreMigratedAndRewrittenCleanly()
    {
        string directory = Path.Combine(Path.GetTempPath(), "AnkiSpireLinkSts2-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        string path = Path.Combine(directory, "AnkiSpireLinkSts2.config");
        File.WriteAllText(path, """
            {
              "RewardOnlyEase": "Easy",
              "RelicChanceMultiplierPercent": 250,
              "RandomRelicChancePercent": 9,
              "AnkiReviewRelicChancePercent": -1,
              "RewardOnlyRelicChancePercent": 42,
              "RewardOnlyLightPracticeRelicChancePercent": -1,
              "RewardOnlyStableResourcesRelicChancePercent": 12,
              "RewardOnlyCardBurstRelicChancePercent": -1,
              "RewardOnlyTreasureRushRelicChancePercent": -1,
              "RewardOnlyCustomRelicChancePercent": 77,
              "CardEffectMode": "NumericMultiplier"
            }
            """);

        object config = InvokeConfigLoad(path, _ => null);

        Assert.Equal(4, GetConfigProperty<int>(config, "ConfigSchemaVersion"));
        Assert.Equal(9, GetConfigProperty<int>(config, "AnkiReviewRelicChancePercent"));
        Assert.Equal(9, GetConfigProperty<int>(config, "AnkiAgainRelicChancePercent"));
        Assert.Equal(9, GetConfigProperty<int>(config, "AnkiHardRelicChancePercent"));
        Assert.Equal(9, GetConfigProperty<int>(config, "AnkiGoodRelicChancePercent"));
        Assert.Equal(9, GetConfigProperty<int>(config, "AnkiEasyRelicChancePercent"));
        Assert.Equal(42, GetConfigProperty<int>(config, "RewardOnlyLightPracticeRelicChancePercent"));
        Assert.Equal(12, GetConfigProperty<int>(config, "RewardOnlyStableResourcesRelicChancePercent"));
        Assert.Equal(42, GetConfigProperty<int>(config, "RewardOnlyCardBurstRelicChancePercent"));
        Assert.Equal(42, GetConfigProperty<int>(config, "RewardOnlyTreasureRushRelicChancePercent"));
        Assert.Equal(77, GetConfigProperty<int>(config, "RewardOnlyCustomRelicChancePercent"));

        using JsonDocument rewritten = JsonDocument.Parse(File.ReadAllText(path));
        JsonElement root = rewritten.RootElement;
        Assert.Equal(4, root.GetProperty("ConfigSchemaVersion").GetInt32());
        Assert.Equal(9, root.GetProperty("AnkiReviewRelicChancePercent").GetInt32());
        Assert.Equal(9, root.GetProperty("AnkiAgainRelicChancePercent").GetInt32());
        Assert.Equal(9, root.GetProperty("AnkiHardRelicChancePercent").GetInt32());
        Assert.Equal(9, root.GetProperty("AnkiGoodRelicChancePercent").GetInt32());
        Assert.Equal(9, root.GetProperty("AnkiEasyRelicChancePercent").GetInt32());
        Assert.Equal(42, root.GetProperty("RewardOnlyLightPracticeRelicChancePercent").GetInt32());
        Assert.Equal(12, root.GetProperty("RewardOnlyStableResourcesRelicChancePercent").GetInt32());
        Assert.Equal(42, root.GetProperty("RewardOnlyCardBurstRelicChancePercent").GetInt32());
        Assert.Equal(42, root.GetProperty("RewardOnlyTreasureRushRelicChancePercent").GetInt32());
        Assert.Equal(77, root.GetProperty("RewardOnlyCustomRelicChancePercent").GetInt32());
        AssertNoLegacyConfigProperties(root);
    }

    [Fact]
    public void EnvironmentDeckOverrideCannotReintroduceNullOrWhitespace()
    {
        string directory = Path.Combine(Path.GetTempPath(), "AnkiSpireLinkSts2-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        string path = Path.Combine(directory, "AnkiSpireLinkSts2.config");
        File.WriteAllText(path, """
            {
              "DeckName": null,
              "InitialCardWaitTimeoutSeconds": 0
            }
            """);

        object config = InvokeConfigLoad(path, variable => variable == "ANKI_SPIRE_LINK_STS2_DECK" ? "   " : null);

        Assert.Equal("", GetConfigProperty<string>(config, "DeckName"));
        Assert.Equal(0, GetConfigProperty<int>(config, "InitialCardWaitTimeoutSeconds"));
    }

    [Fact]
    public void WindowsFocusScriptNormalizesExeProcessNamesBeforeGetProcessLookup()
    {
        Type controllerType = ModType("AnkiSpireLinkSts2.Mod.Sts2.DesktopApplicationController");
        MethodInfo method = controllerType.GetMethod("WindowsFocusScript", BindingFlags.NonPublic | BindingFlags.Static)!;

        string script = (string)method.Invoke(null, ["Anki O'Hara", "anki.exe"])!;

        Assert.Contains("AppActivate('Anki O''Hara')", script, StringComparison.Ordinal);
        Assert.Contains("Get-Process -Name 'anki'", script, StringComparison.Ordinal);
        Assert.DoesNotContain("Get-Process -Name 'anki.exe'", script, StringComparison.OrdinalIgnoreCase);
    }

    private static object InvokeConfigLoad(string path, Func<string, string?> environment)
    {
        Type configType = ModType("AnkiSpireLinkSts2.Mod.Sts2.AnkiSpireLinkConfig");
        MethodInfo load = configType.GetMethod(
            "Load",
            BindingFlags.NonPublic | BindingFlags.Static,
            binder: null,
            types: [typeof(string), typeof(Func<string, string?>)],
            modifiers: null)!;
        return load.Invoke(null, [path, environment])!;
    }

    private static T GetConfigProperty<T>(object config, string propertyName) =>
        (T)config.GetType().GetProperty(propertyName)!.GetValue(config)!;

    private static void AssertNoLegacyConfigProperties(JsonElement root)
    {
        Assert.False(root.TryGetProperty("RewardOnlyEase", out _));
        Assert.False(root.TryGetProperty("RandomRelicChancePercent", out _));
        Assert.False(root.TryGetProperty("RelicChanceMultiplierPercent", out _));
        Assert.False(root.TryGetProperty("RewardOnlyRelicChancePercent", out _));
        Assert.False(root.TryGetProperty("CardEffectMode", out _));
    }

    private static Type ModType(string fullName) =>
        typeof(AnkiSpireLinkSts2Main).Assembly.GetType(fullName, throwOnError: true)!;

    private static Assembly? LoadAssemblyFromKnownSts2Paths(string? assemblyName)
    {
        if (string.IsNullOrWhiteSpace(assemblyName))
        {
            return null;
        }

        foreach (string candidate in KnownAssemblyCandidates(assemblyName))
        {
            if (File.Exists(candidate))
            {
                return AssemblyLoadContext.Default.LoadFromAssemblyPath(candidate);
            }
        }

        return null;
    }

    private static IEnumerable<string> KnownAssemblyCandidates(string assemblyName)
    {
        string macGameRoot = MacSteamGameRoot();
        yield return Path.Combine(macGameRoot, "Contents", "Resources", "data_sts2_macos_arm64", $"{assemblyName}.dll");
        yield return Path.Combine(macGameRoot, "Contents", "Resources", "data_sts2_macos_x86_64", $"{assemblyName}.dll");
        yield return Path.Combine(macGameRoot, "Contents", "MacOS", "mods", assemblyName, $"{assemblyName}.dll");
        yield return Path.Combine(MacSteamGameDirectory(), "mods", assemblyName, $"{assemblyName}.dll");
    }

    private static string MacSteamGameRoot()
        => Path.Combine(MacSteamGameDirectory(), "SlayTheSpire2.app");

    private static string MacSteamGameDirectory()
        => Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
            "Library",
            "Application Support",
            "Steam",
            "steamapps",
            "common",
            "Slay the Spire 2");
}
