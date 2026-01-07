using Microsoft.EntityFrameworkCore;
using ZooSystem.Core.Models;

namespace ZooSystem.Core.Data
{
    public class ZooContext : DbContext
    {
        public DbSet<User> Users { get; set; }
        public DbSet<Animal> Animals { get; set; }
        public DbSet<HealthLog> HealthLogs { get; set; }
        public DbSet<InventoryItem> Inventory { get; set; }
        public DbSet<FeedTransaction> FeedTransactions { get; set; }
        public DbSet<FeedConsumption> FeedConsumptions { get; set; }
        public DbSet<Complaint> Complaints { get; set; }
        public DbSet<SalaryPayment> SalaryPayments { get; set; }
        public DbSet<MedicineDose> MedicineDoses { get; set; }
        public DbSet<Prescription> Prescriptions { get; set; }
        public DbSet<Shipment> Shipments { get; set; }
        public DbSet<ShipmentItem> ShipmentItems { get; set; }

        public ZooContext(DbContextOptions<ZooContext> options) : base(options)
        {
        }
        
        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            if (!optionsBuilder.IsConfigured)
            {
                // SQL Server LocalDB Connection String
                optionsBuilder.UseSqlServer("Server=(localdb)\\mssqllocaldb;Database=ZooManagementSystemDb;Trusted_Connection=True;MultipleActiveResultSets=true");
            }
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            // Fluent API configurations
            modelBuilder.Entity<Complaint>()
                .HasOne(c => c.Complainant)
                .WithMany(u => u.ComplaintsFiled)
                .HasForeignKey(c => c.ComplainantId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Complaint>()
                .HasOne(c => c.Accused)
                .WithMany(u => u.ComplaintsReceived)
                .HasForeignKey(c => c.AccusedId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<User>()
                .HasData(
                    new User { Id = 1, FirstName = "Admin", LastName = "User", Username = "admin", Password = "123", Role = UserRole.Manager, Salary = 50000, HireDate = System.DateTime.Now },
                    new User { Id = 2, FirstName = "John", LastName = "Doe", Username = "caregiver", Password = "123", Role = UserRole.Caregiver, Salary = 30000, HireDate = System.DateTime.Now },
                    new User { Id = 3, FirstName = "Jane", LastName = "Smith", Username = "vet", Password = "123", Role = UserRole.Veterinarian, Salary = 45000, HireDate = System.DateTime.Now },
                    new User { Id = 4, FirstName = "Mike", LastName = "Johnson", Username = "inventory", Password = "123", Role = UserRole.InventoryManager, Salary = 35000, HireDate = System.DateTime.Now },
                    new User { Id = 5, FirstName = "Sarah", LastName = "Williams", Username = "accountant", Password = "123", Role = UserRole.Accountant, Salary = 40000, HireDate = System.DateTime.Now }
                );

            modelBuilder.Entity<Animal>().HasData(
                new Animal { Id = 1, Name = "Simba", Species = "Lion", Breed = "African Lion", Genus = "Panthera", ScientificName = "Panthera leo", Age = 5, Diet = DietType.Carnivore, ArrivalDate = System.DateTime.Now.AddYears(-2) },
                new Animal { Id = 2, Name = "Dumbo", Species = "Elephant", Breed = "Asian Elephant", Genus = "Elephas", ScientificName = "Elephas maximus", Age = 10, Diet = DietType.Herbivore, ArrivalDate = System.DateTime.Now.AddYears(-5) },
                new Animal { Id = 3, Name = "George", Species = "Monkey", Breed = "Chimpanzee", Genus = "Pan", ScientificName = "Pan troglodytes", Age = 3, Diet = DietType.Omnivore, ArrivalDate = System.DateTime.Now.AddMonths(-6) }
            );
        }
    }
}
