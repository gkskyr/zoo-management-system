using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using Microsoft.EntityFrameworkCore;
using ZooSystem.Core.Data;
using ZooSystem.Core.Models;
using System;
using System.Collections.Generic;

namespace ZooSystem.App.ViewModels
{
    public partial class AccountantViewModel : ObservableObject
    {
        private readonly User _currentUser;

        [ObservableProperty]
        private decimal _totalHealthExpenses;
        [ObservableProperty]
        private decimal _totalInventoryExpenses;
        [ObservableProperty]
        private decimal _totalSalaryExpenses;
        [ObservableProperty]
        private decimal _grandTotalExpenses;

        [ObservableProperty]
        private ObservableCollection<User> _employees;

        [ObservableProperty]
        private User _selectedEmployee;

        public AccountantViewModel(User currentUser)
        {
            _currentUser = currentUser;
            LoadData();
        }

        private void LoadData()
        {
            using (var context = new ZooContext(new DbContextOptionsBuilder<ZooContext>().Options))
            {
                // Expenses
                TotalHealthExpenses = context.HealthLogs.Sum(h => h.Cost);
                TotalInventoryExpenses = context.FeedTransactions.Sum(t => t.TotalCost);
                TotalSalaryExpenses = context.Users.Sum(u => u.Salary); // Monthly assumed
                GrandTotalExpenses = TotalHealthExpenses + TotalInventoryExpenses + TotalSalaryExpenses;

                // Employees for Salary management
                Employees = new ObservableCollection<User>(context.Users.ToList());
            }
        }

        [ObservableProperty]
        private ObservableCollection<SalaryPayment> _employeeSalaryHistory;

        partial void OnSelectedEmployeeChanged(User value)
        {
            if (value == null)
            {
                EmployeeSalaryHistory = null;
                return;
            }
            LoadEmployeeHistory(value.Id);
        }

        private void LoadEmployeeHistory(int userId)
        {
            using (var context = new ZooContext(new DbContextOptionsBuilder<ZooContext>().Options))
            {
                var history = context.SalaryPayments
                    .Where(sp => sp.UserId == userId)
                    .OrderByDescending(sp => sp.PaymentDate)
                    .ToList();
                EmployeeSalaryHistory = new ObservableCollection<SalaryPayment>(history);
            }
        }

        [RelayCommand]
        private void UpdateSalary()
        {
            if (SelectedEmployee == null) return;

            using (var context = new ZooContext(new DbContextOptionsBuilder<ZooContext>().Options))
            {
                context.Users.Update(SelectedEmployee);
                context.SaveChanges();
                MessageBox.Show($"Base Salary updated for {SelectedEmployee.FirstName}.");
                LoadData(); 
            }
        }

        [RelayCommand]
        private void PaySalary()
        {
            if (SelectedEmployee == null) return;

            using (var context = new ZooContext(new DbContextOptionsBuilder<ZooContext>().Options))
            {
                var payment = new SalaryPayment
                {
                    UserId = SelectedEmployee.Id,
                    Amount = SelectedEmployee.Salary,
                    PaymentDate = DateTime.Now
                };
                context.SalaryPayments.Add(payment);
                context.SaveChanges();
                MessageBox.Show($"Salary paid to {SelectedEmployee.FirstName} ({SelectedEmployee.Salary:C}).");
                LoadEmployeeHistory(SelectedEmployee.Id);
                LoadData(); // Update totals
            }
        }
    }
}
