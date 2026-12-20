using System.ComponentModel.DataAnnotations;

namespace TickIT.Models
{
    public class User
    {
        [Key]
        public int UserID { get; set; }

        public string FirstName { get; set; } = "";
        public string LastName { get; set; } = "";

        [Required]
        [EmailAddress]
        public string Email { get; set; } = "";
        public string PasswordHash { get; set; } = "";

        public string ContactNumber { get; set; } = "";

        public string Department { get; set; } = "General";

        public string Role { get; set; } = "user";

        public string Role { get; set; } = "";
        public string AccountStatus { get; set; } = "active";

        // Technician relationship (1 : 0..1)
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
