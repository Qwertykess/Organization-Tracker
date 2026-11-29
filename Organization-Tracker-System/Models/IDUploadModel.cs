using System;
using System.ComponentModel.DataAnnotations;

namespace Organization_Tracker_System.Models;

public class IDUploadModel
{
    // OCR Detection
    [Required, StringLength(255)]
    public string imageFileID { get; set; } = string.Empty;
    [StringLength(100)]
    public string? detectedNameByOCR { get; set; }
}
