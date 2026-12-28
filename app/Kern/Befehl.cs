using System;
using System.IO;

namespace Ancaria.Kern
{
    public interface IBefehl
    {
        string Name { get; }
        string Hilfe { get; }
        int Ausfuehren(string[] argumente, TextWriter aus);
    }
}
