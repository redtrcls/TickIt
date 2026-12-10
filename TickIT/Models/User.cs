<<<<<<< HEAD
﻿using System.ComponentModel.DataAnnotations;

namespace TickIT.Models
{
    public class User
    {
        [Key]
=======
﻿namespace TickIT.Models
{
    public class User
    {
>>>>>>> 602263d45a9bebc7586e55c05f2dc55c135a2a4e
        public int UserID { get; set; }

        public string FirstName { get; set; } = "";
        public string LastName { get; set; } = "";
        public string Username { get; set; } = "";
        public string Email { get; set; } = "";
        public string PasswordHash { get; set; } = "";

        public string ContactNumber { get; set; } = "";
        public string Department { get; set; } = "";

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
