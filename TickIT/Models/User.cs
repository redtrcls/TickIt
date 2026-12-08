namespace TickIT.Models
{
    public class User
    {
        public int UserID { get; set; }
        public string FirstName { get; set; } = "";
        public string LastName { get; set; } = "";
        public string Username { get; set; } = "";
        public string Email { get; set; } = "";
        public string PasswordHash { get; set; } = "";
        public string Role { get; set; } = "";
        public string AccountStatus { get; set; } = "active";

        public Technician? Technician { get; set; }                 // 1 : 0..1
        public ICollection<SupportTicket> RequestedTickets { get; set; } = new List<SupportTicket>();
        public ICollection<TicketUpdate> TicketUpdates { get; set; } = new List<TicketUpdate>();
        public ICollection<TicketStatusHistory> StatusChanges { get; set; } = new List<TicketStatusHistory>();
    }
}