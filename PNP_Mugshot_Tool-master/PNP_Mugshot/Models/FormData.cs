namespace PNP_Mugshot.Models
{
    public class FormData
    {
        public PersonInfo Person { get; set; }
        public ArrestInfo Arrest { get; set; }

        public byte[] MugshotFrontBytes { get; set; }
        public byte[] MugshotSideLeftBytes { get; set; }
        public byte[] MugshotSideRightBytes { get; set; }
        public byte[] MugshotWholeBodyBytes { get; set; }
        public byte[] PassportPhotoBytes { get; set; }
    }
}
