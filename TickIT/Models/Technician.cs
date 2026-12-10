using System.ComponentModel.DataAnnotations;

namespace TickIT.Models
{
    public class Technician
    {
        [Key]
        public int TechnicianID { get; set; }
        public int UserID { get; set; }
        public string? Specialization { get; set; }
        public string? Availability { get; set; }

        public User User { get; set; } = null!;
        public ICollection<SupportTicket> AssignedTickets { get; set; } = new List<SupportTicket>();
    }
}
