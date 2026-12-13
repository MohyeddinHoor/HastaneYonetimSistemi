using System.Windows.Forms;
namespace HastaneYonetimSistemi;

internal static class Program
{
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();
        using var giris = new BaglantiForm();
        if (giris.ShowDialog() == DialogResult.OK)
            Application.Run(new AnaForm());
    }
}
