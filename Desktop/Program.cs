using System.Globalization;

namespace Npp
{
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            CultureInfo.DefaultThreadCurrentCulture = CultureInfo.GetCultureInfo("ru-RU");
            ApplicationConfiguration.Initialize();
            OfficeOpenXml.ExcelPackage.LicenseContext = OfficeOpenXml.LicenseContext.NonCommercial;
            try
            {
                var store = new EnterpriseData();
                store.Initialize().GetAwaiter().GetResult();
                Application.Run(new MainForm(store));
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.GetBaseException().Message, "НПП");
            }
        }
    }
}
