using System;
using System.Collections.Generic;

namespace SourceGit.Models
{
    /// <summary>
    ///     "Focused directories" filter: when a repository configures one or more
    ///     relative directory paths, only changes inside those directories are
    ///     shown / stageable / committable. Changes outside are hidden (or shown
    ///     greyed-out when the user toggles them visible) and can never be staged
    ///     or committed. Conflicted files are always visible and actionable.
    ///     An empty directory list disables the feature entirely.
    /// </summary>
    public static class FocusedDirectories
    {
        public static bool IsEnabled(IReadOnlyCollection<string> dirs)
        {
            return dirs != null && dirs.Count > 0;
        }

        /// <summary>
        ///     Normalize a user-entered relative directory path.
        ///     Returns null when the input does not name a usable directory.
        /// </summary>
        public static string Normalize(string input)
        {
            if (string.IsNullOrWhiteSpace(input))
                return null;

            var path = input.Trim().Replace('\\', '/');

            // Strip leading "./" segments and surrounding slashes.
            while (path.StartsWith("./", StringComparison.Ordinal))
                path = path.Substring(2);
            path = path.Trim('/');

            if (path.Length == 0 || path == ".")
                return null;

            // Reject absolute paths and parent-directory escapes; the setting
            // only makes sense for directories inside the repository.
            if (path.Contains(':') || path.StartsWith("/", StringComparison.Ordinal))
                return null;

            foreach (var segment in path.Split('/'))
            {
                if (segment == "..")
                    return null;
            }

            // Collapse duplicate slashes.
            while (path.Contains("//"))
                path = path.Replace("//", "/");

            return path;
        }

        /// <summary>
        ///     True when <paramref name="path"/> (repo-relative, '/'-separated)
        ///     is inside one of the focused directories. With no focused
        ///     directories configured everything counts as focused.
        /// </summary>
        public static bool IsFocused(string path, IReadOnlyCollection<string> dirs)
        {
            if (!IsEnabled(dirs))
                return true;

            if (string.IsNullOrEmpty(path))
                return false;

            var normalized = path.Replace('\\', '/').TrimStart('/');
            foreach (var dir in dirs)
            {
                var d = Normalize(dir);
                if (d == null)
                    continue;

                // Boundary-aware prefix match: "src" matches "src/a.cs"
                // but not "src2/a.cs". A file exactly equal to the directory
                // path (e.g. a submodule entry) also counts as focused.
                if (normalized.Equals(d, StringComparison.Ordinal) ||
                    normalized.StartsWith(d + "/", StringComparison.Ordinal))
                    return true;
            }

            return false;
        }

        /// <summary>
        ///     True when a change is outside the focused directories.
        ///     Renames are focused when either side is inside, so a rename
        ///     into/out of a focused directory stays visible and actionable.
        ///     Conflicted changes are never "outside": they must always be
        ///     shown and resolvable.
        /// </summary>
        public static bool IsOutside(Change change, IReadOnlyCollection<string> dirs)
        {
            if (!IsEnabled(dirs) || change == null || change.IsConflicted)
                return false;

            if (IsFocused(change.Path, dirs))
                return false;

            if (!string.IsNullOrEmpty(change.OriginalPath) && IsFocused(change.OriginalPath, dirs))
                return false;

            return true;
        }
    }
}
