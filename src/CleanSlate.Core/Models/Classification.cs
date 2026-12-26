namespace CleanSlate.Core.Models;

public enum Classification
{
    Protected,
    Caution,
    Removable
}

public enum ProgramSource
{
    RegistryHklm64,
    RegistryHklmWow6432,
    RegistryHkcu,
    Appx
}
