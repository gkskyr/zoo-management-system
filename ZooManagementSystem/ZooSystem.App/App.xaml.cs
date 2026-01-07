using System.Windows;
using Microsoft.EntityFrameworkCore;
using ZooSystem.Core.Data;

namespace ZooSystem.App
{
    /// <summary>
    /// Interaction logic for App.xaml
    /// </summary>
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            try
            {
                var optionsBuilder = new DbContextOptionsBuilder<ZooContext>();
                // optionsBuilder.UseSqlite("Data Source=zoosystem.db"); // Configured in ZooContext now

                using (var context = new ZooContext(optionsBuilder.Options))
                {
                    // context.Database.EnsureDeleted(); // DISABLED
                    context.Database.EnsureCreated();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Startup Error: {ex.Message}\n\nStack Trace:\n{ex.StackTrace}", "Critical Error", MessageBoxButton.OK, MessageBoxImage.Error);
                Shutdown();
            }
        }
    }
}
