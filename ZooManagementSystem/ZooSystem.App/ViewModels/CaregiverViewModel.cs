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
using System.Text.RegularExpressions;

namespace ZooSystem.App.ViewModels
{
    public partial class CaregiverViewModel : ObservableObject, IDisposable
    {
        private readonly User _currentUser;
        private readonly ZooContext _context; // Long-lived context for Unit of Work

        public string CurrentUserName => $"{_currentUser.FirstName} {_currentUser.LastName}";      

        [ObservableProperty]
        private ObservableCollection<Animal> _animals;

        [ObservableProperty]
        private Animal _selectedAnimal;

        // Feeding Section
        public ObservableCollection<string> FeedTypes { get; } = new ObservableCollection<string>
        {
            "Meat",
            "Fish",
            "Plant",
            "Fruit/Vegetables",
            "Special"
        };

        [ObservableProperty]
        private ObservableCollection<FeedConsumption> _todaysFeedings;
        
        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(IsSpecialFeed))]
        private string _selectedFeedType;

        [ObservableProperty]
        private string _specialFeedDescription;
        
        public bool IsSpecialFeed => SelectedFeedType == "Special";

        [ObservableProperty]
        private string _feedQuantityInput; 

        // Health Section
        [ObservableProperty]
        private HealthLog _activeHealthLog;

        [ObservableProperty]
        private ObservableCollection<User> _veterinarians;

        [ObservableProperty]
        private User _selectedVeterinarian;
        
        [ObservableProperty]
        private string _sicknessReason;

        // Helpers for UI Visibility
        public bool IsAnimalSelected => SelectedAnimal != null;
        public bool IsHealthy => ActiveHealthLog == null;
        public bool IsInTreatment => ActiveHealthLog != null;
        public bool IsMedicine => ActiveHealthLog?.TreatmentType == TreatmentType.Medicine;
        public bool IsSurgery => ActiveHealthLog?.TreatmentType == TreatmentType.Surgery;
        public bool IsPendingVet => ActiveHealthLog?.TreatmentType == TreatmentType.None; // Waiting for Vet

        [ObservableProperty]
        private ObservableCollection<MedicineDoseViewModel> _todaysDoses;

        public CaregiverViewModel(User currentUser)
        {
            _currentUser = currentUser;
            // Initialize Context
            var optionsBuilder = new DbContextOptionsBuilder<ZooContext>();
            optionsBuilder.UseSqlServer("Server=(localdb)\\mssqllocaldb;Database=ZooManagementSystemDb;Trusted_Connection=True;MultipleActiveResultSets=true");
            _context = new ZooContext(optionsBuilder.Options);

            LoadAnimals();
            LoadVeterinarians();
        }

        private void LoadAnimals()
        {
            // Load animals using the long-lived context so change tracking works
            var list = _context.Animals.Include(a => a.HealthLogs).ToList();
            Animals = new ObservableCollection<Animal>(list);
        }

        private void LoadVeterinarians()
        {
            var list = _context.Users.Where(u => u.Role == UserRole.Veterinarian).ToList();
            Veterinarians = new ObservableCollection<User>(list);
        }

        partial void OnSelectedAnimalChanged(Animal value)
        {
            if (value != null)
            {
                LoadAnimalDetails(value.Id);
            }
            else
            {
                TodaysFeedings = null;
                ActiveHealthLog = null;
            }
            NotifyStateChanged();
        }

        private void LoadAnimalDetails(int animalId)
        {
            try
            {
                // CRITICAL: Clear cache to force fresh data from DB
                _context.ChangeTracker.Clear();
                
                // We query form the same context. 
                var today = DateTime.Today;
                // Get standard list
                var feedingsQuery = _context.FeedConsumptions
                                      .Include(f => f.Animal)
                                      .Where(f => f.AnimalId == animalId && f.Date >= today)
                                      .OrderByDescending(f => f.Date)
                                      .ToList();
                
                // Also check Local for unsaved additions for this animal
                var localFeedings = _context.FeedConsumptions.Local
                    .Where(f => f.AnimalId == animalId && f.Date >= today && !_context.Entry(f).State.HasFlag(EntityState.Deleted))
                    .OrderByDescending(f => f.Date)
                    .ToList();
                
                // Merge distinct
                var distinctFeedings = localFeedings.Union(feedingsQuery).OrderByDescending(f => f.Date);
                TodaysFeedings = new ObservableCollection<FeedConsumption>(distinctFeedings);

                // Health Log
                ActiveHealthLog = _context.HealthLogs
                                         .Include(h => h.Prescriptions)
                                            .ThenInclude(p => p.MedicineDoses)
                                         .Include(h => h.Veterinarian)
                                         .FirstOrDefault(h => h.AnimalId == animalId && h.IsActive);
                
                // Check local if ActiveHealthLog is null?
                if (ActiveHealthLog == null)
                {
                    ActiveHealthLog = _context.HealthLogs.Local
                        .FirstOrDefault(h => h.AnimalId == animalId && h.IsActive);
                }

                if (IsMedicine)
                {
                    PrepareMedicineNotches();
                }
                
                NotifyStateChanged();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error loading details: {ex.Message}");
            }
        }

        private void PrepareMedicineNotches()
        {
            if (ActiveHealthLog == null || ActiveHealthLog.Prescriptions == null) return;
            
            var list = new List<MedicineDoseViewModel>();

            foreach (var prescription in ActiveHealthLog.Prescriptions)
            {
                // Check if this prescription should be administered today based on interval
                var daysSinceStart = (DateTime.Today - prescription.StartDate.Date).Days;
                bool shouldAdministerToday = (daysSinceStart % prescription.FrequencyIntervalDays) == 0;
                
                if (!shouldAdministerToday || DateTime.Today > prescription.EndDate.Date)
                    continue;

                var existingDoses = prescription.MedicineDoses?
                    .Where(d => d.TimeGiven.Date == DateTime.Today)
                    .OrderBy(d => d.TimeGiven)
                    .ToList() ?? new List<MedicineDose>();

                for (int i = 0; i < prescription.FrequencyCount; i++)
                {
                    var vm = new MedicineDoseViewModel(this)
                    {
                         PrescriptionId = prescription.Id,
                         MedicineName = $"{prescription.MedicineName} ({prescription.DosageAmount}{prescription.DosageUnit})", 
                         DoseIndex = i + 1,
                         TotalDoses = prescription.FrequencyCount
                    };

                    if (i < existingDoses.Count)
                    {
                        vm.IsTaken = true;
                        vm.TimeTaken = existingDoses[i].TimeGiven.ToString("HH:mm");
                        vm.GiverName = "Given";
                    }
                    else
                    {
                        vm.IsTaken = false;
                    }
                    list.Add(vm);
                }
            }
            TodaysDoses = new ObservableCollection<MedicineDoseViewModel>(list);
        }

        [RelayCommand]
        private void AddFeeding()
        {
            if (SelectedAnimal == null) return;

            // ... Validation Logic ...
            string finalFeedType = SelectedFeedType;
            if (SelectedFeedType == "Special")
            {
                if (string.IsNullOrWhiteSpace(SpecialFeedDescription))
                {
                    MessageBox.Show("Please specify the special feed type.");
                    return;
                }
                finalFeedType = $"Special ({SpecialFeedDescription})";
            }
            else if (string.IsNullOrEmpty(SelectedFeedType))
            {
                MessageBox.Show("Please select a feed type.");
                return;
            }

            if (string.IsNullOrWhiteSpace(FeedQuantityInput))
            {
                MessageBox.Show("Please enter quantity.");
                return;
            }

            double quantity = 0;
            var digits = Regex.Match(FeedQuantityInput, @"\d+(\.\d+)?");
            if (digits.Success) double.TryParse(digits.Value, out quantity);
            
            if (quantity <= 0)
            {
                 MessageBox.Show("Invalid quantity.");
                 return;
            }

            try
            {
                var feeding = new FeedConsumption
                {
                    AnimalId = SelectedAnimal.Id,
                    CaregiverId = _currentUser.Id,
                    FeedType = finalFeedType,
                    Quantity = quantity,
                    Date = DateTime.Now
                };
                
                // Add to Context BUT DO NOT SAVE
                _context.FeedConsumptions.Add(feeding);
                
                // Add to UI Collection immediately so user sees it
                TodaysFeedings.Insert(0, feeding);

                // Reset inputs
                SelectedFeedType = null;
                SpecialFeedDescription = "";
                FeedQuantityInput = "";
                MessageBox.Show("Listeye eklendi (Taslak). Kalıcı olması için sağ alttaki 'Approve & Save' butonuna basmalısınız."); 
            }
            catch(Exception ex)
            {
                MessageBox.Show($"Error adding feeding: {ex.Message}");
            }
        }

        [RelayCommand]
        private void ReportSickness()
        {
            if (SelectedAnimal == null) return;
            if (SelectedVeterinarian == null || string.IsNullOrWhiteSpace(SicknessReason))
            {
                MessageBox.Show("Please select a Veterinarian and enter a reason.");
                return;
            }

            try
            {
                var log = new HealthLog
                {
                    AnimalId = SelectedAnimal.Id,
                    VeterinarianId = SelectedVeterinarian.Id,
                    Complaint = SicknessReason, 
                    Date = DateTime.Now,
                    IsActive = true,
                    TreatmentType = TreatmentType.None, 
                    Notes = "Reported by Caregiver"
                };
                
                // Add to Context BUT DO NOT SAVE - user must click "Save All"
                _context.HealthLogs.Add(log);

                // Update UI state
                ActiveHealthLog = log; 
                NotifyStateChanged();

                MessageBox.Show("Report Drafted. Click 'Save All' to send to Vet.");
                
                SicknessReason = "";
                SelectedVeterinarian = null;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error reporting sickness: {ex.Message}");
            }
        }

        public void TakeMedicineDose(MedicineDoseViewModel vm)
        {
            if (SelectedAnimal == null || ActiveHealthLog == null) return;

            try 
            {
                var dose = new MedicineDose
                {
                    PrescriptionId = vm.PrescriptionId,
                    GiverId = _currentUser.Id,
                    TimeGiven = DateTime.Now
                };
                
                // Add to Context BUT DO NOT SAVE
                _context.MedicineDoses.Add(dose);
                
                vm.IsTaken = true;
                vm.TimeTaken = DateTime.Now.ToString("HH:mm");
                // TODO: Update view to show it immediately (it should since we modify VM reference)
            }
            catch (Exception ex)
            {
                 MessageBox.Show($"Error marking dose: {ex.Message}");
            }
        }

        [RelayCommand]
        private void SaveAll()
        {
            try
            {
               int changes = _context.SaveChanges();
               if (changes > 0)
               {
                   MessageBox.Show("All changes saved successfully.");
               }
               else
               {
                   MessageBox.Show("No changes to save.");
               }
            }
            catch(Exception ex)
            {
                MessageBox.Show($"Error saving data: {ex.Message}\nInner: {ex.InnerException?.Message}");
            }
        }

        private void NotifyStateChanged()
        {
            OnPropertyChanged(nameof(IsAnimalSelected));
            OnPropertyChanged(nameof(IsHealthy));
            OnPropertyChanged(nameof(IsInTreatment));
            OnPropertyChanged(nameof(IsMedicine));
            OnPropertyChanged(nameof(IsSurgery));
            OnPropertyChanged(nameof(IsPendingVet));
        }

        [RelayCommand]
        private void ApproveAndSave()
        {
            try
            {
                // DEBUG: Show how many changes are pending
                var pendingChanges = _context.ChangeTracker.Entries()
                    .Where(e => e.State == Microsoft.EntityFrameworkCore.EntityState.Added ||
                               e.State == Microsoft.EntityFrameworkCore.EntityState.Modified ||
                               e.State == Microsoft.EntityFrameworkCore.EntityState.Deleted)
                    .ToList();
                
                MessageBox.Show($"Kaydedilecek değişiklik sayısı: {pendingChanges.Count}\n" +
                               string.Join("\n", pendingChanges.Select(e => $"- {e.Entity.GetType().Name}: {e.State}")),
                               "Debug", MessageBoxButton.OK, MessageBoxImage.Information);
                
                var savedCount = _context.SaveChanges();
                MessageBox.Show($"{savedCount} değişiklik veritabanına kaydedildi! Veteriner artık şikayetleri görebilir.", "Başarılı", MessageBoxButton.OK, MessageBoxImage.Information);
                
                if (SelectedAnimal != null)
                {
                    LoadAnimalDetails(SelectedAnimal.Id);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Kayıt hatası: {ex.Message}\n\nStack Trace:\n{ex.StackTrace}", "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        public void Dispose()
        {
            _context?.Dispose();
        }
    }
    
    // MedicineDoseViewModel remains the same ...
    public partial class MedicineDoseViewModel : ObservableObject
    {
        private CaregiverViewModel _parent;
        [ObservableProperty] private bool _isTaken;
        [ObservableProperty] private string _timeTaken;
        [ObservableProperty] private string _giverName;
        
        // New properties for multi-med support
        public int PrescriptionId { get; set; }
        public string MedicineName { get; set; }
        public int DoseIndex { get; set; }
        public int TotalDoses { get; set; }

        public MedicineDoseViewModel(CaregiverViewModel parent)
        {
            _parent = parent;
        }

        [RelayCommand]
        private void Take()
        {
            if (!IsTaken)
            {
                _parent.TakeMedicineDose(this);
            }
        }
    }
}
