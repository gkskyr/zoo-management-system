using System.Windows;
using ZooSystem.App.ViewModels;

namespace ZooSystem.App
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
            DataContext = new MainViewModel();
        }
    }
}