using TickIT.Models;

namespace TickIT.Services;

public sealed class InMemoryUserStore
{
    private readonly User _requester = new()
    {
        UserID = 1,
        FirstName = "Demo",
        LastName = "Requester",
        Username = "requester",
        Email = "requester@tickit.local",
        ContactNumber = "555-0101",
        Department = "Operations",
        Role = "Requester"
    };

    private readonly Technician _technician;

    public InMemoryUserStore()
    {
        var technicianUser = new User
        {
            UserID = 2,
            FirstName = "Demo",
            LastName = "Technician",
            Username = "technician",
            Email = "technician@tickit.local",
            ContactNumber = "555-0102",
            Department = "IT Support",
            Role = "Technician"
        };

        _technician = new Technician
        {
            TechnicianID = 1,
            UserID = technicianUser.UserID,
            User = technicianUser,
            Specialization = "Technical Support",
            Availability = "Available"
        };

        technicianUser.Technician = _technician;
    }

    public User GetRequester(int userId)
    {
        return _requester.UserID == userId
            ? _requester
            : throw new KeyNotFoundException("Requester was not found.");
    }

    public Technician GetTechnician(int technicianId)
    {
        return _technician.TechnicianID == technicianId
            ? _technician
            : throw new KeyNotFoundException("Technician was not found.");
    }
}
