extern alias ModAssembly;

using System.Reflection;
using System.Runtime.Loader;
using System.Text;
using System.Text.RegularExpressions;
using ModAssembly::AnkiSpireLinkSts2.Mod.Sts2;

namespace AnkiSpireLinkSts2.Core.Tests.Safety;

public class RuntimeContractTests
{
    static RuntimeContractTests()
    {
        AssemblyLoadContext.Default.Resolving += (_, assemblyName) => LoadAssemblyFromKnownSts2Paths(assemblyName.Name);
    }

    [Fact]
    public void HarmonyPatchTargetsStillMatchLiveSts2MethodContracts()
    {
        Assembly sts2 = LoadReferencedAssembly("sts2");
        Type creatureType = RequiredType(sts2, "MegaCrit.Sts2.Core.Entities.Creatures.Creature");
        Type cardModelType = RequiredType(sts2, "MegaCrit.Sts2.Core.Models.CardModel");
        Type nCardPlayType = RequiredType(sts2, "MegaCrit.Sts2.Core.Nodes.Combat.NCardPlay");

        MethodInfo tryManualPlay = RequiredInstanceMethod(cardModelType, "TryManualPlay", creatureType);
        MethodInfo tryPlayCard = RequiredInstanceMethod(nCardPlayType, "TryPlayCard", creatureType);
        MethodInfo cancelPlayCard = RequiredInstanceMethod(nCardPlayType, "CancelPlayCard");
        PropertyInfo? uiCardProperty = nCardPlayType.GetProperty(
            "Card",
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

        Assert.Equal(typeof(bool), tryManualPlay.ReturnType);
        Assert.Equal(typeof(void), tryPlayCard.ReturnType);
        Assert.Equal(typeof(void), cancelPlayCard.ReturnType);
        Assert.NotNull(uiCardProperty);
        Assert.Equal(cardModelType, uiCardProperty!.PropertyType);
    }

    [Fact]
    public void CombatHookOverridesStillMatchLiveSts2HookContracts()
    {
        Type hookType = typeof(AnkiCombatHookModel);

        AssertMethod(
            hookType,
            "ModifyCardPlayCount",
            "System.Int32",
            "MegaCrit.Sts2.Core.Models.CardModel",
            "MegaCrit.Sts2.Core.Entities.Creatures.Creature",
            "System.Int32");
        AssertMethod(
            hookType,
            "AfterCardPlayed",
            "System.Threading.Tasks.Task",
            "MegaCrit.Sts2.Core.GameActions.Multiplayer.PlayerChoiceContext",
            "MegaCrit.Sts2.Core.Entities.Cards.CardPlay");
        AssertMethod(
            hookType,
            "AfterTurnEnd",
            "System.Threading.Tasks.Task",
            "MegaCrit.Sts2.Core.GameActions.Multiplayer.PlayerChoiceContext",
            "MegaCrit.Sts2.Core.Combat.CombatSide");
        AssertMethod(
            hookType,
            "AfterCombatEnd",
            "System.Threading.Tasks.Task",
            "MegaCrit.Sts2.Core.Rooms.CombatRoom");
    }

    [Fact]
    public void NativeRepeatCardEffectsUseTheSameCardPlayCountHook()
    {
        Assembly sts2 = LoadReferencedAssembly("sts2");
        Type cardModelType = RequiredType(sts2, "MegaCrit.Sts2.Core.Models.CardModel");
        Type creatureType = RequiredType(sts2, "MegaCrit.Sts2.Core.Entities.Creatures.Creature");
        Type echoFormPowerType = RequiredType(sts2, "MegaCrit.Sts2.Core.Models.Powers.EchoFormPower");
        Type burstPowerType = RequiredType(sts2, "MegaCrit.Sts2.Core.Models.Powers.BurstPower");
        Type duplicationPowerType = RequiredType(sts2, "MegaCrit.Sts2.Core.Models.Powers.DuplicationPower");

        Assert.Equal(
            echoFormPowerType,
            RequiredInstanceMethod(echoFormPowerType, "ModifyCardPlayCount", cardModelType, creatureType, typeof(int)).DeclaringType);
        Assert.Equal(
            burstPowerType,
            RequiredInstanceMethod(burstPowerType, "ModifyCardPlayCount", cardModelType, creatureType, typeof(int)).DeclaringType);
        Assert.Equal(
            duplicationPowerType,
            RequiredInstanceMethod(duplicationPowerType, "ModifyCardPlayCount", cardModelType, creatureType, typeof(int)).DeclaringType);
    }

    [Fact]
    public void RewardStatusPowerIconPathsExistInInstalledBaseLibPayload()
    {
        Type powerType = typeof(AnkiRewardSummaryPower);
        AnkiRewardSummaryPower power = new();
        string? packedIconPath = power.CustomPackedIconPath;
        string? bigIconPath = power.CustomBigIconPath;

        Assert.NotNull(packedIconPath);
        Assert.NotNull(bigIconPath);

        string baseLibPck = Path.Combine(InstalledBaseLibRoot(), "BaseLib", "BaseLib.pck");
        string pckStrings = Encoding.UTF8.GetString(File.ReadAllBytes(baseLibPck));

        Assert.Contains($"res://{packedIconPath}", pckStrings, StringComparison.Ordinal);
        Assert.Contains($"res://{bigIconPath}", pckStrings, StringComparison.Ordinal);
    }

    [Fact]
    public void CompiledConfigVisibleIfConditionsResolveToBooleanMembers()
    {
        Type uiConfigType = RequiredModType("AnkiSpireLinkSts2.Mod.Sts2.AnkiSpireLinkUiConfig");
        List<string> failures = new();

        IEnumerable<(string OwnerName, IEnumerable<CustomAttributeData> Attributes)> owners = uiConfigType
            .GetProperties(BindingFlags.Static | BindingFlags.Public | BindingFlags.DeclaredOnly)
            .Select(property => (property.Name, property.CustomAttributes))
            .Concat(uiConfigType
                .GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.DeclaredOnly)
                .Select(method => (method.Name, method.CustomAttributes)));

        foreach ((string ownerName, IEnumerable<CustomAttributeData> attributes) in owners)
        {
            foreach (CustomAttributeData attribute in attributes.Where(IsConfigVisibleIfAttribute))
            {
                string conditionName = RequiredStringConstructorArgument(attribute, ownerName);
                MemberInfo? condition = uiConfigType
                    .GetMember(conditionName, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)
                    .SingleOrDefault();

                if (condition is MethodInfo method)
                {
                    if (method.ReturnType != typeof(bool) || method.GetParameters().Length != 0)
                    {
                        failures.Add($"{ownerName}: {conditionName} must be a parameterless bool method.");
                    }
                }
                else if (condition is PropertyInfo conditionProperty)
                {
                    if (conditionProperty.PropertyType != typeof(bool))
                    {
                        failures.Add($"{ownerName}: {conditionName} must be a bool property.");
                    }
                }
                else
                {
                    failures.Add($"{ownerName}: visibility condition {conditionName} was not found.");
                }
            }
        }

        Assert.Empty(failures);
    }

