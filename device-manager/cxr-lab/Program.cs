using System.Collections.Immutable;

namespace RGRV101DC.CxrLab;

// This is a logical protocol harness. It deliberately does not claim to implement
// the proprietary JNI Caps byte encoding or the native authentication challenge.
internal enum ClientState { Disconnected = 0, Connecting = 1, Authorized = 2 }

internal enum CapsKind { Void, Int32, UInt32, Int64, UInt64, Float, Double, String, Binary, Object }

internal sealed record CapsValue(CapsKind Kind, object? Value)
{
    public static CapsValue U32(uint value) => new(CapsKind.UInt32, value);
    public static CapsValue I32(int value) => new(CapsKind.Int32, value);
    public static CapsValue Text(string value) => new(CapsKind.String, value);
}

internal sealed record CapsMessage(ImmutableArray<CapsValue> Values)
{
    public static CapsMessage Of(params CapsValue[] values) => new(values.ToImmutableArray());
}

internal sealed record AuthResponse(uint Command, uint Major, uint Minor, int Result)
{
    public const uint CommandId = 0x1005;

    public CapsMessage ToCaps() => CapsMessage.Of(
        CapsValue.U32(Command), CapsValue.U32(Major),
        CapsValue.U32(Minor), CapsValue.I32(Result));

    public static AuthResponse ParseLogical(CapsMessage message)
    {
        if (message.Values.Length != 4 ||
            message.Values[0] is not { Kind: CapsKind.UInt32, Value: uint command } ||
            message.Values[1] is not { Kind: CapsKind.UInt32, Value: uint major } ||
            message.Values[2] is not { Kind: CapsKind.UInt32, Value: uint minor } ||
            message.Values[3] is not { Kind: CapsKind.Int32, Value: int result })
            throw new InvalidDataException("Auth response has an unexpected logical Caps shape.");
        return new AuthResponse(command, major, minor, result);
    }
}

internal sealed record SdpService(Guid Uuid, string? Name = null);

internal static class RfcommAnalysis
{
    private static readonly HashSet<Guid> KnownNonCxrProfiles =
    [
        Guid.Parse("0000111e-0000-1000-8000-00805f9b34fb"), // Hands-Free
        Guid.Parse("00001105-0000-1000-8000-00805f9b34fb"), // OBEX Object Push
        Guid.Parse("00000000-deca-fade-deca-deafdecacaff")  // documented MFI listener
    ];

    public static Guid? FindSingleVendorCandidate(IEnumerable<SdpService> services)
    {
        var candidates = services
            .Where(s => !KnownNonCxrProfiles.Contains(s.Uuid))
            .Select(s => s.Uuid)
            .Distinct()
            .ToArray();
        return candidates.Length == 1 ? candidates[0] : null;
    }

    public static bool IsCandidatePresent(Guid candidate, IEnumerable<SdpService> services) =>
        services.Any(s => s.Uuid == candidate);
}

internal sealed class LoopbackCxrPeer(AuthResponse response)
{
    public ValueTask<CapsMessage> AuthenticateAsync(Guid requestedServiceRecord)
    {
        // The simulator validates the state/response contract only. No radio,
        // Bluetooth socket, device credential, or real glasses are involved.
        _ = requestedServiceRecord;
        return ValueTask.FromResult(response.ToCaps());
    }
}

internal sealed class CxrClientSimulator
{
    public const uint ProtocolMajor = 1;
    public const uint ProtocolMinor = 4;
    public ClientState State { get; private set; } = ClientState.Disconnected;
    public string? Failure { get; private set; }

    public async Task<bool> ConnectAsync(
        Guid selectedService,
        IReadOnlyCollection<SdpService> discoveredServices,
        LoopbackCxrPeer peer)
    {
        State = ClientState.Disconnected;
        Failure = null;

        if (!RfcommAnalysis.IsCandidatePresent(selectedService, discoveredServices))
            return Fail("Selected RFCOMM service UUID is not present in current SDP discovery.");

        State = ClientState.Connecting;
        var logicalCaps = await peer.AuthenticateAsync(selectedService);
        var response = AuthResponse.ParseLogical(logicalCaps);

        if (response.Command != AuthResponse.CommandId)
            return Fail("Unexpected CXR auth response command.");
        if (response.Major != ProtocolMajor || response.Minor != ProtocolMinor)
            return Fail($"Protocol version mismatch: peer={response.Major}.{response.Minor} expected={ProtocolMajor}.{ProtocolMinor}.");
        if (response.Result != 0)
            return Fail(response.Result switch
            {
                -1 => "Peer rejected protocol major version.",
                -3 => "Peer reports no service record.",
                -4 => "Peer reports service record mismatch.",
                -6 => "Peer rejected connection (already connected or unavailable).",
                _ => $"Peer rejected authentication with result {response.Result}."
            });

        State = ClientState.Authorized;
        return true;
    }

