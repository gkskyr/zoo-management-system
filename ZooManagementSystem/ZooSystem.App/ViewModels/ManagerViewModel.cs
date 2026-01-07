#nullable disable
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
    public partial class ManagerViewModel : ObservableObject
    {
        private readonly User _currentUser;

        // Collections
        // Collections
        [ObservableProperty]
        private ObservableCollection<Core.Models.Animal> _animals = new();
        [ObservableProperty]
        private ObservableCollection<Core.Models.User> _employees = new();
        [ObservableProperty]
        private ObservableCollection<Core.Models.Complaint> _complaints = new();

        // New Animal
        // New Animal
        [ObservableProperty]
        private string _newAnimalName = string.Empty;
        [ObservableProperty]
        private string _newAnimalCommonName = string.Empty; 
        [ObservableProperty]
        private string _newAnimalCommonName2 = string.Empty; 
        [ObservableProperty]
        private int _newAnimalAge;
        [ObservableProperty]
        private Core.Models.DietType _newAnimalDiet;

        public IEnumerable<Core.Models.DietType> DietTypes => Enum.GetValues(typeof(Core.Models.DietType)).Cast<Core.Models.DietType>();

        // New Employee
        [ObservableProperty]
        private string _newEmpFirstName = string.Empty;
        [ObservableProperty]
        private string _newEmpLastName = string.Empty;
        [ObservableProperty]
        private string _newEmpUsername = string.Empty;
        [ObservableProperty]
        private string _newEmpPassword = string.Empty;
        [ObservableProperty]
        private Core.Models.UserRole _newEmpRole;
        [ObservableProperty]
        private decimal _newEmpSalary;

        public IEnumerable<UserRole> Roles => Enum.GetValues(typeof(UserRole)).Cast<UserRole>();

        // Analytics
        [ObservableProperty]
        private decimal _grandTotalExpenses;

        // Taxonomy Autocomplete
        private readonly Services.TaxonomyService _taxonomyService;
        
        [ObservableProperty]
        private string _newAnimalScientificName = string.Empty; // Genus + Species
        
        [ObservableProperty]
        private string _newAnimalGenus = string.Empty;

        [ObservableProperty]
        private ObservableCollection<Services.TaxonomyItem>? _scientificNameSuggestions;
        
        [ObservableProperty]
        private Services.TaxonomyItem? _selectedTaxonomyItem;

        public ManagerViewModel(User currentUser)
        {
            _currentUser = currentUser;
            
            // Init Taxonomy Service
            _taxonomyService = new Services.TaxonomyService();
            // Load CSV - assuming it's in the root or copied to output
            // For now, hardcode path or use relative. 
            // In a real app, copy to output.
             // Taxonomy Init
             string fileName = "eu_listings_v3.csv";
             string taxonomyPath = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, fileName);
             
             // If not in bin, check project root (dev env)
             if (!System.IO.File.Exists(taxonomyPath))
             {
                 taxonomyPath = System.IO.Path.GetFullPath(System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, $@"..\..\..\..\{fileName}"));
             }
             
            _taxonomyService.LoadData(taxonomyPath);

            LoadData();
        }

        partial void OnNewAnimalScientificNameChanged(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                ScientificNameSuggestions = null;
                return;
            }

            // Only search if length > 1 to avoid huge lists
            if (value.Length > 1)
            {
                var results = _taxonomyService.Search(value);
                ScientificNameSuggestions = new ObservableCollection<Services.TaxonomyItem>(results);
            }
        }

        public bool IsSuggestionsVisible => ScientificNameSuggestions != null && ScientificNameSuggestions.Any();

        partial void OnScientificNameSuggestionsChanged(ObservableCollection<Services.TaxonomyItem> value)
        {
            OnPropertyChanged(nameof(IsSuggestionsVisible));
        }

        partial void OnSelectedTaxonomyItemChanged(Services.TaxonomyItem value)
        {
            if (value != null)
            {
                // Capture the user's search query (what they typed) BEFORE overwriting it with the selected scientific name
                string userSearchQuery = NewAnimalScientificName;

                NewAnimalScientificName = value.ScientificName;
                NewAnimalGenus = value.Genus;
                
                // Auto-fill Common Name
                if (!string.IsNullOrWhiteSpace(value.CommonName))
                {
                    NewAnimalCommonName = value.CommonName;
                }
                else
                {
                    // Fallback: If CSV lacks Common Name, use the user's search query (e.g. "Elephant")
                    if (!string.IsNullOrWhiteSpace(userSearchQuery) && userSearchQuery.Length > 1)
                    {
                        // Capitalize the first letter for better aesthetics
                        char first = char.ToUpper(userSearchQuery[0]);
                        string rest = userSearchQuery.Substring(1).ToLower();
                        NewAnimalCommonName = $"{first}{rest}";
                    }
                    else
                    {
                        NewAnimalCommonName = string.Empty;
                    }
                }

                // Auto-fill Common Name 2
                if (!string.IsNullOrWhiteSpace(value.CommonName2))
                {
                    NewAnimalCommonName2 = value.CommonName2;
                }
                else
                {
                    NewAnimalCommonName2 = string.Empty;
                }
                
                // Auto-fill Diet
                NewAnimalDiet = GuessDiet(value.Order, value.Family);

                // Clear suggestions to hide popup
                ScientificNameSuggestions = null; 
            }
        }
        
        private Core.Models.DietType GuessDiet(string order, string family)
        {
            if (string.IsNullOrEmpty(order)) return Core.Models.DietType.Herbivore;
            
            order = order.ToLower().Trim();
            family = family?.ToLower().Trim() ?? "";

            // 1. Check Specific Families first (More accurate)
            var familyMap = new Dictionary<string, Core.Models.DietType>
            {
                // Carnivores 🥩
                { "felidae", Core.Models.DietType.Carnivore }, // Cats
                { "canidae", Core.Models.DietType.Carnivore }, // Dogs
                { "mustelidae", Core.Models.DietType.Carnivore }, // Weasels
                { "hyaenidae", Core.Models.DietType.Carnivore }, // Hyenas
                { "phocidae", Core.Models.DietType.Carnivore }, // Seals
                { "otariidae", Core.Models.DietType.Carnivore }, // Sea Lions
                { "delphinidae", Core.Models.DietType.Carnivore }, // Dolphins
                { "balaenopteridae", Core.Models.DietType.Carnivore }, // Whales (Krill/Fish)
                { "sharks", Core.Models.DietType.Carnivore }, // General placeholder
                { "carcharhinidae", Core.Models.DietType.Carnivore },
                { "sphyrnidae", Core.Models.DietType.Carnivore },
                { "lamnidae", Core.Models.DietType.Carnivore },
                { "accipitridae", Core.Models.DietType.Carnivore }, // Eagles/Hawks
                { "falconidae", Core.Models.DietType.Carnivore }, // Falcons
                { "strigidae", Core.Models.DietType.Carnivore }, // Owls
                { "crocodylidae", Core.Models.DietType.Carnivore }, // Crocs
                { "viperidae", Core.Models.DietType.Carnivore }, // Vipers
                { "elapidae", Core.Models.DietType.Carnivore },
                { "boidae", Core.Models.DietType.Carnivore },

                // Herbivores 🌿
                { "bovidae", Core.Models.DietType.Herbivore }, // Cattles/Antelopes
                { "cervidae", Core.Models.DietType.Herbivore }, // Deers
                { "giraffidae", Core.Models.DietType.Herbivore },
                { "elephantidae", Core.Models.DietType.Herbivore },
                { "equidae", Core.Models.DietType.Herbivore }, // Horses
                { "rhinocerotidae", Core.Models.DietType.Herbivore },
                { "hippopotamidae", Core.Models.DietType.Herbivore },
                { "camelidae", Core.Models.DietType.Herbivore },
                { "macropodidae", Core.Models.DietType.Herbivore }, // Kangaroos
                { "psittacidae", Core.Models.DietType.Herbivore }, // Parrots
                { "testudinidae", Core.Models.DietType.Herbivore }, // Tortoises
                { "iguanidae", Core.Models.DietType.Herbivore },

                // Omnivores 🥗
                { "ursidae", Core.Models.DietType.Omnivore }, // Bears
                { "suidae", Core.Models.DietType.Omnivore }, // Pigs
                { "hominidae", Core.Models.DietType.Omnivore }, // Great Apes
                { "procyonidae", Core.Models.DietType.Omnivore }, // Raccoons
                { "cercopithecidae", Core.Models.DietType.Omnivore }, // Old World Monkeys
                { "phasianidae", Core.Models.DietType.Omnivore }, // Chickens/Pheasants
                { "anatidae", Core.Models.DietType.Omnivore } // Ducks
            };

            if (familyMap.ContainsKey(family))
            {
                return familyMap[family];
            }

            // 2. Fallback to Order Rules
            if (order == "carnivora") return Core.Models.DietType.Carnivore;
            if (order == "cetacea") return Core.Models.DietType.Carnivore;
            if (order == "primates") return Core.Models.DietType.Omnivore; 
            if (order == "artiodactyla" || order == "perissodactyla" || order == "proboscidea") return Core.Models.DietType.Herbivore;
            if (order == "rodentia") return Core.Models.DietType.Herbivore;
            if (order == "chiroptera") return Core.Models.DietType.Omnivore;
            if (order == "crocodilia" || order == "squamata") return Core.Models.DietType.Carnivore;
            
            return Core.Models.DietType.Herbivore; // Default fallback
        }

        private void LoadData()
        {
            using (var context = new ZooContext(new DbContextOptionsBuilder<ZooContext>().Options))
            {
                Animals = new ObservableCollection<Animal>(context.Animals.ToList());
                Employees = new ObservableCollection<User>(context.Users.ToList());
                Complaints = new ObservableCollection<Complaint>(context.Complaints.Include(c => c.Complainant).Include(c => c.Accused).ToList());

                // Analytics (Reuse Accountant logic roughly)
                var health = context.HealthLogs.Sum(h => h.Cost);
                var inventory = context.FeedTransactions.Sum(t => t.TotalCost);
                var salaries = context.Users.Sum(u => u.Salary);
                GrandTotalExpenses = health + inventory + salaries;
            }
        }

        [RelayCommand]
        private void AddAnimal()
        {
            if (string.IsNullOrWhiteSpace(NewAnimalName) || string.IsNullOrWhiteSpace(NewAnimalScientificName))
            {
                MessageBox.Show("Please fill in Name and Scientific Name.", "Validation Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var newAnimal = new Core.Models.Animal
            {
                Name = NewAnimalName,
                Species = (NewAnimalCommonName ?? NewAnimalScientificName) ?? string.Empty,
                ScientificName = NewAnimalScientificName,
                Genus = NewAnimalGenus,
                Breed = "", 
                Age = NewAnimalAge,
                Diet = NewAnimalDiet,
                ArrivalDate = DateTime.Now
            };

            using (var context = new Core.Data.ZooContext(new Microsoft.EntityFrameworkCore.DbContextOptionsBuilder<Core.Data.ZooContext>().Options))
            {
                context.Animals.Add(newAnimal);
                context.SaveChanges();
            }

            Animals.Add(newAnimal);

            // Clear Form
            NewAnimalName = string.Empty;
            NewAnimalScientificName = string.Empty;
            NewAnimalCommonName = string.Empty;
            NewAnimalCommonName2 = string.Empty;
            NewAnimalGenus = string.Empty;
            NewAnimalAge = 0;
            NewAnimalDiet = Core.Models.DietType.Herbivore; // Reset diet to a default
        }

        [RelayCommand]
        private void AddEmployee()
        {
            if (string.IsNullOrWhiteSpace(NewEmpFirstName) || string.IsNullOrWhiteSpace(NewEmpUsername) || string.IsNullOrWhiteSpace(NewEmpPassword))
            {
                MessageBox.Show("Please fill required fields.");
                return;
            }

            using (var context = new ZooContext(new DbContextOptionsBuilder<ZooContext>().Options))
            {
                if (context.Users.Any(u => u.Username == NewEmpUsername))
                {
                    MessageBox.Show("Username already exists.");
                    return;
                }

                var user = new User
                {
                    FirstName = NewEmpFirstName,
                    LastName = NewEmpLastName,
                    Username = NewEmpUsername,
                    Password = NewEmpPassword,
                    Role = NewEmpRole,
                    Salary = NewEmpSalary,
                    HireDate = DateTime.Now
                };
                context.Users.Add(user);
                context.SaveChanges();
                MessageBox.Show("Employee added.");
                LoadData();

                NewEmpFirstName = ""; NewEmpLastName = ""; NewEmpUsername = ""; NewEmpPassword = ""; NewEmpSalary = 0;
            }
        }
    }
}
