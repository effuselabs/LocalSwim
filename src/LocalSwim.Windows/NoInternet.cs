using System.Runtime.InteropServices;

namespace LocalSwim.Windows;

/// <summary>
/// Windows Firewall rules that keep LocalSwim's own programs off every network. Adding them needs an administrator, so
/// LocalSwim.Setup does that. Checking them doesn't, and LocalSwim won't work without them.
/// Connections inside this computer still work, because Windows Firewall doesn't filter them.
/// </summary>
public static class NoInternet
{
    private const int In = 1, Out = 2, Block = 0, AllProfiles = 0x7FFFFFFF, AnyProtocol = 256, SetByCompany = 1;
    private static readonly int[] Networks = [1, 2, 4]; // Domain, private and public.

    /// <summary>The programs that belong to LocalSwim in this folder. The downloader is left out on purpose.</summary>
    public static IReadOnlyList<string> ProgramsIn(string folder) =>
    [
        Path.Combine(folder, "LocalSwim.exe"), Path.Combine(folder, "localswim-controller.exe"),
        Path.Combine(folder, "localswim-watchdog.exe"), Path.Combine(folder, "engine", "llama-server.exe"),
    ];

    /// <summary>Null when every program is blocked. Otherwise what is wrong, in words for the person.</summary>
    public static string? Problem(IEnumerable<string> programs)
    {
        try
        {
            var policy = Policy();
            foreach (var network in Networks)
                if (!(bool)policy.FirewallEnabled[network]) return "Windows Firewall is turned off, so nothing keeps LocalSwim off the internet.";
            if ((int)policy.LocalPolicyModifyState == SetByCompany) return "Your organization's settings make Windows Firewall ignore LocalSwim's rules.";
            foreach (var program in programs)
                foreach (var direction in new[] { Out, In })
                    if (!IsBlocked(policy, Path.GetFullPath(program), direction)) return "LocalSwim's internet access is not blocked yet.";
            return null;
        }
        catch (Exception e) when (e is COMException or UnauthorizedAccessException or InvalidOperationException)
        {
            return $"Windows Firewall could not be checked: {e.Message}";
        }
    }

    /// <summary>Needs an administrator.</summary>
    public static void Add(IEnumerable<string> programs)
    {
        var policy = Policy();
        foreach (var program in programs.Select(Path.GetFullPath))
            foreach (var direction in new[] { Out, In })
            {
                Remove(policy, NameOf(program, direction));
                dynamic rule = Create("HNetCfg.FWRule");
                rule.Name = NameOf(program, direction);
                rule.Description = "LocalSwim works without the internet. This rule makes sure of it.";
                rule.Grouping = "LocalSwim";
                rule.ApplicationName = program;
                rule.Protocol = AnyProtocol;
                rule.Direction = direction;
                rule.Action = Block;
                rule.Profiles = AllProfiles;
                rule.Enabled = true;
                policy.Rules.Add(rule);
            }
    }

    /// <summary>Needs an administrator.</summary>
    public static void Remove(IEnumerable<string> programs)
    {
        var policy = Policy();
        foreach (var program in programs.Select(Path.GetFullPath))
            foreach (var direction in new[] { Out, In }) Remove(policy, NameOf(program, direction));
    }

    private static string NameOf(string program, int direction) => $"LocalSwim: {(direction == Out ? "nothing out" : "nothing in")}, {program.ToLowerInvariant()}";

    private static void Remove(dynamic policy, string name)
    {
        while (Find(policy, name) is not null) policy.Rules.Remove(name); // The same name can be there twice.
    }

    private static bool IsBlocked(dynamic policy, string program, int direction)
    {
        var rule = Find(policy, NameOf(program, direction));
        return rule is not null && (bool)rule.Enabled && (int)rule.Action == Block && (int)rule.Direction == direction
            && (int)rule.Profiles == AllProfiles && (int)rule.Protocol == AnyProtocol
            && string.Equals((string)rule.ApplicationName, program, StringComparison.OrdinalIgnoreCase)
            && (string)rule.RemoteAddresses == "*" && (string)rule.LocalAddresses == "*" && (string)rule.InterfaceTypes == "All";
    }

    private static dynamic? Find(dynamic policy, string name)
    {
        try { return policy.Rules.Item(name); }
        catch (FileNotFoundException) { return null; }
    }

    private static dynamic Policy() => Create("HNetCfg.FwPolicy2");

    private static object Create(string name) =>
        Activator.CreateInstance(Type.GetTypeFromProgID(name) ?? throw new InvalidOperationException("Windows Firewall is not available."))!;
}
