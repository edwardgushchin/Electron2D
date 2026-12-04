using System.Buffers.Binary;
using System.Globalization;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using Android.App;
using Android.OS;
using Android.Provider;
using Android.Runtime;
using DisplayServer = Electron2D.DisplayServer;

namespace HostPlatformAndroid;

[Instrumentation(Name = "org.electron2d.hostplatform.UniqueIDProbe", TargetPackage = "org.electron2d.hostplatform")]
public sealed class UniqueIDProbe(nint handle, JniHandleOwnership ownership) : Instrumentation(handle, ownership)
{
    private string? _scenario;
    private string _step = "startup";

    public override void OnCreate(Bundle? arguments)
    {
        base.OnCreate(arguments);
        _scenario = arguments?.GetString("scenario");
        Start();
    }

    public override void OnStart()
    {
        base.OnStart();
        using var results = new Bundle();
        try
        {
            Verify();
            results.PutString("identity", $"PASS api={(int)Build.VERSION.SdkInt} scenario={_scenario}");
            Finish(Result.Ok, results);
        }
        catch (Exception error)
        {
            results.PutString("identity", $"FAIL step={_step} error={error.GetType().Name}");
            Finish(Result.Canceled, results);
        }
    }

    private void Verify()
    {
        _step = "before-query";
        RequireNoSDL();
        _step = "public-query";
        var context = TargetContext ?? throw new InvalidOperationException();
        var identity = Electron2D.OS.GetUniqueID();
        _step = "source-oracle";
        var source = Settings.Secure.GetString(context.ContentResolver, Settings.Secure.AndroidId);
        if (_scenario is "missing" or "invalid")
        {
            Require(_scenario == "missing"
                ? source is null
                : source is not null && !Regex.IsMatch(source, @"\A[0-9a-fA-F]{1,16}\z"));
            Require(identity.Length == 0);
        }
        else
        {
            Require(source is not null);
            var number = ulong.Parse(source!, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture);
            Span<byte> bytes = stackalloc byte[sizeof(ulong)];
            BinaryPrimitives.WriteUInt64BigEndian(bytes, number);
            var expected = Convert.ToHexStringLower(HMACSHA256.HashData("Electron2D.OS.GetUniqueID.Android"u8, bytes));
            _step = "digest";
            Require(identity == expected);

            _step = "restart-check";
            var path = Path.Combine(context.FilesDir?.AbsolutePath ?? throw new InvalidOperationException(), "identity-check");
            switch (_scenario)
            {
                case "first":
                    File.WriteAllText(path, identity);
                    break;
                case "second":
                    Require(File.ReadAllText(path) == identity);
                    File.Delete(path);
                    break;
                case "valid":
                    break;
                default:
                    throw new InvalidOperationException();
            }
        }

        _step = "after-query";
        RequireNoSDL();
    }

    private static void RequireNoSDL()
    {
        Require(!DisplayServer.IsAvailable);
        Require(!File.ReadLines("/proc/self/maps").Any(line => line.Contains("libSDL", StringComparison.Ordinal)));
    }

    private static void Require(bool condition)
    {
        if (!condition)
        {
            throw new InvalidOperationException();
        }
    }
}
