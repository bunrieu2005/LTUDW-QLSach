using System;
using System.Collections.Generic;

namespace SLib23T1080001.Models.DTOs
{
    public class BookCopyRowDTO
    {
        public int BookCopyId { get; set; }
        public string Barcode { get; set; } = "";
        public string? LocationName { get; set; }
        public DateTime? AcquisitionDate { get; set; }
        public decimal? AcquisitionPrice { get; set; }
        public string CopyCondition { get; set; } = "";
        public string CopyStatus { get; set; } = "";
        public string? Notes { get; set; }
    }

    public class LocationOptionDTO
    {
        public int LocationId { get; set; }
        public string LocationName { get; set; } = "";
    }

    public class BookCopyInputDTO
    {
        public int BookId { get; set; }
        public string Barcode { get; set; } = "";
        public int? LocationId { get; set; }
        public DateTime? AcquisitionDate { get; set; }
        public decimal? AcquisitionPrice { get; set; }
        public string CopyCondition { get; set; } = "Good";
        public string? Notes { get; set; }
    }

    public class BookCopyPageDTO
    {
        public int BookId { get; set; }
        public string BookTitle { get; set; } = "";
        public List<BookCopyRowDTO> Copies { get; set; } = new();
        public List<LocationOptionDTO> Locations { get; set; } = new();
    }
}