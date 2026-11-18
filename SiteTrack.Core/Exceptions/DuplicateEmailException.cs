namespace SiteTrack.Core.Exceptions
{
    public class DuplicateEmailException : Exception
    {
        public DuplicateEmailException()
            : base("Email already exists.")
        {
        }
    }
}