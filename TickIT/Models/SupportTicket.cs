<<<<<<< HEAD
﻿using System.ComponentModel.DataAnnotations;

namespace TickIT.Models
{
    public class SupportTicket
    {
        [Key]
=======
﻿namespace TickIT.Models
{
    public class SupportTicket
    {
>>>>>>> 602263d45a9bebc7586e55c05f2dc55c135a2a4e
        public int TicketID { get; set; }
        public int RequesterID { get; set; }
        public int CategoryID { get; set; }
        public int? AssignedTechnicianID { get; set; }   // nullable = unassigned
        public string Subject { get; set; } = "";
        public string? Description { get; set; }
        public string Priority { get; set; } = "";
        public string Status { get; set; } = "open";
        public DateTime DateSubmitted { get; set; } = DateTime.Now;
        public DateTime? LastUpdated { get; set; }
        public DateTime? ResolvedDate { get; set; }
        public DateTime? ClosedDate { get; set; }

        public User Requester { get; set; } = null!;
        public TicketCategory Category { get; set; } = null!;
        public Technician? AssignedTechnician { get; set; }
        public ICollection<TicketUpdate> Updates { get; set; } = new List<TicketUpdate>();
        public ICollection<TicketStatusHistory> StatusHistory { get; set; } = new List<TicketStatusHistory>();
    }
}
