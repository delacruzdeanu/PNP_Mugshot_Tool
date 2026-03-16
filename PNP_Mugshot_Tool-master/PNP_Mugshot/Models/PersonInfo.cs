using System;

namespace PNP_Mugshot.Models
{
    public class PersonInfo
    {
        public string PnpControlNumber { get; set; }
        public string Classification { get; set; }
        public string ClassBox1 { get; set; }
        public string ClassBox2 { get; set; }
        public string ClassBox3 { get; set; }
        public string ClassBox4 { get; set; }
        public string ClassBox5 { get; set; }
        public string LastName { get; set; }
        public string FirstName { get; set; }
        public string MiddleName { get; set; }
        public string NickName { get; set; }
        public string BarCodeNr { get; set; }
        public string Address { get; set; }
        public DateTime? DateOfBirth { get; set; }
        public string Sex { get; set; }
        public string PlaceOfBirth { get; set; }
        public string Citizenship { get; set; }
        public string Occupation { get; set; }
        public string Fpc { get; set; }
        public string Build { get; set; }
        public string BloodType { get; set; }
        public string Ref { get; set; }
        public string PoliceStation { get; set; }
        public string ArrestNr { get; set; }
        public string BarcodeNumber { get; set; }
        public string MugshotFrontPath { get; set; }
        public string MugshotSideLeftPath { get; set; }
        public string MugshotSideRightPath { get; set; }
        public string MugshotWholeBodyPath { get; set; }
    }
}
