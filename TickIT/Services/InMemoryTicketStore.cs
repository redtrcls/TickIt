using TickIT.Models;

namespace TickIT.Services;

public sealed class InMemoryTicketStore
{
    private readonly object _sync = new();
    private readonly List<TicketCategory> _categories = new()
    {
        new TicketCategory { CategoryID = 1, CategoryName = "Hardware" },
        new TicketCategory { CategoryID = 2, CategoryName = "Software" },
        new TicketCategory { CategoryID = 3, CategoryName = "Network" },
        new TicketCategory { CategoryID = 4, CategoryName = "Account Access" },
        new TicketCategory { CategoryID = 5, CategoryName = "Other" }
    };

    private readonly List<SupportTicket> _tickets = new();
    private int _nextTicketId = 1;

    public IReadOnlyList<TicketCategory> GetActiveCategories()
    {
        lock (_sync)
        {
            return _categories.Where(category => category.IsActive).ToList();
        }
    }

    public IReadOnlyList<SupportTicket> GetTicketsForTechnician(int technicianId)
    {
        lock (_sync)
        {
            return _tickets
                .Where(ticket => ticket.AssignedTechnicianID == technicianId)
                .OrderByDescending(ticket => ticket.DateSubmitted)
                .ToList();
        }
    }

    public SupportTicket? GetTicketForTechnician(int technicianId, int ticketId)
    {
        lock (_sync)
        {
            return _tickets.SingleOrDefault(ticket =>
                ticket.AssignedTechnicianID == technicianId && ticket.TicketID == ticketId);
        }
    }

    public bool UpdateStatus(int technicianId, int ticketId, string status)
    {
        var validStatuses = new[] { "Open", "In Progress", "Resolved", "Closed" };

        if (!validStatuses.Contains(status))
        {
            return false;
        }

        lock (_sync)
        {
            var ticket = _tickets.SingleOrDefault(item =>
                item.AssignedTechnicianID == technicianId && item.TicketID == ticketId);

            if (ticket is null)
            {
                return false;
            }

            ticket.Status = status;
            ticket.LastUpdated = DateTime.Now;
            return true;
        }
    }

    public SupportTicket? GetTicketForRequester(int requesterId, int ticketId)
    {
        lock (_sync)
        {
            return _tickets.SingleOrDefault(ticket =>
                ticket.RequesterID == requesterId && ticket.TicketID == ticketId);
        }
    }

    public IReadOnlyList<SupportTicket> GetTicketsForRequester(int requesterId)
    {
        lock (_sync)
        {
            return _tickets
                .Where(ticket => ticket.RequesterID == requesterId)
                .OrderByDescending(ticket => ticket.DateSubmitted)
                .ToList();
        }
    }

    public SupportTicket AddTicket(int requesterId, string subject, int categoryId, string priority, string description)
    {
        lock (_sync)
        {
            var category = _categories.SingleOrDefault(item => item.CategoryID == categoryId && item.IsActive)
                ?? throw new ArgumentException("The selected category does not exist.", nameof(categoryId));

            var ticket = new SupportTicket
            {
                TicketID = _nextTicketId++, 
                RequesterID = requesterId,
                CategoryID = category.CategoryID,
                AssignedTechnicianID = 1,
                Category = category,
                Subject = subject.Trim(),
                Priority = priority,
                Description = description.Trim(),
                Status = "Open",
                DateSubmitted = DateTime.Now
            };

            _tickets.Add(ticket);
            return ticket;
        }
    }
}
