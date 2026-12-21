using Microsoft.EntityFrameworkCore;
using Organization_Tracker_System.Data;
using Organization_Tracker_System.Models;

namespace Organization_Tracker_System.Tests.Helpers;

// A fresh in-memory database for each test, filled with the sample dataset (Data/SampleDataset.cs).
// No SQL Server needed.
public class TestDb
{
    private readonly DbContextOptions<SystemDbContext> options;

    public TestDb(bool seed = true)
    {
        options = new DbContextOptionsBuilder<SystemDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())   // unique name = separate database per test
            .Options;

        if (seed)
        {
            using var db = NewContext();
            SampleDataset.Seed(db);
        }
    }

    // Use one context for the service, and a new one to check what was really saved.
    public SystemDbContext NewContext() => new(options);
}
