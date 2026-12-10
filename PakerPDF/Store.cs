using System.Runtime.InteropServices;
using System.Text;
using Windows.ApplicationModel;
using Windows.ApplicationModel.Activation;

namespace PakerPdf;

/// <summary>
/// Wersja z Microsoft Store (pakiet MSIX): aktualizacje robi Sklep, start z Windows przez „zadanie startowe” pakietu,
/// a drukarkę dodajemy i usuwamy z uprawnieniami administratora (okno UAC).
/// </summary>
internal static class Store
{
    public const string StartupTaskId = "PakerPDFStartup";

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetCurrentPackageFullName(ref int length, StringBuilder? name);

    private static bool? _packaged;

    /// <summary>Czy program działa jako zainstalowany pakiet MSIX (ze Sklepu).</summary>
    public static bool IsPackaged
    {
        get
        {
            if (_packaged == null)
            {
                int len = 0;
                _packaged = GetCurrentPackageFullName(ref len, null) == 122; // ERROR_INSUFFICIENT_BUFFER = ma tożsamość pakietu
            }
            return _packaged.Value;
        }
    }

    /// <summary>Czy Windows uruchomił program przy logowaniu (zadanie startowe pakietu).</summary>
    public static bool LaunchedByStartupTask()
    {
        if (!IsPackaged) return false;
        try { return AppInstance.GetActivatedEventArgs()?.Kind == ActivationKind.StartupTask; }
        catch { return false; }
    }

    public static bool GetStartupEnabled()
    {
        try
        {
            var t = StartupTask.GetAsync(StartupTaskId).AsTask().GetAwaiter().GetResult();
            return t.State is StartupTaskState.Enabled or StartupTaskState.EnabledByPolicy;
        }
        catch { return false; }
    }

    public static void SetStartupEnabled(bool on)
    {
        try
        {
            var t = StartupTask.GetAsync(StartupTaskId).AsTask().GetAwaiter().GetResult();
            if (on) t.RequestEnableAsync().AsTask().GetAwaiter().GetResult();
            else t.Disable();
        }
        catch { /* np. wyłączone przez zasady – zostaje stan z Ustawień Windows */ }
    }
}
