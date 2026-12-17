using System;
using System.Diagnostics;
using System.Linq;
using System.ServiceProcess;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using clawSoft.clawPDF.Shared.Assistants;
using clawSoft.clawPDF.Shared.Helper;
using clawSoft.clawPDF.Utilities;
using clawSoft.clawPDF.ViewModels.UserControls;
using clawSoft.clawPDF.ViewModels.Wrapper;

namespace clawSoft.clawPDF.Views.UserControls
{
    internal partial class PrinterTab
    {
        private static readonly TranslationHelper TranslationHelper = TranslationHelper.Instance;
        private readonly PrinterHelper _printerHelper = new PrinterHelper();

        public PrinterTab()
        {
            InitializeComponent();
            if (TranslationHelper.IsInitialized) TranslationHelper.TranslatorInstance.Translate(this);
            ViewModel.AddPrinterAction = AddPrinterAction;
            ViewModel.DeletePrinterAction = DeletePrinterAction;
        }

        public PrinterTabViewModel ViewModel
        {
            get => (PrinterTabViewModel)DataContext;
            set => DataContext = value;
        }

        public Visibility RequiresUacVisibility =>
            new OsHelper().UserIsAdministrator() ? Visibility.Collapsed : Visibility.Visible;

        private void PrimaryPrinterBox_OnSelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (ViewModel == null)
                return;

            ViewModel.UpdatePrimaryPrinter(ViewModel.ApplicationSettings.PrimaryPrinter);
        }

        private void DataGrid_OnAutoGeneratingColumn(object sender, DataGridAutoGeneratingColumnEventArgs e)
        {
            e.Cancel = true;
        }

        private string AddPrinterAction()
        {
            var helper = new PrinterActionsAssistant();

            string printerName;
            var added = helper.AddPrinter(out printerName);
            WaitForPrintSpooler();

            if (string.IsNullOrWhiteSpace(printerName))
                return null;

            // Only list the printer if it really exists now: the elevation may have been cancelled or refused,
            // and a listed printer that does not exist is dropped again at the next start.
            for (var i = 0; i < (added ? 10 : 1); i++)
            {
                var installed = _printerHelper.GetclawPDFPrinters()
                    .FirstOrDefault(p => string.Equals(p, printerName, StringComparison.OrdinalIgnoreCase));
                if (installed != null)
                    return installed;
                if (added)
                    Thread.Sleep(1000);
            }

            return null;
        }

        private void DeletePrinterAction(PrinterMappingWrapper printerMapping)
        {
            var helper = new PrinterActionsAssistant();
            var success = helper.DeletePrinter(printerMapping.PrinterName, ViewModel.ClawPdfPrinters.Count);
            WaitForPrintSpooler();

            if (success)
            {
                ViewModel.PrinterMappings.Remove(printerMapping);
                ViewModel.ClawPdfPrinters = _printerHelper.GetclawPDFPrinters();
                PrimaryPrinterBox.SelectedValue = ViewModel.PrimaryPrinter;
            }
        }

        public void UpdateProfilesList()
        {
            ViewModel.RefreshPrinterMappings();
        }

        public void WaitForPrintSpooler()
        {
            ServiceController printSpooler = new ServiceController("Spooler");

            Stopwatch stopwatch = Stopwatch.StartNew();

            while (printSpooler.Status != ServiceControllerStatus.Running && stopwatch.ElapsedMilliseconds < 120000)
            {
                printSpooler.Refresh();
                Thread.Sleep(3000);
            }

            stopwatch.Stop();

            if (printSpooler.Status != ServiceControllerStatus.Running)
            {
            }
        }
    }
}