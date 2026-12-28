using System;
using System.Linq;
using Ancaria.Kern;

static class Start
{
    static int Main(string[] a)
    {
        Console.OutputEncoding = System.Text.Encoding.UTF8;
        var alle = typeof(IBefehl)
            .Assembly.GetTypes()
            .Where(t => !t.IsAbstract && typeof(IBefehl).IsAssignableFrom(t))
            .Select(t => (IBefehl)Activator.CreateInstance(t))
            .OrderBy(b => b.Name)
            .ToList();
        var b1 = a.Length > 0 ? alle.FirstOrDefault(b => b.Name == a[0]) : null;
        if (b1 == null)
        {
            foreach (var b in alle)
                Console.WriteLine(b.Name.PadRight(18) + b.Hilfe);
            return 2;
        }
        try
        {
            return b1.Ausfuehren(a.Skip(1).ToArray(), Console.Out);
        }
        catch (Exception e)
        {
            Console.Error.WriteLine(e.Message);
            return 1;
        }
    }
}
