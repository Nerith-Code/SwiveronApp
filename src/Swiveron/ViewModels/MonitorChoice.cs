using System;

namespace Swiveron.ViewModels;

public sealed record MonitorChoice(Guid? Id, string Label)
{
    public static readonly MonitorChoice DontChange = new(null, "Don't change");
}