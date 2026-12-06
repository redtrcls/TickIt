namespace TickIT.Models
{
    public class TicketCategory
    {
        public int CategoryID { get; set; }
        public string CategoryName { get; set; } = "";
        public string? CategoryDescription { get; set; }
        public bool IsActive { get; set; } = true;

        public ICollection<SupportTicket> Tickets { get; set; } = new List<SupportTicket>();
    }
}

