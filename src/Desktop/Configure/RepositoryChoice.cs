namespace Memoria.ToDo.Desktop.Configure;

/// <summary>Which repository change the user chose: to clone one, to use a clone the device already has, or to use a repository another Memoria app uses.</summary>
internal enum RepositoryChoice
{
    None,
    Clone,
    UseExisting,
    UseSharedRepository,
}
