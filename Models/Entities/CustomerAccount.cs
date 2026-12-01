using NationalBankSystem.Models.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace NationalBankSystem.Models.Entities
{
    public class CustomerAccount
    {
        public int CustomerId { get; set; }               
        public string AccountNumber { get; set; } = null!; 

        public OwnershipType OwnershipType { get; set; }
        public DateTime OwnershipStartDate { get; set; }
        public AccountStatus AccountStatus { get; set; }

        public Customer Customer { get; set; } = null!;
        public Account Account { get; set; } = null!;
    }
}
