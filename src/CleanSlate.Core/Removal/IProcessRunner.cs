namespace CleanSlate.Core.Removal;

public interface IProcessRunner
{
    int Run(string fileName, string arguments);
}
