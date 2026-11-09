using Microsoft.Win32;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace CadMate.SymbolLibrary.TestHost
{
    // <summary>
    // Interaction logic for MainWindow.xaml
    // </summary>
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
            DrawingArea.StatusChanged += text => StatusText.Text = text;
        }
        private void Open_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFileDialog
            {
                Title = "Open DXF drawing",
                Filter = "DXF drawings (*.dxf)|*.dxf|All files (*.*)|*.*"
            };
            if (dialog.ShowDialog(this) != true) return;

            try
            {
                DrawingArea.Open(dialog.FileName);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Cannot open drawing",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void Fit_Click(object sender, RoutedEventArgs e) => DrawingArea.FitToView();
        private void Clear_Click(object sender, RoutedEventArgs e) => DrawingArea.ClearPlaced();

    }
}