    [Fact]
    public void AnkiConnectionButtonsAreHiddenOnRewardOnlyRecommendedPageButVisibleInDiagnostics()
    {
        Type uiConfigType = RequiredModType("AnkiSpireLinkSts2.Mod.Sts2.AnkiSpireLinkUiConfig");
        MethodInfo visibility = uiConfigType.GetMethod(
            "IsRecommendedAnkiReviewOrDiagnosticsSettingsVisible",
            BindingFlags.Static | BindingFlags.NonPublic)
            ?? throw new MissingMethodException(uiConfigType.FullName, "IsRecommendedAnkiReviewOrDiagnosticsSettingsVisible");

        SetEnumStaticProperty(uiConfigType, "SettingsPage", "Recommended");
        SetEnumStaticProperty(uiConfigType, "TriggerMode", "RewardOnly");
        Assert.False((bool)visibility.Invoke(null, null)!);

        SetEnumStaticProperty(uiConfigType, "TriggerMode", "AnkiReview");
        Assert.True((bool)visibility.Invoke(null, null)!);

        SetEnumStaticProperty(uiConfigType, "SettingsPage", "Diagnostics");
        SetEnumStaticProperty(uiConfigType, "TriggerMode", "RewardOnly");
        Assert.True((bool)visibility.Invoke(null, null)!);

        Assert.Equal(
            "IsRecommendedAnkiReviewOrDiagnosticsSettingsVisible",
            ConfigVisibleIfConditionName(uiConfigType, "RefreshAnkiDeckList"));
        Assert.Equal(
            "IsRecommendedAnkiReviewOrDiagnosticsSettingsVisible",
            ConfigVisibleIfConditionName(uiConfigType, "TestAnkiConnect"));
    }

