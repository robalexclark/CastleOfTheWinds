using CastleOfTheWinds.Runtime;
using System.Reflection;
using System.Reflection.Emit;
using IO = System.IO.File;

namespace CastleOfTheWinds.Recovery;

// Inspect compiled callers so aliases and multiline formatting cannot bypass the source ratchet.
public static class RecoveryBoundarySelfTest
{
    static readonly Dictionary<ushort, OpCode> Codes = typeof(OpCodes).GetFields(BindingFlags.Public | BindingFlags.Static)
        .Where(field => field.FieldType == typeof(OpCode)).Select(field => (OpCode)field.GetValue(null)!)
        .ToDictionary(code => unchecked((ushort)code.Value));

    static bool IsTest(Type? type)
    {
        for (; type != null; type = type.DeclaringType)
            if (type.Namespace == typeof(SelfTest).Namespace &&
                (type.Name.EndsWith("SelfTest", StringComparison.Ordinal) || type.Name == nameof(SelfTestSuites))) return true;
        return false;
    }

    static IEnumerable<MethodBase> Calls(MethodBase method)
    {
        byte[]? body = method.GetMethodBody()?.GetILAsByteArray();
        if (body == null) yield break;
        for (int offset = 0; offset < body.Length;)
        {
            ushort value = body[offset++];
            if (value == 0xfe) value = (ushort)(0xfe00 | body[offset++]);
            if (!Codes.TryGetValue(value, out var code)) throw new InvalidDataException("Unknown IL opcode.");
            if (code.OperandType == OperandType.InlineMethod)
                yield return method.Module.ResolveMethod(BitConverter.ToInt32(body, offset),
                    method.DeclaringType?.GetGenericArguments(), method.IsGenericMethod ? method.GetGenericArguments() : null)
                    ?? throw new InvalidDataException("Unresolved compiled method reference.");
            offset += code.OperandType switch
            {
                OperandType.InlineNone => 0,
                OperandType.ShortInlineBrTarget or OperandType.ShortInlineI or OperandType.ShortInlineVar => 1,
                OperandType.InlineVar => 2,
                OperandType.InlineI8 or OperandType.InlineR => 8,
                OperandType.InlineSwitch => checked(4 + BitConverter.ToInt32(body, offset) * 4),
                _ => 4
            };
            if (offset > body.Length) throw new InvalidDataException("Truncated IL operand.");
        }
    }

    static string? Restricted(MethodBase target)
    {
        Type? owner = target.DeclaringType;
        if (owner == typeof(Assembly) && target.Name.StartsWith("GetManifestResource", StringComparison.Ordinal)) return "embedded-resource";
        if (owner == typeof(RecoveryEvidenceAccess) && target.Name == nameof(RecoveryEvidenceAccess.Open)) return "evidence-access";
        if (owner == typeof(File) && (target.Name.StartsWith("Read", StringComparison.Ordinal) || target.Name.StartsWith("Open", StringComparison.Ordinal))) return "filesystem-read";
        if (owner == typeof(FileInfo) && (target.Name.StartsWith("Open", StringComparison.Ordinal) || target.Name.StartsWith("Read", StringComparison.Ordinal))) return "filesystem-read";
        if (owner == typeof(FileStream) && target.IsConstructor) return "filesystem-read";
        if (owner == typeof(StreamReader) && target.IsConstructor && target.GetParameters().FirstOrDefault()?.ParameterType == typeof(string)) return "filesystem-read";
        return IsTest(owner) ? "test-helper" : null;
    }

