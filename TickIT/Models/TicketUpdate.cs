using System.ComponentModel.DataAnnotations;

namespace TickIT.Models
{
    public class TicketUpdate
    {
        [Key]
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
