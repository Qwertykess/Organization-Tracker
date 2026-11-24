using System;

namespace Organization_Tracker_System.Models;

public class IDUploadModel
{
    // OCR Detection
    public string? imageFileID { get; set; }
    public string? detectedNameByOCR { get; set; }
}
