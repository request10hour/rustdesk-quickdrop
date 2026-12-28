using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace QuickDrop
{
    internal static class Destination
    {
        private static string Setting
        {
            get
            {
                return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "QuickDrop", "download.txt");
            }
        }

        public static string Read()
        {
            try
            {
                string file = Setting;
                if (!File.Exists(file)) return null;
                return TransferPath.DirectoryPath(File.ReadAllText(file, Encoding.UTF8), true);
            }
            catch (InvalidOperationException) { return null; }
            catch (IOException) { return null; }
            catch (UnauthorizedAccessException) { return null; }
            catch (System.Security.SecurityException) { return null; }
        }

        public static string Choose(IntPtr owner, string current)
        {
            IFileOpenDialog dialog = (IFileOpenDialog)new FileOpenDialog();
            IShellItem initial = null, selected = null;
            try
            {
                uint options;
                dialog.GetOptions(out options);
                dialog.SetOptions(options | FOS_PICKFOLDERS | FOS_FORCEFILESYSTEM |
                    FOS_PATHMUSTEXIST | FOS_NOCHANGEDIR | FOS_DONTADDTORECENT);
                dialog.SetTitle(Lang.T("받을 폴더 선택"));
                dialog.SetOkButtonLabel(Lang.T("폴더 선택"));

                string start;
                try { start = TransferPath.DirectoryPath(current, true); }
                catch (InvalidOperationException)
                {
                    start = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
                }
                Guid shellItem = typeof(IShellItem).GUID;
                if (!String.IsNullOrEmpty(start) &&
                    SHCreateItemFromParsingName(start, IntPtr.Zero, ref shellItem, out initial) >= 0)
                    dialog.SetFolder(initial);

                int result = dialog.Show(owner);
                if (result == HRESULT_CANCELLED) return null;
                Marshal.ThrowExceptionForHR(result);
                dialog.GetResult(out selected);
                string path;
                selected.GetDisplayName(SIGDN_FILESYSPATH, out path);
                string folder = TransferPath.DirectoryPath(path, true);
                try
                {
                    string file = Setting;
                    Directory.CreateDirectory(Path.GetDirectoryName(file));
                    File.WriteAllText(file, folder, new UTF8Encoding(false));
                }
                catch (IOException ex) { throw SaveError(ex); }
                catch (UnauthorizedAccessException ex) { throw SaveError(ex); }
                catch (System.Security.SecurityException ex) { throw SaveError(ex); }
                return folder;
            }
            finally
            {
                if (selected != null) Marshal.ReleaseComObject(selected);
                if (initial != null) Marshal.ReleaseComObject(initial);
                Marshal.ReleaseComObject(dialog);
            }
        }

        private static InvalidOperationException SaveError(Exception ex)
        {
            return new InvalidOperationException(Lang.T("받을 폴더 설정을 저장할 수 없습니다."), ex);
        }

        private const uint FOS_NOCHANGEDIR = 0x8, FOS_PICKFOLDERS = 0x20,
            FOS_FORCEFILESYSTEM = 0x40, FOS_PATHMUSTEXIST = 0x800, FOS_DONTADDTORECENT = 0x02000000;
        private const uint SIGDN_FILESYSPATH = 0x80058000;
        private const int HRESULT_CANCELLED = unchecked((int)0x800704C7);

        [DllImport("shell32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
        private static extern int SHCreateItemFromParsingName(string path, IntPtr context, ref Guid iid,
            [MarshalAs(UnmanagedType.Interface)] out IShellItem item);

        [ComImport, Guid("DC1C5A9C-E88A-4DDE-A5A1-60F82A20AEF7")]
        private class FileOpenDialog { }

        // Preserve inherited IModalWindow and IFileDialog method order through GetResult.
        [ComImport, Guid("D57C7288-D4AD-4768-BE02-9D969532D960"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IFileOpenDialog
        {
            [PreserveSig] int Show(IntPtr owner);
            void SetFileTypes(uint count, IntPtr types);
            void SetFileTypeIndex(uint index);
            void GetFileTypeIndex(out uint index);
            void Advise(IntPtr events, out uint cookie);
            void Unadvise(uint cookie);
            void SetOptions(uint options);
            void GetOptions(out uint options);
            void SetDefaultFolder(IShellItem item);
            void SetFolder(IShellItem item);
            void GetFolder(out IShellItem item);
            void GetCurrentSelection(out IShellItem item);
            void SetFileName([MarshalAs(UnmanagedType.LPWStr)] string name);
            void GetFileName([MarshalAs(UnmanagedType.LPWStr)] out string name);
            void SetTitle([MarshalAs(UnmanagedType.LPWStr)] string title);
            void SetOkButtonLabel([MarshalAs(UnmanagedType.LPWStr)] string label);
            void SetFileNameLabel([MarshalAs(UnmanagedType.LPWStr)] string label);
            void GetResult(out IShellItem result);
        }

        [ComImport, Guid("43826D1E-E718-42EE-BC55-A1E261C37BFE"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IShellItem
        {
            void BindToHandler(IntPtr context, ref Guid handler, ref Guid iid, out IntPtr result);
            void GetParent(out IShellItem parent);
            void GetDisplayName(uint form, [MarshalAs(UnmanagedType.LPWStr)] out string name);
        }
    }
}
