<<<<<<< HEAD
﻿using System.ComponentModel.DataAnnotations;

namespace TickIT.Models
{
    public class TicketUpdate
    {
        [Key]
=======
﻿namespace TickIT.Models
{
    public class TicketUpdate
    {
>>>>>>> 602263d45a9bebc7586e55c05f2dc55c135a2a4e
        public int UpdateID { get; set; }
        public int TicketID { get; set; }
        public int UserID { get; set; }
        public string UpdateType { get; set; } = "";
        public string? Content { get; set; }
        public DateTime DateUpdated { get; set; } = DateTime.Now;

        public SupportTicket Ticket { get; set; } = null!;
        public User User { get; set; } = null!;
    }
}
