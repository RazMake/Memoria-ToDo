namespace Memoria.ToDo.Android.Configure;

/// <summary>Which key buttons App Identity shows, and whether the key's text shows.</summary>
internal sealed class KeyButtons(ConfigureSetup setup, bool keyShown)
{
    /// <summary>Whether the key's text is asked for. A fresh open passes false; a rotation passes what it kept.</summary>
    public bool KeyShown { get; private set; } = keyShown;

    private bool HasKey => setup.PublicKey is not null;

    public bool GenerateVisible => !HasKey;
    public bool ShowHideVisible => HasKey;
    public bool ShareVisible => HasKey;
    public bool CopyVisible => HasKey;

    /// <summary>"Show key" while hidden, "Hide key" while shown.</summary>
    public string ShowHideLabel => KeyShown ? "Hide key" : "Show key";

    public bool KeyTextVisible => KeyShown && HasKey;
    public string? KeyText => setup.PublicKey;

    public void ToggleKeyShown() => KeyShown = !KeyShown;
}