    [Fact]
    public void RecommendedPageSummaryShowsOnlyTheActiveModeRewards()
    {
        Type uiConfigType = RequiredModType("AnkiSpireLinkSts2.Mod.Sts2.AnkiSpireLinkUiConfig");

        SetEnumStaticProperty(uiConfigType, "SettingsPage", "Recommended");
        SetEnumStaticProperty(uiConfigType, "TriggerMode", "RewardOnly");
        SetEnumStaticProperty(uiConfigType, "RewardOnlyMode", "CardBurst");
        string rewardOnlySummary = StaticStringPropertyValue(uiConfigType, "CurrentSettingsSummary");

        Assert.Contains("当前模式：仅奖励", rewardOnlySummary, StringComparison.Ordinal);
        Assert.Contains("仅奖励：牌效爆发", rewardOnlySummary, StringComparison.Ordinal);
        Assert.DoesNotContain("Good：", rewardOnlySummary, StringComparison.Ordinal);
        Assert.DoesNotContain("Easy：", rewardOnlySummary, StringComparison.Ordinal);

        SetEnumStaticProperty(uiConfigType, "TriggerMode", "AnkiReview");
        string ankiSummary = StaticStringPropertyValue(uiConfigType, "CurrentSettingsSummary");

        Assert.Contains("当前模式：Anki 答题", ankiSummary, StringComparison.Ordinal);
        Assert.Contains("Good：", ankiSummary, StringComparison.Ordinal);
        Assert.Contains("Easy：", ankiSummary, StringComparison.Ordinal);
        Assert.DoesNotContain("仅奖励：牌效爆发", ankiSummary, StringComparison.Ordinal);
    }

    [Fact]
    public void AdvancedSettingsToggleControlsExpertMenuVisibilityAtRuntime()
    {
        Type uiConfigType = RequiredModType("AnkiSpireLinkSts2.Mod.Sts2.AnkiSpireLinkUiConfig");
        MethodInfo relicWeightsVisibility = RequiredStaticBoolMethod(uiConfigType, "IsRelicsWeightedRelicModeAdvancedVisible");
        MethodInfo relicIdVisibility = RequiredStaticBoolMethod(uiConfigType, "IsRelicsRelicIdFilterAdvancedVisible");
        MethodInfo ankiPollingVisibility = RequiredStaticBoolMethod(uiConfigType, "IsDiagnosticsAnkiReviewAdvancedSettingsVisible");
        MethodInfo windowFocusVisibility = RequiredStaticBoolMethod(uiConfigType, "IsDiagnosticsWindowFocusAdvancedSettingsVisible");

        SetEnumStaticProperty(uiConfigType, "SettingsPage", "Relics");
        SetEnumStaticProperty(uiConfigType, "RelicRewardMode", "WeightedRandom");
        SetBoolStaticProperty(uiConfigType, "ShowAdvancedSettings", false);
        Assert.False((bool)relicWeightsVisibility.Invoke(null, null)!);
        Assert.False((bool)relicIdVisibility.Invoke(null, null)!);

        SetBoolStaticProperty(uiConfigType, "ShowAdvancedSettings", true);
        Assert.True((bool)relicWeightsVisibility.Invoke(null, null)!);
        Assert.True((bool)relicIdVisibility.Invoke(null, null)!);

        SetEnumStaticProperty(uiConfigType, "RelicRewardMode", "Disabled");
        Assert.False((bool)relicWeightsVisibility.Invoke(null, null)!);
        Assert.False((bool)relicIdVisibility.Invoke(null, null)!);

        SetEnumStaticProperty(uiConfigType, "SettingsPage", "Diagnostics");
        SetEnumStaticProperty(uiConfigType, "TriggerMode", "AnkiReview");
        SetBoolStaticProperty(uiConfigType, "ShowAdvancedSettings", false);
        Assert.False((bool)ankiPollingVisibility.Invoke(null, null)!);
        Assert.False((bool)windowFocusVisibility.Invoke(null, null)!);

        SetBoolStaticProperty(uiConfigType, "ShowAdvancedSettings", true);
        Assert.True((bool)ankiPollingVisibility.Invoke(null, null)!);
        Assert.True((bool)windowFocusVisibility.Invoke(null, null)!);
    }

