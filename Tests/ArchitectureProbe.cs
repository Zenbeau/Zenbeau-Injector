using System;
using System.Threading;

// Compile this helper for each architecture to verify filtering with real processes.
class ArchitectureProbe
{
    static void Main(string[] args)
    {
        using (var stop = EventWaitHandle.OpenExisting(args[0]))
            stop.WaitOne(TimeSpan.FromSeconds(90));
    }
}
