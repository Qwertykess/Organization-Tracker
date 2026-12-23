namespace Organization_Tracker_System.Services;

// Stores uploaded ID images.
public interface IIdImageStore
{
    Task SaveAsync(string fileName, byte[] image);
}
