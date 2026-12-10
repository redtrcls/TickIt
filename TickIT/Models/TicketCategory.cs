<<<<<<< HEAD
﻿using System.ComponentModel.DataAnnotations;

namespace TickIT.Models
{
    public class TicketCategory
    {
        [Key]
=======
﻿namespace TickIT.Models
{
    public class TicketCategory
    {
>>>>>>> 602263d45a9bebc7586e55c05f2dc55c135a2a4e
        public int CategoryID { get; set; }
        public string CategoryName { get; set; } = "";
        public string? CategoryDescription { get; set; }
        public bool IsActive { get; set; } = true;

        public ICollection<SupportTicket> Tickets { get; set; } = new List<SupportTicket>();
    }
}

