namespace AudioBookGenerator.Platform;

public interface IErrorLog
{
    void Write(string context, Exception exception);
}
