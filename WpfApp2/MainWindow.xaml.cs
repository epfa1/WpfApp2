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

namespace WpfApp2
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
        }

        private void ToolbarGrid_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            // Required width for one row: minimum TextBox width plus the natural width of the panels
            double needed = 140
                          + CheckPanel.DesiredSize.Width
                          + ButtonPanel.DesiredSize.Width;

            bool narrow = e.NewSize.Width < needed;

            Grid.SetRow(ButtonPanel, narrow ? 1 : 0);
            Grid.SetColumn(ButtonPanel, narrow ? 0 : 2);
            Grid.SetColumnSpan(ButtonPanel, narrow ? 3 : 1);
            ButtonPanel.HorizontalAlignment = narrow ? HorizontalAlignment.Right
                                                     : HorizontalAlignment.Stretch;
            ButtonPanel.Margin = narrow ? new Thickness(0, 6, 0, 0) : new Thickness(0);
        }
    }
}