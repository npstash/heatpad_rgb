using System.Diagnostics;
using System.Runtime.InteropServices;
using HeatPad.Core;

namespace HeatPad;

/// <summary>Finds the MSI installation of the app and starts its uninstall.</summary>
internal static class Installation
{
    private const uint ErrorSuccess = 0;

    /// <summary>The ProductCode of the installed MSI, or null if the MSI did not install the app.</summary>
    public static string? ProductCode()
    {
        // A product code has 38 characters and a terminating zero.
        char[] productCode = new char[39];
        return MsiEnumRelatedProducts(Product.UpgradeCode, 0, 0, productCode) == ErrorSuccess
            ? new string(productCode, 0, 38)
            : null;
    }

    /// <summary>Starts the uninstall. Windows Installer asks the user to confirm.</summary>
    public static void StartUninstall(string productCode)
    {
        using Process? uninstall = Process.Start(new ProcessStartInfo("msiexec.exe", "/x " + productCode)
        {
            UseShellExecute = false,
        });
    }

    [DllImport("msi.dll", CharSet = CharSet.Unicode, EntryPoint = "MsiEnumRelatedProductsW", ExactSpelling = true)]
    private static extern uint MsiEnumRelatedProducts(string upgradeCode, uint reserved, uint index, [Out] char[] productCode);
}
