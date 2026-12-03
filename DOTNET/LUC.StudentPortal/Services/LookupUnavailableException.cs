namespace LUC.StudentPortal.Services;

public class LookupUnavailableException : Exception
{
    public LookupUnavailableException(string message) : base(message) { }
}