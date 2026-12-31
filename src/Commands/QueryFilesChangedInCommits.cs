using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace SourceGit.Commands
{
    /// <summary>
    ///     List distinct file paths touched by commits in a range
    ///     (e.g. "origin/main..HEAD"), used by the focused-directories
    ///     push guard.
    /// </summary>
    public class QueryFilesChangedInCommits : Command
    {
        public QueryFilesChangedInCommits(string repo, string range)
        {
            WorkingDirectory = repo;
            Context = repo;
            RaiseError = false;
            Args = $"log --name-only --pretty=format: \"{range.Replace("\"", "\\\"")}\"";
        }

        public async Task<List<string>> GetResultAsync()
        {
            var rs = await ReadToEndAsync().ConfigureAwait(false);
            var files = new List<string>();
            if (!rs.IsSuccess)
                return files;

            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var line in rs.StdOut.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries))
            {
                var path = line.Trim();
                if (path.Length > 0 && seen.Add(path))
                    files.Add(path);
            }
            return files;
        }
    }
}
