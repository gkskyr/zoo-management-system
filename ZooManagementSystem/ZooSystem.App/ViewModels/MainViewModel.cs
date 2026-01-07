using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Windows;
using System.Windows.Controls;
using ZooSystem.Core.Models;
using ZooSystem.App.Views;

namespace ZooSystem.App.ViewModels
{
    public partial class MainViewModel : ObservableObject
    {
        [ObservableProperty]
        private object _currentView;

        [ObservableProperty]
        private string _windowTitle = "Zoo Management System";

        [ObservableProperty]
        private bool _isLoggedIn = false;

        public MainViewModel()
        {
            // Initial view is Login
            var loginVm = new LoginViewModel();
            loginVm.OnLoginSuccess = NavigateToDashboard;
            CurrentView = loginVm;
        }

        public void NavigateToDashboard(User user)
        {
            IsLoggedIn = true;
            WindowTitle = $"Zoo Management System - {user.Role} ({user.FirstName} {user.LastName})";
            
            if (user.Role == UserRole.Caregiver)
            {
                CurrentView = new CaregiverViewModel(user);
            }
            else if (user.Role == UserRole.Veterinarian)
            {
                CurrentView = new VetViewModel(user);
            }
            else if (user.Role == UserRole.InventoryManager)
            {
                CurrentView = new InventoryViewModel(user);
            }
            else if (user.Role == UserRole.Accountant)
            {
                CurrentView = new AccountantViewModel(user);
            }
            else if (user.Role == UserRole.Manager)
            {
                CurrentView = new ManagerViewModel(user);
            }
            else
            {
                // Fallback
                CurrentView = new TextBlock { Text = $"Welcome {user.FirstName}! Dashboard for {user.Role} coming soon.", FontSize = 24, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            }
        }
    }
}
