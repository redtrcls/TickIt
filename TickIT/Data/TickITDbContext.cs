using Microsoft.EntityFrameworkCore;
using TickIT.Models;

namespace TickIT.Data
{
    public class TickITDbContext : DbContext
    {
        public TickITDbContext(DbContextOptions<TickITDbContext> options) : base(options) { }

        public DbSet<SupportTicket> SupportTickets { get; set; }
        public DbSet<Technician> Technicians { get; set; }
        public DbSet<TicketCategory> TicketCategories { get; set; }
        public DbSet<TicketStatusHistory> TicketStatusHistories { get; set; }
        public DbSet<TicketUpdate> TicketUpdates { get; set; }
        public DbSet<User> Users { get; set; }

    }
}
