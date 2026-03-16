using System;

namespace PNP_Mugshot.Models
{
    public class CriminalHistoryEntry
    {
        public string Region { get; set; }
        public DateTime? DateTaken { get; set; }
        public DateTime? DateOfArrest { get; set; }
        public string CaseNo { get; set; }
        public string PlaceOfArrest { get; set; }
        public string ChargeOrOffense { get; set; }
        public string FinalDisposition { get; set; }
        public string ArrestingOfficer { get; set; }
        public string IdentifyingMarks { get; set; }
    }

    public class ArrestInfo
    {
        public string PnpControlNr { get; set; }
        public DateTime? DateTaken { get; set; }

        public string Region { get; set; }
        public string Province { get; set; }
        public string City { get; set; }
        public string District { get; set; }
        public string Barangay { get; set; }
        public string PoliceStationNo { get; set; }
        public string BusinessAddress { get; set; }
        public string SignaturePersonFingerprinted { get; set; }
        public string SignatureOfficialTaking { get; set; }
        public string CourtDisposition { get; set; }

        public string CaseNo { get; set; }
        public string ArrestNo { get; set; }
        public string ChargeOrOffense { get; set; }
        public string PlaceOfArrest { get; set; }
        public DateTime? DateOfArrest { get; set; }
        public string ArrestingOfficers { get; set; }
        public string IdentifyingMarks { get; set; }
        public string PassportPhotoPath { get; set; }

        public CriminalHistoryEntry FirstOffense { get; set; } = new CriminalHistoryEntry();
        public CriminalHistoryEntry SecondOffense { get; set; } = new CriminalHistoryEntry();
        public CriminalHistoryEntry AlienNaturalized { get; set; } = new CriminalHistoryEntry();

        public string Remarks { get; set; }
    }
}
