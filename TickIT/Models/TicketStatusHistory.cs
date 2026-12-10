<<<<<<< HEAD
﻿using System.ComponentModel.DataAnnotations;

namespace TickIT.Models
{
    public class TicketStatusHistory
    {
        [Key]
=======
﻿namespace TickIT.Models
{
    public class TicketStatusHistory
    {
>>>>>>> 602263d45a9bebc7586e55c05f2dc55c135a2a4e
        public int HistoryID { get; set; }
        public int TicketID { get; set; }
        public int ChangedBy { get; set; }
        public string? OldStatus { get; set; }
        public string NewStatus { get; set; } = "";
        public DateTime DateChanged { get; set; } = DateTime.Now;

        public SupportTicket Ticket { get; set; } = null!;
        public User ChangedByUser { get; set; } = null!;
    }
}
