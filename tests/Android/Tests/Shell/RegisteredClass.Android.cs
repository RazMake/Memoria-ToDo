namespace Memoria.ToDo.Android.Shell.Tests;

internal static class RegisteredClass
{
    public static Java.Lang.Class? Find(string name) =>
        Java.Lang.Class.ForName(name, true, global::Android.App.Application.Context.ClassLoader);
}