    private bool Fail(string reason)
    {
        State = ClientState.Disconnected;
        Failure = reason;
        return false;
    }
}

internal static class Program
{
    private static int _passed;
    private static int _failed;

    private static void Check(string name, bool condition, string? detail = null)
    {
        if (condition)
        {
            _passed++;
            Console.WriteLine($"PASS  {name}");
        }
        else
        {
            _failed++;
            Console.WriteLine($"FAIL  {name}: {detail ?? "condition false"}");
        }
    }

    public static async Task<int> Main()
    {
        var cxrCandidate = Guid.Parse("ba114955-ab6e-4571-b9c5-6ca31a396104");
        var staleCachedCandidate = Guid.Parse("6b44d044-c83a-4261-8548-73196e960491");
        var services = new[]
        {
            new SdpService(Guid.Parse("0000111e-0000-1000-8000-00805f9b34fb"), "Hands-Free"),
            new SdpService(Guid.Parse("00001105-0000-1000-8000-00805f9b34fb"), "OBEX Object Push"),
            new SdpService(cxrCandidate),
            new SdpService(Guid.Parse("00000000-deca-fade-deca-deafdecacaff"), "MFI listener")
        };

        Console.WriteLine("RGRV101DC — CXR logical loopback lab (no Bluetooth hardware)");
        var inferred = RfcommAnalysis.FindSingleVendorCandidate(services);
        Check("single non-standard SDP service is isolated", inferred == cxrCandidate,
            $"candidate={inferred?.ToString() ?? "none"}");
        Check("stale cached 9301 UUID is rejected against current SDP",
            !RfcommAnalysis.IsCandidatePresent(staleCachedCandidate, services));

        var success = new CxrClientSimulator();
        var ok = await success.ConnectAsync(cxrCandidate, services,
            new LoopbackCxrPeer(new AuthResponse(AuthResponse.CommandId, 1, 4, 0)));
        Check("CXR auth success transitions to Authorized", ok && success.State == ClientState.Authorized);

        var versionFail = new CxrClientSimulator();
        var versionOk = await versionFail.ConnectAsync(cxrCandidate, services,
            new LoopbackCxrPeer(new AuthResponse(AuthResponse.CommandId, 2, 0, 0)));
        Check("protocol version mismatch is rejected", !versionOk && versionFail.State == ClientState.Disconnected);

        var serviceFail = new CxrClientSimulator();
        var serviceOk = await serviceFail.ConnectAsync(cxrCandidate, services,
            new LoopbackCxrPeer(new AuthResponse(AuthResponse.CommandId, 1, 4, -4)));
        Check("peer service-record mismatch is rejected", !serviceOk && serviceFail.State == ClientState.Disconnected);

        var staleFail = new CxrClientSimulator();
        var staleOk = await staleFail.ConnectAsync(staleCachedCandidate, services,
            new LoopbackCxrPeer(new AuthResponse(AuthResponse.CommandId, 1, 4, 0)));
        Check("stale UUID cannot initiate simulated connection", !staleOk &&
            staleFail.State == ClientState.Disconnected);

        var malformedRejected = false;
        try
        {
            _ = AuthResponse.ParseLogical(CapsMessage.Of(CapsValue.Text("not-an-auth-response")));
        }
        catch (InvalidDataException) { malformedRejected = true; }
        Check("malformed logical Caps auth response is rejected", malformedRejected);

        Console.WriteLine($"RESULT: {_passed} passed, {_failed} failed");
        Console.WriteLine("NOTE: logical state-machine tests only; native Caps serialization, socket framing and auth challenge remain unimplemented.");
        return _failed == 0 ? 0 : 1;
    }
}
