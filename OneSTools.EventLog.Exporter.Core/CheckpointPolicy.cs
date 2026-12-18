using System;
using System.IO;

namespace OneSTools.EventLog.Exporter.Core
{
    public enum CheckpointMode
    {
        Legacy,
        Validate,
        Require
    }

    internal static class CheckpointPolicy
    {
        // A null result allows the existing first-file fallback.
        internal static string Resolve(CheckpointMode mode, string folder, EventLogPosition position)
        {
            if (mode == CheckpointMode.Legacy)
            {
                if (position == null) return null;
                var path = Path.Combine(folder, position.FileName);
                return File.Exists(path) ? path : null;
            }

            if (mode != CheckpointMode.Validate && mode != CheckpointMode.Require)
                throw new ArgumentOutOfRangeException(nameof(mode));

            if (position == null)
            {
                if (mode == CheckpointMode.Validate) return null;
                throw new InvalidDataException("A saved event log position is required.");
            }

            var name = position.FileName;
            if (string.IsNullOrWhiteSpace(name) || name.IndexOfAny(new[] { '/', '\\', ':' }) >= 0 ||
                !string.Equals(Path.GetExtension(name), ".lgp", StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("Expected a single LGP file name in the saved position.");

            var file = new FileInfo(Path.Combine(folder, name));
            if (!file.Exists)
                throw new FileNotFoundException("Saved LGP file is unavailable. Refusing to replay other files.", name);

            // The reader can report one byte past EOF. Never clamp or rewind the offset.
            if (position.EndPosition <= 0 || file.Length == 0 || position.EndPosition - 1 > file.Length ||
                position.LgfEndPosition < 0)
                throw new InvalidDataException("Invalid saved event log offset. Refusing to replay other files.");

            return file.FullName;
        }
    }
}
