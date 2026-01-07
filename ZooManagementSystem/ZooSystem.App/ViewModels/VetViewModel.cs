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
    public partial class VetViewModel : ObservableObject, IDisposable
    {
        private readonly User _currentUser;
        private readonly ZooContext _context;

        public string CurrentUserName => $"{_currentUser.FirstName} {_currentUser.LastName}";

        [ObservableProperty]
        private ObservableCollection<Animal> _animals;

        [ObservableProperty]
        private Animal _selectedAnimal;

        // Active Complaint (The one being treated)
        [ObservableProperty]
        private HealthLog _activeComplaint;

        // History
        [ObservableProperty]
        private ObservableCollection<HealthLog> _historyLogs;

        // Treatment Form Properties
        [ObservableProperty]
        private string _diagnosisInput;

        [ObservableProperty]
        private ObservableCollection<Prescription> _newPrescriptions; 

        // Surgery
        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(IsSurgery))]
        private bool _isSurgerySelected;

        [ObservableProperty]
        private string _surgeryName;
        
        [ObservableProperty]
        private string _surgeryNotes;
        
        [ObservableProperty]
        private DateTime _surgeryDate = DateTime.Today;

        public bool IsSurgery => IsSurgerySelected;
        public bool IsTreating => ActiveComplaint != null;
        public bool IsAnimalSelected => SelectedAnimal != null;

        public VetViewModel(User currentUser)
        {
            _currentUser = currentUser;

            var optionsBuilder = new DbContextOptionsBuilder<ZooContext>();
            optionsBuilder.UseSqlServer("Server=(localdb)\\mssqllocaldb;Database=ZooManagementSystemDb;Trusted_Connection=True;MultipleActiveResultSets=true");
            _context = new ZooContext(optionsBuilder.Options);

            LoadAnimals();
        }

        private void LoadAnimals()
        {
            // Load animals with open complaints?
            // Actually, we load all, but maybe highlight those with pending?
            // For now, load all.
            var list = _context.Animals.ToList();
            Animals = new ObservableCollection<Animal>(list);
        }

        // Add Refresh command to reload data
        [RelayCommand]
        private void RefreshData()
        {
            if (SelectedAnimal != null)
            {
                var selectedId = SelectedAnimal.Id;
                LoadAnimals();
                SelectedAnimal = Animals.FirstOrDefault(a => a.Id == selectedId);
            }
            else
            {
                LoadAnimals();
            }
        }

        // Add command to start new treatment without existing complaint
        [RelayCommand]
        private void StartNewTreatment()
        {
            if (SelectedAnimal == null) return;

            // Create a blank complaint for this animal
            var newLog = new HealthLog
            {
                AnimalId = SelectedAnimal.Id,
                Date = DateTime.Now,
                Complaint = null, // No caregiver complaint
                IsActive = true,
                TreatmentType = TreatmentType.None
            };
            _context.HealthLogs.Add(newLog);
            _context.SaveChanges();

            // Reload to show the new active case
            LoadAnimalHistory(SelectedAnimal.Id);
        }

        partial void OnSelectedAnimalChanged(Animal value)
        {
            if (value != null)
            {
                LoadAnimalHistory(value.Id);
            }
            else
            {
                ActiveComplaint = null;
                HistoryLogs = null;
            }
            OnPropertyChanged(nameof(IsAnimalSelected));
        }

        private void LoadAnimalHistory(int animalId)
        {
            try
            {
                // CRITICAL: Clear the context cache to ensure we get fresh data from DB
                // This solves the issue where Caregiver complaints don't appear in Vet view
                _context.ChangeTracker.Clear();

                // Find Active Complaint (TreatmentType.None and IsActive)
                ActiveComplaint = _context.HealthLogs
                    .Include(h => h.Prescriptions)
                    .FirstOrDefault(h => h.AnimalId == animalId && h.IsActive && h.TreatmentType == TreatmentType.None);

                // Find History - materialize first, then sort to avoid edit transaction errors
                var history = _context.HealthLogs
                    .Include(h => h.Prescriptions)
                    .Include(h => h.Veterinarian)
                    .Where(h => h.AnimalId == animalId && h.TreatmentType != TreatmentType.None)
                    .ToList()
                    .OrderByDescending(h => h.Date)
                    .ToList();

                HistoryLogs = new ObservableCollection<HealthLog>(history);

                // Prepare Form if treating
                if (ActiveComplaint != null)
                {
                    DiagnosisInput = "";
                    NewPrescriptions = new ObservableCollection<Prescription>(); 
                    // Note: ActiveComplaint.Prescriptions should be empty if new.
                    IsSurgerySelected = false;
                    SurgeryName = "";
                    SurgeryNotes = "";
                }
                else
                {
                    NewPrescriptions = null;
                }
                NotifyStateChanged();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error loading history: {ex.Message}");
            }
        }

        [RelayCommand]
        private void AddPrescription()
        {
            if (ActiveComplaint == null) return;
            if (NewPrescriptions == null) NewPrescriptions = new ObservableCollection<Prescription>();

            // Add a blank prescription to the list
            // We use the entity directly. The DataGrid in View will bind to it.
            var p = new Prescription 
            { 
                MedicineName = "New Medicine",
                DosageAmount = 1.0,
                DosageUnit = "ml",
                FrequencyCount = 1,
                FrequencyIntervalDays = 1,
                StartDate = DateTime.Today,
                EndDate = DateTime.Today.AddDays(7)
            };
            NewPrescriptions.Add(p);
        }

        [RelayCommand]
        private void RemovePrescription(Prescription p)
        {
            if (NewPrescriptions.Contains(p))
            {
                NewPrescriptions.Remove(p);
            }
        }

        [RelayCommand]
        private void SaveTreatment()
        {
            if (ActiveComplaint == null) return;

            if (string.IsNullOrWhiteSpace(DiagnosisInput))
            {
                MessageBox.Show("Please enter a diagnosis.");
                return;
            }

            try
            {
                ActiveComplaint.Diagnosis = DiagnosisInput;
                ActiveComplaint.VeterinarianId = _currentUser.Id;
                
                // Determine Treatment Type
                if (IsSurgerySelected)
                {
                    ActiveComplaint.TreatmentType = TreatmentType.Surgery;
                    ActiveComplaint.SurgeryName = SurgeryName;
                    ActiveComplaint.SurgeryDate = SurgeryDate;
                    ActiveComplaint.PreSurgeryNotes = SurgeryNotes;
                }
                else if (NewPrescriptions != null && NewPrescriptions.Count > 0)
                {
                    ActiveComplaint.TreatmentType = TreatmentType.Medicine;
                }
                else
                {
                    // Diagnosis only? 
                    // Let's assume Medicine type generally if visited, or we need a proper "DiagnosisOnly" type?
                    // For now, if no meds and no surgery, maybe just None? No, that keeps it active/pending.
                    // Let's assume treatment is complete even if no meds, but maybe type is Medicine (Advice?).
                    ActiveComplaint.TreatmentType = TreatmentType.Medicine; // Generic treatment
                }

                // Add Prescriptions
                if (NewPrescriptions != null)
                {
                    foreach (var p in NewPrescriptions)
                    {
                        if (string.IsNullOrWhiteSpace(p.MedicineName)) continue;
                        // Link
                        ActiveComplaint.Prescriptions.Add(p);
                    }
                }

                // Save
                _context.SaveChanges();
                
                MessageBox.Show("Treatment Saved.");
                
                // Refresh
                LoadAnimalHistory(SelectedAnimal.Id);
            }
            catch(Exception ex)
            {
                MessageBox.Show($"Error saving treatment: {ex.Message}");
            }
        }

        private void NotifyStateChanged()
        {
            OnPropertyChanged(nameof(IsTreating));
            OnPropertyChanged(nameof(IsSurgery));
        }

        public void Dispose()
        {
            _context?.Dispose();
        }
    }
}
