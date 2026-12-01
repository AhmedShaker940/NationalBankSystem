using Microsoft.EntityFrameworkCore;
using NationalBankSystem.Data;
using NationalBankSystem.Models.Entities;
using NationalBankSystem.Models.Enums;

using var db = new BankContext();

while (true)
{
    Console.Clear();
    PrintMenu();
    var choice = Console.ReadLine()?.Trim();

    try
    {
        switch (choice)
        {
            case "1": AddCustomer(); break;
            case "2": OpenAccount(); break;
            case "3": UpdateStatus(); break;
            case "4": RemoveAccount(); break;
            case "5": ListCustomers(); break;
            case "0":
                db.Dispose();   
                Console.WriteLine("Goodbye!");
                return;
            default:
                Error("Invalid choice, please enter 0-5.");
                break;
        }
    }
    catch (DbUpdateException ex)
    {
        Error("Database error: " + (ex.InnerException?.Message ?? ex.Message));
    }
    catch (Exception ex)
    {
        Error("Unexpected error: " + ex.Message);
    }

    Console.WriteLine("\nPress any key to return to the menu...");
    Console.ReadKey(true);
}


void PrintMenu()
{
    Console.WriteLine("========================================");
    Console.WriteLine("   National Bank - Management");
    Console.WriteLine("========================================");
    Console.WriteLine("  1) Add a new Customer");
    Console.WriteLine("  2) Open a new Account for a Customer");
    Console.WriteLine("  3) Update Account Status (Active / Closed)");
    Console.WriteLine("  4) Remove an Account from a Customer");
    Console.WriteLine("  5) List all Customers (with accounts)");
    Console.WriteLine("  0) Exit");
    Console.WriteLine("----------------------------------------");
    Console.Write("  Enter choice: ");
}


void AddCustomer()
{
    Console.WriteLine("--- Add New Customer ---");
    var name = ReadRequired("Full Name      : ", 100);
    var nid = ReadNationalId("National ID    : ");
    var dob = ReadDate("Date of Birth  : (yyyy-MM-dd) ");
    var email = ReadEmail("Email          : ");
    var phone = ReadPhone("Phone          : ");
    var address = ReadRequired("Address        : ", 250);
    Console.WriteLine("Customer Type:\n    1) Individual\n    2) Business");
    var type = (CustomerType)ReadMenuChoice("  Choice: ", 1, 2);

    var customer = new Customer
    {
        FullName = name,
        NationalId = nid,
        DateOfBirth = dob,
        Email = email,
        PhoneNumber = phone,
        Address = address,
        CustomerType = type
    };
    db.Customers.Add(customer);
    db.SaveChanges();
    Success($"Customer created successfully. CustomerId = {customer.Id}");
}


void OpenAccount()
{
    Console.WriteLine("--- Open New Account ---");
    var accNo = ReadRequired("Account Number : ", 20);
    if (db.Accounts.Any(a => a.AccountNumber == accNo))
    { Error($"Account '{accNo}' already exists."); return; }

    Console.WriteLine("Account Type:\n    1) Savings\n    2) Current\n    3) Business");
    var accType = (AccountType)ReadMenuChoice("  Choice: ", 1, 3);
    var branchCode = ReadRequired("Branch Code    : ", 10).ToUpper();
    var customerId = ReadInt("Customer Id    : ");
    Console.WriteLine("Ownership Role:\n    1) Primary\n    2) CoHolder");
    var role = (OwnershipType)ReadMenuChoice("  Choice: ", 1, 2);

    Info($"Validating branch '{branchCode}' and customer #{customerId}...");
    if (!db.Branches.Any(b => b.Code == branchCode))
    { Error($"Branch '{branchCode}' does not exist."); return; }
    if (!db.Customers.Any(c => c.Id == customerId))
    { Error($"Customer #{customerId} does not exist."); return; }

    var account = new Account
    {
        AccountNumber = accNo,
        AccountType = accType,
        BranchCode = branchCode,
        CurrentBalance = 0,
        OpeningDate = DateTime.Today
    };
    account.CustomerAccounts.Add(new CustomerAccount
    {
        CustomerId = customerId,
        OwnershipType = role,
        OwnershipStartDate = DateTime.Today,
        AccountStatus = AccountStatus.Active
    });
    db.Accounts.Add(account);
    db.SaveChanges();
    Success($"Account '{accNo}' created and linked to customer {customerId} as {role} owner.");
}


void UpdateStatus()
{
    Console.WriteLine("--- Update Account Status ---");
    var accNo = ReadRequired("Account Number : ", 20);
    var customerId = ReadInt("Customer Id    : ");

    var link = db.CustomerAccounts.Find(customerId, accNo);
    if (link is null) { Error("No ownership link found for this account/customer."); return; }

    Console.WriteLine("New Status:\n    1) Active\n    2) Closed");
    link.AccountStatus = (AccountStatus)ReadMenuChoice("  Choice: ", 1, 2);
    db.SaveChanges();
    Success($"Status updated to {link.AccountStatus}.");
}