    [Fact]
    public void AnkiCustomRewardMenuUsesDedicatedControlsInsteadOfSharedDynamicSliders()
    {
        Type uiConfigType = RequiredModType("AnkiSpireLinkSts2.Mod.Sts2.AnkiSpireLinkUiConfig");

        Assert.Null(uiConfigType.GetProperty("CustomAnkiRewardEditorEase", BindingFlags.Static | BindingFlags.Public));
        Assert.Null(uiConfigType.GetProperty("CustomAnkiRewardBlock", BindingFlags.Static | BindingFlags.Public));

        foreach (string ease in new[] { "Again", "Hard", "Good", "Easy" })
        {
            Assert.NotNull(uiConfigType.GetProperty($"CustomAnki{ease}RewardBlock", BindingFlags.Static | BindingFlags.Public));
            Assert.NotNull(uiConfigType.GetProperty($"CustomAnki{ease}RewardDraw", BindingFlags.Static | BindingFlags.Public));
            Assert.NotNull(uiConfigType.GetProperty($"Anki{ease}RelicChancePercent", BindingFlags.Static | BindingFlags.Public));
            Assert.Equal(
                $"IsRewardsCustomAnki{ease}SettingsVisible",
                ConfigVisibleIfConditionNameForProperty(uiConfigType, $"CustomAnki{ease}RewardBlock"));
            Assert.Equal(
                $"IsRewardsAnki{ease}SettingsVisible",
                ConfigVisibleIfConditionNameForProperty(uiConfigType, $"Anki{ease}RelicChancePercent"));
        }
    }

    [Fact]
    public void CompiledConfigMenuControlsHaveChineseLocalizationKeys()
    {
        Type uiConfigType = RequiredModType("AnkiSpireLinkSts2.Mod.Sts2.AnkiSpireLinkUiConfig");
        IReadOnlySet<string> localizationKeys = ChineseSettingsUiKeys();
        List<string> missing = new();

        foreach (PropertyInfo property in uiConfigType.GetProperties(BindingFlags.Static | BindingFlags.Public | BindingFlags.DeclaredOnly))
        {
            AssertLocalizationKey(localizationKeys, $"{ConfigKeyPrefix}-{ToLocalizationSlug(property.Name)}.title", missing);

            foreach (CustomAttributeData section in property.CustomAttributes.Where(IsConfigSectionAttribute))
            {
                string sectionName = RequiredStringConstructorArgument(section, property.Name);
                AssertLocalizationKey(localizationKeys, $"{ConfigKeyPrefix}-{ToLocalizationSlug(sectionName)}.title", missing);
            }

            if (property.PropertyType.IsEnum)
            {
                foreach (string enumName in Enum.GetNames(property.PropertyType))
                {
                    AssertLocalizationKey(localizationKeys, $"{ConfigKeyPrefix}-{ToLocalizationSlug(property.Name)}.{enumName}", missing);
                }
            }
        }

        foreach (MethodInfo method in uiConfigType.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.DeclaredOnly))
        {
            CustomAttributeData? button = method.CustomAttributes.SingleOrDefault(IsConfigButtonAttribute);
            if (button is null)
            {
                continue;
            }

            AssertLocalizationKey(localizationKeys, $"{ConfigKeyPrefix}-{ToLocalizationSlug(method.Name)}.title", missing);
            string buttonName = RequiredStringConstructorArgument(button, method.Name);
            AssertLocalizationKey(localizationKeys, $"{ConfigKeyPrefix}-{ToLocalizationSlug(buttonName)}.title", missing);
        }

