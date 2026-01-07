using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ZooSystem.Core.Models
{
    public enum UserRole
    {
        Caregiver, // Hasta Bakıcı
        Veterinarian, // Veteriner
        InventoryManager, // Depo Sorumlusu
        Accountant, // Muhasebeci
        Manager // Yönetici
    }

    public class User
    {
        [Key]
        public int Id { get; set; }
        public string FirstName { get; set; }
        public string LastName { get; set; }
        public string Username { get; set; }
        public string Password { get; set; } 
        public UserRole Role { get; set; }
        public decimal Salary { get; set; }
        public DateTime HireDate { get; set; } = DateTime.Now;

        public ICollection<Complaint> ComplaintsReceived { get; set; }
        public ICollection<Complaint> ComplaintsFiled { get; set; }
        public ICollection<SalaryPayment> SalaryPayments { get; set; }
    }

    public class SalaryPayment
    {
        [Key]
        public int Id { get; set; }
        public int UserId { get; set; }
        [ForeignKey("UserId")]
        public User User { get; set; }
        public decimal Amount { get; set; }
        public DateTime PaymentDate { get; set; } = DateTime.Now;
    }

    public enum DietType
    {
        Carnivore, // Etçil
        Herbivore, // Otçul
        Omnivore, // Hepçil
        Special // Özel
    }

    public class Animal
    {
        [Key]
        public int Id { get; set; }
        public string Name { get; set; }
        public string Species { get; set; } 
        public string Breed { get; set; } 
        public string Genus { get; set; }
        public string ScientificName { get; set; } // Genus + Species
        public int Age { get; set; }
        public DietType Diet { get; set; } 
        public DateTime ArrivalDate { get; set; }
        public DateTime? DepartureDate { get; set; }
        
        [NotMapped]
        public double LastMonthAvgFeedConsumption { get; set; } 

        public ICollection<HealthLog> HealthLogs { get; set; }
        public ICollection<FeedConsumption> FeedConsumptions { get; set; }
    }

    public enum TreatmentType
    {
        None,
        Medicine,
        Surgery
    }

    public class HealthLog
    {
        [Key]
        public int Id { get; set; }
        public int AnimalId { get; set; }
        [ForeignKey("AnimalId")]
        public Animal Animal { get; set; }

        public DateTime Date { get; set; } = DateTime.Now; // Date Reported
        
        public string? Complaint { get; set; } // Şikayet (Caregiver)
        public string? Diagnosis { get; set; } // Tanı/Teşhis (Vet)
        
        public bool IsActive { get; set; } = true;
        public TreatmentType TreatmentType { get; set; }

        // Mapped Prescriptions instead of single fields
        public ICollection<Prescription> Prescriptions { get; set; }
        
        // Surgery details
        public string? SurgeryName { get; set; }
        public DateTime? SurgeryDate { get; set; }
        public string? PreSurgeryNotes { get; set; } 
        
        public int? VeterinarianId { get; set; }
        [ForeignKey("VeterinarianId")]
        public User Veterinarian { get; set; }

        public decimal Cost { get; set; }
        public string? Notes { get; set; } 
    }

    public class Prescription
    {
        [Key]
        public int Id { get; set; }
        
        public int HealthLogId { get; set; }
        [ForeignKey("HealthLogId")]
        public HealthLog HealthLog { get; set; }

        public string MedicineName { get; set; }
        
        // Dosage fields
        public double DosageAmount { get; set; } // e.g. 2.5
        public string DosageUnit { get; set; } // "ml" or "adet"
        
        // Frequency fields
        public int FrequencyCount { get; set; } // e.g. 3 times
        public int FrequencyIntervalDays { get; set; } // e.g. 1 (daily) or 2 (every 2 days)
        
        // Date range
        public DateTime StartDate { get; set; } = DateTime.Today;
        public DateTime EndDate { get; set; }
        
        public ICollection<MedicineDose> MedicineDoses { get; set; }
    }

    public class MedicineDose
    {
        [Key]
        public int Id { get; set; }
        
        // Linked to specific Prescription now, not just generic log
        public int PrescriptionId { get; set; }
        [ForeignKey("PrescriptionId")]
        public Prescription Prescription { get; set; }

        public int GiverId { get; set; }
        [ForeignKey("GiverId")]
        public User Giver { get; set; }

        public DateTime TimeGiven { get; set; } = DateTime.Now;
    }

    public class InventoryItem
    {
        [Key]
        public int Id { get; set; }
        public string FeedType { get; set; } 
        public double Quantity { get; set; }
        public string Unit { get; set; } = "kg"; 
        
        [NotMapped]
        public double CriticalStockLevel { get; set; } 

        [NotMapped]
        public bool IsLowStock => Quantity <= CriticalStockLevel;
    }

    public enum TransactionType
    {
        In, 
        Out, 
        Adjustment 
    }

    public class FeedTransaction
    {
        [Key]
        public int Id { get; set; }
        public int InventoryItemId { get; set; }
        [ForeignKey("InventoryItemId")]
        public InventoryItem InventoryItem { get; set; }

        public string InvoiceId { get; set; } 
        public TransactionType Type { get; set; }
        public string SourceName { get; set; } 
        public double Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal TotalCost { get; set; }
        public DateTime Date { get; set; } = DateTime.Now;
    }

    public class FeedConsumption
    {
        [Key]
        public int Id { get; set; }
        public int AnimalId { get; set; }
        [ForeignKey("AnimalId")]
        public Animal Animal { get; set; }

        public double Quantity { get; set; }
        public string FeedType { get; set; } 
        public DateTime Date { get; set; } = DateTime.Now;
        public int CaregiverId { get; set; } 
    }

    public class Complaint
    {
        [Key]
        public int Id { get; set; }
        
        public int ComplainantId { get; set; }
        [ForeignKey("ComplainantId")]
        public User Complainant { get; set; } 

        public int AccusedId { get; set; }
        [ForeignKey("AccusedId")]
        public User Accused { get; set; } 

        public string Reason { get; set; }
        public DateTime Date { get; set; } = DateTime.Now;
    }

    // Shipment System Entities
    public enum InvoiceType { Sale, Return }
    public enum InvoiceFormat { EInvoice, EArchive }

    public class Shipment
    {
        [Key]
        public int Id { get; set; }
        
        // Invoice Information
        public string InvoiceNumber { get; set; } // Auto-generated
        public DateTime InvoiceDate { get; set; } = DateTime.Today;
        public InvoiceType InvoiceType { get; set; } = InvoiceType.Sale;
        public InvoiceFormat InvoiceFormat { get; set; } = InvoiceFormat.EInvoice;
        public string Currency { get; set; } = "TRY";
        public DateTime DispatchDate { get; set; } = DateTime.Today;
        public string WaybillNumber { get; set; }
        
        // Company Information
        public string SenderCompany { get; set; }
        public string ReceiverCompany { get; set; }
        
        // Navigation
        public ICollection<ShipmentItem> Items { get; set; }
    }

    public class ShipmentItem
    {
        [Key]
        public int Id { get; set; }
        
        public int ShipmentId { get; set; }
        [ForeignKey("ShipmentId")]
        public Shipment Shipment { get; set; }
        
        public string ProductCategory { get; set; } // e.g., "Canlı Balık - Japon"
        public double Quantity { get; set; }
        public string Unit { get; set; } = "kg";
    }
}
