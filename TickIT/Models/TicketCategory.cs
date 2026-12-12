using System.ComponentModel.DataAnnotations;

namespace TickIT.Models
{
    public class TicketCategory
    {
        [Key]
        public int CategoryID { get; set; }
        public string CategoryName { get; set; } = "";
        public string? CategoryDescription { get; set; }
        public bool IsActive { get; set; } = true;

        public ICollection<SupportTicket> Tickets { get; set; } = new List<SupportTicket>();
    }
}

