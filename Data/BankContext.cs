using Microsoft.EntityFrameworkCore;
using NationalBankSystem.Models.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace NationalBankSystem.Data
{
    public class BankContext : DbContext
    {
        public DbSet<Branch> Branches => Set<Branch>();
        public DbSet<Manager> Managers => Set<Manager>();
        public DbSet<Customer> Customers => Set<Customer>();
        public DbSet<Account> Accounts => Set<Account>();
        public DbSet<CustomerAccount> CustomerAccounts => Set<CustomerAccount>();
        public DbSet<Transaction> Transactions => Set<Transaction>();

        protected override void OnConfiguring(DbContextOptionsBuilder options)
            => options.UseSqlServer(
                "Server=.;Database=NationalBankDb;Trusted_Connection=True;TrustServerCertificate=True");

        protected override void OnModelCreating(ModelBuilder mb)
        {
            //Branch
            mb.Entity<Branch>(e =>
            {
                e.HasKey(b => b.Code);
                e.Property(b => b.Code).HasMaxLength(10);
                e.Property(b => b.Name).HasMaxLength(100).IsRequired();
                e.Property(b => b.Address).HasMaxLength(250).IsRequired();
                e.Property(b => b.PhoneNumber).HasMaxLength(20).IsRequired();


                e.HasOne(b => b.Manager)
                 .WithOne(m => m.Branch)
                 .HasForeignKey<Manager>(m => m.BranchCode)
                 .OnDelete(DeleteBehavior.Restrict);


                e.HasMany(b => b.Accounts)
                 .WithOne(a => a.Branch)
                 .HasForeignKey(a => a.BranchCode)
                 .OnDelete(DeleteBehavior.Restrict);
            });
            //Manager
            mb.Entity<Manager>(e =>
            {
                e.Property(m => m.FullName).HasMaxLength(100).IsRequired();
                e.Property(m => m.Email).HasMaxLength(100).IsRequired();
                e.Property(m => m.PhoneNumber).HasMaxLength(20).IsRequired();
                e.Property(m => m.HireDate).HasColumnType("date");
            });
            //Customer
            mb.Entity<Customer>(e =>
            {
                e.Property(c => c.FullName).HasMaxLength(100).IsRequired();
                e.Property(c => c.NationalId).HasMaxLength(14).IsRequired();
                e.HasIndex(c => c.NationalId).IsUnique();
                e.Property(c => c.Email).HasMaxLength(100).IsRequired();
                e.Property(c => c.PhoneNumber).HasMaxLength(20).IsRequired();
                e.Property(c => c.Address).HasMaxLength(250).IsRequired();
                e.Property(c => c.DateOfBirth).HasColumnType("date");
                e.Property(c => c.CustomerType).HasConversion<string>().HasMaxLength(20);
            });

            //Account

            mb.Entity<Account>(e =>
            {
                e.HasKey(a => a.AccountNumber);
                e.Property(a => a.AccountNumber).HasMaxLength(20);
                e.Property(a => a.CurrentBalance).HasColumnType("decimal(18,2)");
                e.Property(a => a.AccountType).HasConversion<string>().HasMaxLength(20);
                e.Property(a => a.OpeningDate).HasColumnType("date");
            });

            //CustomerAccount

            mb.Entity<CustomerAccount>(e =>
            {
                e.HasKey(ca => new { ca.CustomerId, ca.AccountNumber });

                e.HasOne(ca => ca.Customer)
                 .WithMany(c => c.CustomerAccounts)
                 .HasForeignKey(ca => ca.CustomerId)
                 .OnDelete(DeleteBehavior.Restrict);

                e.HasOne(ca => ca.Account)
                 .WithMany(a => a.CustomerAccounts)
                 .HasForeignKey(ca => ca.AccountNumber)
                 .OnDelete(DeleteBehavior.Restrict);

                e.Property(ca => ca.OwnershipType).HasConversion<string>().HasMaxLength(20);
                e.Property(ca => ca.AccountStatus).HasConversion<string>().HasMaxLength(20);
                e.Property(ca => ca.OwnershipStartDate).HasColumnType("date");
            });

            //Transaction

            mb.Entity<Transaction>(e =>
            {
                e.HasKey(t => t.TransactionNumber);
                e.Property(t => t.Amount).HasColumnType("decimal(18,2)");
                e.Property(t => t.Note).HasMaxLength(250);
                e.Property(t => t.TransactionType).HasConversion<string>().HasMaxLength(20);

                e.HasOne(t => t.Account)
                 .WithMany(a => a.Transactions)
                 .HasForeignKey(t => t.AccountNumber)
                 .OnDelete(DeleteBehavior.Restrict);
            });

            //Seeding

            mb.Entity<Branch>().HasData(
            new Branch { Code = "CAI-01", Name = "Cairo Main Branch", Address = "10 Tahrir St, Cairo", PhoneNumber = "0225555555" },
            new Branch { Code = "ALX-01", Name = "Alexandria Branch", Address = "25 Corniche Rd, Alexandria", PhoneNumber = "0345555555" },
            new Branch { Code = "GIZ-01", Name = "Giza Branch", Address = "5 Pyramids Rd, Giza", PhoneNumber = "0235555555" });

            mb.Entity<Manager>().HasData(
                new Manager { Id = 1, FullName = "Khaled Hassan", Email = "khaled@nbg.com", PhoneNumber = "01011111111", HireDate = new DateTime(2015, 3, 1), BranchCode = "CAI-01" },
                new Manager { Id = 2, FullName = "Sara Mostafa", Email = "sara@nbg.com", PhoneNumber = "01022222222", HireDate = new DateTime(2018, 7, 15), BranchCode = "ALX-01" },
                new Manager { Id = 3, FullName = "Omar Fathy", Email = "omar@nbg.com", PhoneNumber = "01033333333", HireDate = new DateTime(2020, 1, 10), BranchCode = "GIZ-01" });
        }
    }
}
