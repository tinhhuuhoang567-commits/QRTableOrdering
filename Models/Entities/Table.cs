using System;
using System.ComponentModel.DataAnnotations;

namespace QRTableOrdering.Models.Entities
{
    public class Table
    {
        public int TableID { get; set; }
        [Required, StringLength(30)] public string TableCode { get; set; }
        [Required, StringLength(80)] public string TableName { get; set; }
        [StringLength(80)] public string AreaName { get; set; }
        public string Status { get; set; }
        public bool IsOrderingEnabled { get; set; }
        public bool IsActive { get; set; }
        public string QrToken { get; set; }
        public long? ActiveSessionID { get; set; }
    }
}