    static bool Allowed(MethodBase caller, MethodBase target, string kind)
    {
        Type? owner = caller.DeclaringType;
        Type[] parameters = caller.GetParameters().Select(parameter => parameter.ParameterType).ToArray();
        if (caller.IsGenericMethod) return false;
        return kind switch
        {
            "filesystem-read" => owner == typeof(NeImage) && caller.IsConstructor && parameters.SequenceEqual(new[] { typeof(string) }) &&
                target.DeclaringType == typeof(File) && target.Name == nameof(File.ReadAllBytes) ||
                owner == typeof(NeImage) && caller.Name == nameof(NeImage.IsGameFile) &&
                target.DeclaringType == typeof(File) && target.Name == nameof(File.ReadAllBytes) ||
                owner?.FullName == "Program" && caller.Name == "<Main>$" &&
                target.DeclaringType == typeof(File) && target.Name == nameof(File.ReadAllLines) ||
                owner == typeof(HighScoreStore) && parameters.Length == 0 &&
                target.DeclaringType == typeof(FileStream) && target.IsConstructor &&
                (caller.Name == "Read" && target.GetParameters().Select(p=>p.ParameterType).SequenceEqual(new[] { typeof(string),typeof(FileMode),typeof(FileAccess),typeof(FileShare) }) ||
                 caller.Name == "CanWrite" && target.GetParameters().Select(p=>p.ParameterType).SequenceEqual(new[] { typeof(string),typeof(FileMode),typeof(FileAccess),typeof(FileShare),typeof(int),typeof(FileOptions) })),
            "embedded-resource" => owner == typeof(RecoveryEvidenceAccess) && caller.Name == nameof(RecoveryEvidenceAccess.Open) &&
                parameters.SequenceEqual(new[] { typeof(string) }) && target.Name == nameof(Assembly.GetManifestResourceStream),
            // recovery-debt: e2-scene-composition; these are the three pre-existing scene reads.
            "evidence-access" => owner == typeof(EpisodeTwoSceneGraphicsRecovery) &&
                (caller.Name == "ReadFixture" && parameters.SequenceEqual(new[] { typeof(NeImage), typeof(ushort) }) ||
                 caller.Name is "ReadGeneratedFixture" or "ReadGeneratedTerrainFixture" && parameters.SequenceEqual(new[] { typeof(NeImage) })),
            "test-helper" => owner?.FullName == "Program" && caller.Name == "<Main>$" &&
                (target.DeclaringType == typeof(SelfTest) && target.Name is nameof(SelfTest.Run) or nameof(SelfTest.List) ||
                 target.DeclaringType == typeof(RecoveryBoundarySelfTest) && target.Name == nameof(CheckProductionCalls)) ||
                owner == typeof(TurnStepDriver) && caller.Name == nameof(TurnStepDriver.Step) &&
                (target.DeclaringType == typeof(OpeningSessionSelfTest) &&
                 target.Name == nameof(OpeningSessionSelfTest.CreateCleanStartFloorSession) ||
                 target.DeclaringType == typeof(NativeLocalHeapExperimentSelfTest) &&
                 target.Name is nameof(NativeLocalHeapExperimentSelfTest.InitStep) or nameof(NativeLocalHeapExperimentSelfTest.Step) or nameof(NativeLocalHeapExperimentSelfTest.HandleStep) or nameof(NativeLocalHeapExperimentSelfTest.LifecycleStep) or nameof(NativeLocalHeapExperimentSelfTest.LockStep) or nameof(NativeLocalHeapExperimentSelfTest.ReallocStep)),
            _ => false
        };
    }

    static string[] Violations(MethodBase method)
    {
        var counts = new Dictionary<string, int>();
        var violations = new List<string>();
        foreach (var target in Calls(method))
        {
            string? kind = Restricted(target);
            if (kind == null) continue;
            string edge = kind + ":" + target.DeclaringType?.FullName + "." + target.Name;
            counts.TryGetValue(edge, out int count); counts[edge] = count + 1;
            if (!Allowed(method, target, kind) || count != 0)
                violations.Add($"{method.DeclaringType?.FullName}.{method.Name} -> {edge}");
        }
        return violations.ToArray();
    }

    public static void CheckProductionCalls()
    {
        var violations = new List<string>();
        const BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
        foreach (Type type in typeof(SelfTest).Assembly.GetTypes().Where(type => !IsTest(type)))
        {
            var methods = type.GetMethods(flags).Cast<MethodBase>().Concat(type.GetConstructors(flags));
            if (type.TypeInitializer != null) methods = methods.Append(type.TypeInitializer);
            foreach (var method in methods.Distinct()) violations.AddRange(Violations(method));
        }
        if (violations.Count != 0)
            throw new InvalidDataException("Unregistered compiled evidence/input access:\n" + string.Join("\n", violations));
        Console.WriteLine("PASS compiled production evidence boundary: executable input, native score-store input and registered legacy scene reads only.");
    }

    // These probes are inspected, never executed; the alias deliberately bypasses a File.Read source pattern.
    static byte[] FileProbe() => IO.ReadAllBytes("must-not-be-read");
    static Stream? ResourceProbe() => typeof(SelfTest).Assembly.GetManifestResourceStream("must-not-be-read");

    public static void Run()
    {
        const BindingFlags flags = BindingFlags.Static | BindingFlags.NonPublic;
        foreach (string name in new[] { nameof(FileProbe), nameof(ResourceProbe) })
            if (Violations(typeof(RecoveryBoundarySelfTest).GetMethod(name, flags)!).Length != 1)
                throw new InvalidDataException("Compiled evidence boundary failed to detect a probe.");
        CheckProductionCalls();
    }
}
