using System;
using System.IO;
using OneSTools.EventLog.Exporter.Core;

var dir = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N")));
try
{
    const string name = "20250301000000.lgp";
    var path = Path.Combine(dir.FullName, name);
    File.WriteAllBytes(path, new byte[128]);
    File.WriteAllBytes(Path.Combine(dir.FullName, "20250302000000.lgp"), new byte[96]);
    EventLogPosition At(long offset, string file = name) => new EventLogPosition(file, offset, 21, 17);
    string Resolve(CheckpointMode mode, EventLogPosition p) => CheckpointPolicy.Resolve(mode, dir.FullName, p);
    void Check(bool success) { if (!success) throw new Exception("Unexpected checkpoint decision"); }
    void Reject<T>(Action action) where T : Exception
    {
        try { action(); }
        catch (T) { return; }
        throw new Exception("Expected " + typeof(T).Name);
    }

    Check(Resolve(CheckpointMode.Legacy, null) == null);
    Check(Resolve(CheckpointMode.Validate, null) == null);
    Reject<InvalidDataException>(() => Resolve(CheckpointMode.Require, null));
    Reject<ArgumentOutOfRangeException>(() => Resolve((CheckpointMode)99, null));
    foreach (var mode in new[] { CheckpointMode.Validate, CheckpointMode.Require })
    {
        Check(Resolve(mode, At(128)) == path);
        Check(Resolve(mode, At(129)) == path);
        foreach (var offset in new long[] { -1, 0, 130, long.MaxValue })
            Reject<InvalidDataException>(() => Resolve(mode, At(offset)));
        foreach (var bad in new[] { "", "../old.lgp", @"..\old.lgp", @"D:\old.lgp", "1Cv8.lgf" })
            Reject<InvalidDataException>(() => Resolve(mode, At(12, bad)));
    }

    File.Delete(path);
    Check(Resolve(CheckpointMode.Legacy, At(120)) == null);
    Reject<FileNotFoundException>(() => Resolve(CheckpointMode.Validate, At(120)));
    Reject<FileNotFoundException>(() => Resolve(CheckpointMode.Require, At(120)));
    Console.WriteLine("PASS empty, legacy, EOF, invalid offsets, path and rotated LGP");
}
finally { dir.Delete(true); }
