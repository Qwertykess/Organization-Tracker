namespace Organization_Tracker_System.Services;

// Saves ID images in a private folder (not wwwroot, so they can't be opened from the browser).
public class LocalIdImageStore(IHostEnvironment env) : IIdImageStore
{
    public async Task SaveAsync(string fileName, byte[] image)
    {
        string folder = Path.Combine(env.ContentRootPath, "UploadedIds");
        Directory.CreateDirectory(folder);

        await File.WriteAllBytesAsync(Path.Combine(folder, fileName), image);
    }
}