void RemoveAccount()
{
    Console.WriteLine("--- Remove Account From Customer ---");
    var accNo = ReadRequired("Account Number : ", 20);
    var customerId = ReadInt("Customer Id    : ");

    var link = db.CustomerAccounts.Find(customerId, accNo);
    if (link is null) { Error("No ownership link found for this account/customer."); return; }

    db.CustomerAccounts.Remove(link);
    db.SaveChanges();
    Success("  Ownership link deleted.");

    // if no other owners remain, remove the account too
    if (!db.CustomerAccounts.Any(ca => ca.AccountNumber == accNo))
    {
        var acc = db.Accounts.Find(accNo);
        if (acc != null)
        {
            db.Accounts.Remove(acc);
            db.SaveChanges();
            Info($"      That was the last owner - account '{accNo}' was also removed.");
        }
    }
}


void ListCustomers()
{
    Console.WriteLine("--- All Customers ---\n");
    var customers = db.Customers
        .AsNoTracking()
        .Include(c => c.CustomerAccounts)
            .ThenInclude(ca => ca.Account)
                .ThenInclude(a => a.Branch)
        .OrderBy(c => c.Id)
        .ToList();

    if (customers.Count == 0) { Console.WriteLine("  (no customers)"); return; }

    foreach (var c in customers)
    {
        Console.WriteLine($"  #{c.Id} {c.FullName} ({c.CustomerType})");
        if (c.CustomerAccounts.Count == 0)
        {
            Console.WriteLine("      (no accounts)");
            continue;
        }
        foreach (var ca in c.CustomerAccounts)
        {
            var a = ca.Account;
            Console.WriteLine(
                $"      {a.AccountNumber,-10} {a.AccountType,-9} Balance: {a.CurrentBalance,12:N2}   " +
                $"{ca.OwnershipType,-8} {ca.AccountStatus,-7} @ {a.Branch.Name}");
        }
    }
}


string ReadRequired(string prompt, int maxLen)
{
    while (true)
    {
        Console.Write(prompt);
        var s = Console.ReadLine()?.Trim();
        if (!string.IsNullOrEmpty(s) && s.Length <= maxLen) return s;
        Error($"Value is required (max {maxLen} chars). Try again.");
    }
}

int ReadInt(string prompt)
{
    while (true)
    {
        Console.Write(prompt);
        if (int.TryParse(Console.ReadLine(), out var n) && n > 0) return n;
        Error("Please enter a valid positive number.");
    }
}

int ReadMenuChoice(string prompt, int min, int max)
{
    while (true)
    {
        Console.Write(prompt);
        if (int.TryParse(Console.ReadLine(), out var n) && n >= min && n <= max) return n;
        Error($"Please choose a number between {min} and {max}.");
    }
}

DateTime ReadDate(string prompt)
{
    while (true)
    {
        Console.Write(prompt);
        if (DateTime.TryParseExact(Console.ReadLine(), "yyyy-MM-dd",
                System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.None, out var d)
            && d < DateTime.Today && d > DateTime.Today.AddYears(-120))
            return d;
        Error("Invalid date. Use format yyyy-MM-dd (a past date).");
    }
}

string ReadNationalId(string prompt)
{
    while (true)
    {
        Console.Write(prompt);
        var s = Console.ReadLine()?.Trim();
        if (s is { Length: 14 } && s.All(char.IsDigit))
        {
            if (db.Customers.Any(c => c.NationalId == s))
            { Error("A customer with this National ID already exists."); continue; }
            return s;
        }
        Error("National ID must be exactly 14 digits.");
    }
}

string ReadEmail(string prompt)
{
    while (true)
    {
        Console.Write(prompt);
        var s = Console.ReadLine()?.Trim();
        if (!string.IsNullOrEmpty(s) && s.Contains('@') && s.Contains('.') && !s.Contains(' ')) return s;
        Error("Invalid email format.");
    }
}

string ReadPhone(string prompt)
{
    while (true)
    {
        Console.Write(prompt);
        var s = Console.ReadLine()?.Trim();
        if (s is { Length: >= 8 and <= 15 } && s.All(char.IsDigit)) return s;
        Error("Phone must be 8-15 digits.");
    }
}


void Success(string m) => Print(m, ConsoleColor.Green);
void Error(string m) => Print(m, ConsoleColor.Red);
void Info(string m) => Print(m, ConsoleColor.Cyan);
void Print(string m, ConsoleColor c)
{
    Console.ForegroundColor = c;
    Console.WriteLine(m);
    Console.ResetColor();
}