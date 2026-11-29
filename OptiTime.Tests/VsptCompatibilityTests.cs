using System;
using System.IO;
using System.Reflection;
using System.Reflection.Emit;
using Xunit;

namespace OptiTime.Tests;

[Collection("OptiTimeModLifecycle")]
public sealed class VsptCompatibilityTests : IDisposable
{
    public void Dispose()
    {
        VsptCompatibility.Reset();
    }

    [Fact]
    public void DetectReportsNoVsptOnVanillaEngine()
    {
        Assert.False(VsptCompatibility.Detect(null));
        Assert.False(VsptCompatibility.IsPatchedEngine);
        Assert.False(VsptCompatibility.IsModLoaded);
        Assert.False(VsptCompatibility.IsDetected);
    }

    [Theory]
    [InlineData("VsRtx.Engine.RtxSeams")]
    [InlineData("VsRtx.Engine.RtxHookVersion")]
    [InlineData("VsRtx.Engine.RtxPlatformSites")]
    public void HasPatchedEngineTypesDetectsKnownVsRtxMarkers(string markerTypeName)
    {
        Assembly dynamicAssembly = BuildAssemblyWithType(markerTypeName);

        Assert.True(VsptCompatibility.HasPatchedEngineTypes(dynamicAssembly));
    }

    [Fact]
    public void HasPatchedEngineTypesReturnsFalseForUnrelatedOrNullAssembly()
    {
        Assembly unrelatedAssembly = BuildAssemblyWithType("Example.VanillaMarker");

        Assert.False(VsptCompatibility.HasPatchedEngineTypes(null));
        Assert.False(VsptCompatibility.HasPatchedEngineTypes(unrelatedAssembly));
    }

    [Fact]
    public void ShadowOptimizationIsReadyOnVanilla()
    {
        Assert.True(ShadowOptimization.IsReady);
    }

    [Fact]
    public void ApplyVsptPolicyGuardsShadersRunsBeforeSaveAndCatchesFailures()
    {
        string source = File.ReadAllText(Path.Combine(FindRepositoryRoot(), "Core", "OptiTimeMod.cs"));

        int assets = source.IndexOf("public override void AssetsLoaded", StringComparison.Ordinal);
        int vsptAssets = source.IndexOf("if (vsptHostDetected)", assets, StringComparison.Ordinal);
        int optAssets = source.IndexOf("ApplyOptimumShaderPolicy(clientApi);", assets, StringComparison.Ordinal);
        Assert.True(vsptAssets > assets && vsptAssets < optAssets, "VSPT shader policy must run before Optimum's in AssetsLoaded.");

        int clientStart = source.IndexOf("public override void StartClientSide", StringComparison.Ordinal);
        int vsptGate = source.IndexOf("ApplyVsptPolicy(api);", clientStart, StringComparison.Ordinal);
        int firstSave = source.IndexOf("config.Save(api);", clientStart, StringComparison.Ordinal);
        int firstHarmony = source.IndexOf("new Harmony(", clientStart, StringComparison.Ordinal);
        Assert.True(vsptGate > clientStart && vsptGate < firstSave && vsptGate < firstHarmony);

        string policy = Section(source, "private void ApplyVsptPolicy", "private void ApplyOptimumPolicy");
        Assert.Contains("catch (Exception ex)", policy);
        Assert.Contains("ForceOffForSession(nameof(OptiTimeConfig.ShaderOptimizations)", policy);
        Assert.Contains("ForceOffForSession(nameof(OptiTimeConfig.BlurOptimizationEnabled)", policy);
        Assert.DoesNotContain(".Save(", policy);
        Assert.DoesNotContain("SetOptimization(", policy);
    }

    private static Assembly BuildAssemblyWithType(string fullTypeName)
    {
        var name = new AssemblyName("VsptCompatProbe_" + Guid.NewGuid().ToString("N"));
        AssemblyBuilder assembly = AssemblyBuilder.DefineDynamicAssembly(name, AssemblyBuilderAccess.Run);
        ModuleBuilder module = assembly.DefineDynamicModule("Main");
        TypeBuilder type = module.DefineType(fullTypeName, TypeAttributes.Public | TypeAttributes.Class);
        type.CreateType();
        return assembly;
    }

    private static string Section(string source, string start, string end)
    {
        int from = source.IndexOf(start, StringComparison.Ordinal);
        int to = source.IndexOf(end, from, StringComparison.Ordinal);
        Assert.True(from >= 0 && to > from, $"Could not find {start}");
        return source.Substring(from, to - from);
    }

    private static string FindRepositoryRoot()
    {
        DirectoryInfo directory = new(AppContext.BaseDirectory);
        while (directory != null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "OptiTime.csproj")))
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }

        throw new DirectoryNotFoundException("Could not find the OptiTime repository root.");
    }
}
