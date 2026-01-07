using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Linq;
using System.Windows;
using Microsoft.EntityFrameworkCore;
using ZooSystem.Core.Data;
using ZooSystem.Core.Models;

namespace ZooSystem.App.ViewModels
{
    public partial class LoginViewModel : ObservableObject
    {
        [ObservableProperty]
        private string _username;

        [ObservableProperty]
        private string _password;

        public System.Action<User> OnLoginSuccess { get; set; }

        public LoginViewModel()
        {
        }

        [RelayCommand]
        private void Login()
        {
            if (string.IsNullOrWhiteSpace(Username) || string.IsNullOrWhiteSpace(Password))
            {
                MessageBox.Show("Please enter username and password.", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            using (var context = new ZooContext(new DbContextOptionsBuilder<ZooContext>().Options))
            {
                var user = context.Users.FirstOrDefault(u => u.Username == Username && u.Password == Password);
                if (user != null)
                {
                    // Successful login
                    MessageBox.Show($"Welcome {user.FirstName} ({user.Role})!", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
                    OnLoginSuccess?.Invoke(user);
                }
                else
                {
                    MessageBox.Show("Invalid credentials.", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }
    }
}
