using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using Microsoft.EntityFrameworkCore;
using ZooSystem.Core.Data;
using ZooSystem.Core.Models;
using System;

namespace ZooSystem.App.ViewModels
{
    public partial class InventoryViewModel : ObservableObject
    {
        private readonly User _currentUser;
        private readonly ZooContext _context;

        // Shipment List (Left Sidebar)
        [ObservableProperty]
        private ObservableCollection<Shipment> _shipments;

        [ObservableProperty]
        private Shipment _selectedShipment;

        // Current Shipment Items (Right Panel)
        [ObservableProperty]
        private ObservableCollection<ShipmentItem> _currentItems;

        // New Shipment Form Fields
        [ObservableProperty]
        private DateTime _invoiceDate = DateTime.Today;

        [ObservableProperty]
        private InvoiceType _invoiceType = InvoiceType.Sale;

        [ObservableProperty]
        private InvoiceFormat _invoiceFormat = InvoiceFormat.EInvoice;

        [ObservableProperty]
        private DateTime _dispatchDate = DateTime.Today;

        [ObservableProperty]
        private string _waybillNumber;

        [ObservableProperty]
        private string _senderCompany = "AquaFarm Balık Üretim A.Ş.";

        [ObservableProperty]
        private string _receiverCompany = "X Hayvanat Bahçesi Müdürlüğü";

        // New Item Fields
        [ObservableProperty]
        private string _newProductCategory;

        [ObservableProperty]
        private double _newQuantity;

        [ObservableProperty]
        private string _newUnit = "kg";

        // UI State
        [ObservableProperty]
        private bool _isCreatingNewShipment;

        public bool IsShipmentSelected => SelectedShipment != null;

        public InventoryViewModel(User currentUser)
        {
            _currentUser = currentUser;
            var optionsBuilder = new DbContextOptionsBuilder<ZooContext>();
            optionsBuilder.UseSqlServer("Server=(localdb)\\mssqllocaldb;Database=ZooManagementSystemDb;Trusted_Connection=True;MultipleActiveResultSets=true");
            _context = new ZooContext(optionsBuilder.Options);

            LoadShipments();
        }

        private void LoadShipments()
        {
            _context.ChangeTracker.Clear();
            var shipments = _context.Shipments
                .Include(s => s.Items)
                .OrderByDescending(s => s.InvoiceDate)
                .ToList();
            
            Shipments = new ObservableCollection<Shipment>(shipments);
        }

        partial void OnSelectedShipmentChanged(Shipment value)
        {
            if (value != null)
            {
                CurrentItems = new ObservableCollection<ShipmentItem>(value.Items ?? new List<ShipmentItem>());
                IsCreatingNewShipment = false;
            }
            else
            {
                CurrentItems = null;
            }
            OnPropertyChanged(nameof(IsShipmentSelected));
        }

        [RelayCommand]
        private void StartNewShipment()
        {
            IsCreatingNewShipment = true;
            SelectedShipment = null;
            CurrentItems = new ObservableCollection<ShipmentItem>();
            
            // Reset form
            InvoiceDate = DateTime.Today;
            DispatchDate = DateTime.Today;
            WaybillNumber = "";
            SenderCompany = "AquaFarm Balık Üretim A.Ş.";
            ReceiverCompany = "X Hayvanat Bahçesi Müdürlüğü";
        }

        [RelayCommand]
        private void AddItem()
        {
            if (string.IsNullOrWhiteSpace(NewProductCategory) || NewQuantity <= 0)
            {
                MessageBox.Show("Lütfen ürün kategorisi ve miktarı girin.", "Hata", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var item = new ShipmentItem
            {
                ProductCategory = NewProductCategory,
                Quantity = NewQuantity,
                Unit = NewUnit
            };

            CurrentItems.Add(item);
            
            // Clear fields
            NewProductCategory = "";
            NewQuantity = 0;
        }

        [RelayCommand]
        private void RemoveItem(ShipmentItem item)
        {
            CurrentItems.Remove(item);
        }

        [RelayCommand]
        private void SaveShipment()
        {
            if (CurrentItems == null || !CurrentItems.Any())
            {
                MessageBox.Show("Lütfen en az bir ürün ekleyin.", "Hata", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                // Generate invoice number
                var lastInvoice = _context.Shipments.OrderByDescending(s => s.Id).FirstOrDefault();
                var invoiceNumber = $"INV-{(lastInvoice?.Id + 1 ?? 1):D4}";

                var shipment = new Shipment
                {
                    InvoiceNumber = invoiceNumber,
                    InvoiceDate = InvoiceDate,
                    InvoiceType = InvoiceType,
                    InvoiceFormat = InvoiceFormat,
                    Currency = "TRY",
                    DispatchDate = DispatchDate,
                    WaybillNumber = WaybillNumber,
                    SenderCompany = SenderCompany,
                    ReceiverCompany = ReceiverCompany,
                    Items = CurrentItems.ToList()
                };

                _context.Shipments.Add(shipment);

                // Update inventory stock
                foreach (var item in CurrentItems)
                {
                    var inventoryItem = _context.Inventory.FirstOrDefault(i => i.FeedType.ToLower() == item.ProductCategory.ToLower());
                    if (inventoryItem == null)
                    {
                        inventoryItem = new InventoryItem
                        {
                            FeedType = item.ProductCategory,
                            Quantity = item.Quantity,
                            Unit = item.Unit
                        };
                        _context.Inventory.Add(inventoryItem);
                    }
                    else
                    {
                        inventoryItem.Quantity += item.Quantity;
                    }
                }

                _context.SaveChanges();
                MessageBox.Show($"Sevkiyat kaydedildi! Fatura No: {invoiceNumber}", "Başarılı", MessageBoxButton.OK, MessageBoxImage.Information);

                LoadShipments();
                IsCreatingNewShipment = false;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Kayıt hatası: {ex.Message}", "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        public void Dispose()
        {
            _context?.Dispose();
        }
    }
}
