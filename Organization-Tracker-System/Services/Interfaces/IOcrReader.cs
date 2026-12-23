namespace Organization_Tracker_System.Services;

// Reads the text in an image.
public interface IOcrReader
{
    Task<string> ReadText(byte[] imageBytes);
}
