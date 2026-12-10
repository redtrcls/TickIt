<<<<<<< HEAD
﻿using System.ComponentModel.DataAnnotations;

namespace TickIT.Models
{
    public class Technician
    {
        [Key]
=======
﻿namespace TickIT.Models
{
    public class Technician
    {
>>>>>>> 602263d45a9bebc7586e55c05f2dc55c135a2a4e
        public int TechnicianID { get; set; }
        public int UserID { get; set; }
        public string? Specialization { get; set; }
        public string? Availability { get; set; }

        public User User { get; set; } = null!;
        public ICollection<SupportTicket> AssignedTickets { get; set; } = new List<SupportTicket>();
    }
}