        Assert.Empty(missing);
    }

    private static Assembly LoadReferencedAssembly(string assemblyName)
    {
        Assembly? loaded = AppDomain.CurrentDomain
            .GetAssemblies()
            .FirstOrDefault(assembly => string.Equals(assembly.GetName().Name, assemblyName, StringComparison.Ordinal));
        if (loaded is not null)
        {
            return loaded;
        }

        AssemblyName referencedAssemblyName = typeof(AnkiSpireLinkSts2Main)
            .Assembly
            .GetReferencedAssemblies()
            .Single(reference => string.Equals(reference.Name, assemblyName, StringComparison.Ordinal));
        return LoadAssemblyFromKnownSts2Paths(referencedAssemblyName.Name)
            ?? Assembly.Load(referencedAssemblyName);
    }

    private static Type RequiredType(Assembly assembly, string fullName) =>
        assembly.GetType(fullName, throwOnError: true)!;

    private static Type RequiredModType(string fullName) =>
        typeof(AnkiSpireLinkSts2Main).Assembly.GetType(fullName, throwOnError: true)!;

    private const string ConfigKeyPrefix = "ANKISPIRELINKSTS2";

    private static IReadOnlySet<string> ChineseSettingsUiKeys()
    {
        Type localizationType = RequiredModType("AnkiSpireLinkSts2.Mod.Sts2.AnkiSpireLinkUiLocalization");
        FieldInfo field = localizationType.GetField(
            "ChineseSettingsUi",
            BindingFlags.Static | BindingFlags.NonPublic)
            ?? throw new MissingFieldException(localizationType.FullName, "ChineseSettingsUi");

        object value = field.GetValue(null) ?? throw new InvalidOperationException("ChineseSettingsUi is null.");
        return value is Dictionary<string, string> dictionary
            ? dictionary.Keys.ToHashSet(StringComparer.Ordinal)
            : throw new InvalidOperationException("ChineseSettingsUi has an unexpected runtime type.");
    }

    private static bool IsConfigVisibleIfAttribute(CustomAttributeData attribute) =>
        attribute.AttributeType.Name == "ConfigVisibleIfAttribute";

    private static bool IsConfigSectionAttribute(CustomAttributeData attribute) =>
        attribute.AttributeType.Name == "ConfigSectionAttribute";

    private static bool IsConfigButtonAttribute(CustomAttributeData attribute) =>
        attribute.AttributeType.Name == "ConfigButtonAttribute";

    private static string RequiredStringConstructorArgument(CustomAttributeData attribute, string ownerName)
    {
        object? value = attribute.ConstructorArguments.Count > 0
            ? attribute.ConstructorArguments[0].Value
            : null;

        return value as string
            ?? throw new InvalidOperationException($"{ownerName}: {attribute.AttributeType.Name} must have a string constructor argument.");
    }

    private static void SetEnumStaticProperty(Type type, string propertyName, string enumName)
    {
        PropertyInfo property = type.GetProperty(
            propertyName,
            BindingFlags.Static | BindingFlags.Public)
            ?? throw new MissingMemberException(type.FullName, propertyName);
        property.SetValue(null, Enum.Parse(property.PropertyType, enumName));
    }

    private static void SetBoolStaticProperty(Type type, string propertyName, bool value)
    {
        PropertyInfo property = type.GetProperty(
            propertyName,
            BindingFlags.Static | BindingFlags.Public)
            ?? throw new MissingMemberException(type.FullName, propertyName);
        Assert.Equal(typeof(bool), property.PropertyType);
        property.SetValue(null, value);
    }

    private static string StaticStringPropertyValue(Type type, string propertyName)
    {
        PropertyInfo property = type.GetProperty(
            propertyName,
            BindingFlags.Static | BindingFlags.Public)
            ?? throw new MissingMemberException(type.FullName, propertyName);
        Assert.Equal(typeof(string), property.PropertyType);
        return (string)(property.GetValue(null) ?? "");
    }

    private static MethodInfo RequiredStaticBoolMethod(Type type, string name)
    {
        MethodInfo method = type.GetMethod(
            name,
            BindingFlags.Static | BindingFlags.NonPublic)
            ?? throw new MissingMethodException(type.FullName, name);
        Assert.Equal(typeof(bool), method.ReturnType);
        Assert.Empty(method.GetParameters());
        return method;
    }

    private static string ConfigVisibleIfConditionName(Type type, string methodName)
    {
        MethodInfo method = type.GetMethod(
            methodName,
            BindingFlags.Static | BindingFlags.Public)
            ?? throw new MissingMethodException(type.FullName, methodName);
        CustomAttributeData attribute = method.CustomAttributes.Single(IsConfigVisibleIfAttribute);
        return RequiredStringConstructorArgument(attribute, methodName);
    }

    private static string ConfigVisibleIfConditionNameForProperty(Type type, string propertyName)
    {
        PropertyInfo property = type.GetProperty(
            propertyName,
            BindingFlags.Static | BindingFlags.Public)
            ?? throw new MissingMemberException(type.FullName, propertyName);
        CustomAttributeData attribute = property.CustomAttributes.Single(IsConfigVisibleIfAttribute);
        return RequiredStringConstructorArgument(attribute, propertyName);
    }

    private static string ToLocalizationSlug(string value)
    {
        string withWordBreaks = Regex.Replace(value.Trim(), "([a-z0-9])([A-Z])", "$1_$2");
        string normalized = Regex.Replace(withWordBreaks, "[^A-Za-z0-9]+", "_");
        string collapsed = Regex.Replace(normalized, "_+", "_").Trim('_');
        return collapsed.ToUpperInvariant();
    }

    private static void AssertLocalizationKey(
        IReadOnlySet<string> localizationKeys,
        string expectedKey,
        List<string> missing)
    {
        if (!localizationKeys.Contains(expectedKey))
        {
            missing.Add(expectedKey);
        }
    }

    private static MethodInfo RequiredInstanceMethod(Type type, string name, params Type[] parameterTypes) =>
        type.GetMethod(
            name,
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
            binder: null,
            types: parameterTypes,
            modifiers: null) ?? throw new MissingMethodException(type.FullName, name);

    private static void AssertMethod(Type type, string name, string returnType, params string[] parameterTypes)
    {
        List<MethodInfo> matches = type.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
            .Where(candidate => candidate.Name == name
                && candidate.GetParameters().Select(parameter => parameter.ParameterType.FullName).SequenceEqual(parameterTypes))
            .ToList();

        Assert.True(matches.Count == 1, $"Expected one {name} overload with ({string.Join(", ", parameterTypes)}), found {matches.Count}. Available: {AvailableSignatures(type, name)}");

        Assert.Equal(returnType, matches[0].ReturnType.FullName);
    }

    private static string AvailableSignatures(Type type, string name) =>
        string.Join(
            " | ",
            type.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                .Where(candidate => candidate.Name == name)
                .Select(candidate => $"{candidate.ReturnType.FullName} {candidate.Name}({string.Join(", ", candidate.GetParameters().Select(parameter => parameter.ParameterType.FullName))})"));

    private static string InstalledBaseLibRoot()
    {
        string modAssemblyDirectory = Path.GetDirectoryName(typeof(AnkiSpireLinkSts2Main).Assembly.Location)!;
        string? directory = modAssemblyDirectory;
        while (!string.IsNullOrWhiteSpace(directory))
        {
            string candidate = Path.Combine(directory, "BaseLib");
            if (File.Exists(Path.Combine(candidate, "BaseLib.dll")))
            {
                return directory;
            }

            directory = Path.GetDirectoryName(directory);
        }

        string macCandidate = Path.Combine(MacSteamGameRoot(), "Contents", "MacOS", "mods");
        if (File.Exists(Path.Combine(macCandidate, "BaseLib", "BaseLib.dll")))
        {
            return macCandidate;
        }

        throw new DirectoryNotFoundException("Could not locate installed BaseLib next to the STS2 mods folder.");
    }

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
