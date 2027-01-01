using System;
using System.Collections.Generic;
using System.IO;

namespace CloudPort.Core
{
    /// <summary>
    /// A synchronous, single-caller session for iCloud Drive China.
    /// Dispose after use. No desktop app settings or saved sessions are reused.
    /// </summary>
    public sealed class CloudPortClient : IDisposable
    {
        private readonly Engine engine;
        private bool disposed;

        private CloudPortClient(bool offline)
        {
            var root = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            if (String.IsNullOrEmpty(root)) throw new IOException("LocalApplicationData is unavailable.");
            var session = Path.Combine(root, "CloudPort", "CoreSessions", Guid.NewGuid().ToString("N"));
            engine = new Engine(offline ? session : null, session);
            try
            {
                engine.Validate();
                engine.Login();
            }
            catch
            {
                try { Dispose(); } catch (IOException) { } catch (UnauthorizedAccessException) { }
                throw;
            }
        }

        /// <summary>Start an interactive rclone login for the China region in a separate console.</summary>
        public static CloudPortClient Connect() { return new CloudPortClient(false); }

        /// <summary>Create an empty, temporary local drive. No Apple login or network required.</summary>
        public static CloudPortClient OpenSandbox() { return new CloudPortClient(true); }

        private Engine Active
        {
            get
            {
                if (disposed) throw new ObjectDisposedException("CloudPortClient");
                return engine;
            }
        }

        /// <summary>List one folder. The empty string is the root. Separate names with '/'.</summary>
        public IReadOnlyList<Entry> List(string folder = "")
        {
            return Active.List(folder).AsReadOnly();
        }

        /// <summary>Create a child folder. Existing names are rejected.</summary>
        public void CreateFolder(string parent, string name)
        {
            Active.NewFolder(parent, name);
        }

        /// <summary>Copy a local file or directory under its original name. Folders are never merged.</summary>
        /// <param name="localPath">Path to an existing local file or directory.</param>
        /// <param name="folder">Destination drive folder, or the empty string for root.</param>
        /// <param name="progress">Worker-thread notification of transferred bytes, total bytes and bytes per second.</param>
        /// <param name="confirmOverwrite">Return true to replace a file. Omission denies replacement.</param>
        public void Upload(string localPath, string folder = "",
            Action<long,long,double> progress = null, Func<string,bool> confirmOverwrite = null)
        {
            if (String.IsNullOrWhiteSpace(localPath)) throw new ArgumentException("Specify a file or folder.", "localPath");
            var path = Path.GetFullPath(localPath).TrimEnd('\\');
            var name = Path.GetFileName(path);
            var target = Engine.Join(folder, name);
            Active.Copy(new Item { Up = true, Folder = Directory.Exists(path), Local = path,
                Name = name, Path = target }, progress, delegate { }, confirmOverwrite);
        }

        /// <summary>Download one remote file to a complete local filename. Existing files require explicit approval.</summary>
        public void Download(string remotePath, string localFile, Action<long,long,double> progress = null,
            Func<string,bool> confirmOverwrite = null)
        {
            if (String.IsNullOrWhiteSpace(remotePath)) throw new ArgumentException("Specify a remote file.", "remotePath");
            if (String.IsNullOrWhiteSpace(localFile)) throw new ArgumentException("Specify a destination file.", "localFile");
            var path = Path.GetFullPath(localFile);
            if (!Engine.SafeName(Path.GetFileName(path))) throw new ArgumentException("Invalid filename.", "localFile");
            Active.Copy(new Item { Up = false, Local = path, Name = Path.GetFileName(remotePath),
                Path = remotePath }, progress, delegate { }, confirmOverwrite);
        }

        /// <summary>Move or rename an entry from List. Pass the same parent to rename in place.</summary>
        public void Move(string parent, Entry entry, string destinationFolder, string newName,
            Func<string,bool> confirmOverwrite = null)
        {
            if (entry == null) throw new ArgumentNullException("entry");
            Active.Relocate(parent, entry, destinationFolder, newName, confirmOverwrite);
        }

        /// <summary>Delete selected entries after confirmation. Folder deletion includes all descendants.</summary>
        public void Delete(string parent, IList<Entry> entries, Func<string,bool> confirm)
        {
            Active.Delete(parent, entries, confirm);
        }

        /// <summary>Remove only this session's temporary configuration, cache and sandbox.</summary>
        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            try { engine.Forget(); }
            finally { if (Directory.Exists(engine.home)) Directory.Delete(engine.home, true); }
        }
    }
}
