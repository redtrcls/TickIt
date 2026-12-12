
using System.ComponentModel.DataAnnotations;

namespace TickIT.Models
{
    public class User
    {
        [Key]
        public int UserID { get; set; }

        [Required]
        public string FirstName { get; set; } = "";

        [Required]
        public string LastName { get; set; } = "";

        [Required]
        public string Username { get; set; } = "";

        [Required]
        [EmailAddress]
        public string Email { get; set; } = "";

        [Required]
        public string PasswordHash { get; set; } = "";

        public string ContactNumber { get; set; } = "";

        public string Address { get; set; } = "";

        public string Department { get; set; } = "General";

        public string Role { get; set; } = "user";

        public string AccountStatus { get; set; } = "active";

        // Technician relationship
        public Technician? Technician { get; set; }

        // Ticket relationships
        public ICollection<SupportTicket> RequestedTickets { get; set; }
            = new List<SupportTicket>();

        public ICollection<TicketUpdate> TicketUpdates { get; set; }
            = new List<TicketUpdate>();

        public ICollection<TicketStatusHistory> StatusChanges { get; set; }
            = new List<TicketStatusHistory>();
    }
}
