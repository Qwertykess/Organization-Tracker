namespace Organization_Tracker_System.Services;

public record ScanResult(bool Success, string Message, string? DetectedText = null);

// Reads an ID photo, finds the matching registered person and marks them Present.
public interface IIdScanService
{
    Task<ScanResult> ScanAsync(string eventId, byte[] image, string fileName, string? officerId);
}
