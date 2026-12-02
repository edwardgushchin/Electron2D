using System.Runtime.InteropServices;

namespace Electron2D;

public sealed partial class OS
{
    private static partial class MacTrash
    {
        private const string Foundation = "/System/Library/Frameworks/Foundation.framework/Foundation";
        private const string ObjC = "/usr/lib/libobjc.A.dylib";

        internal static void Move(string path)
        {
            if (!NativeLibrary.TryLoad(Foundation, out var framework))
                throw new NotSupportedException("The macOS Foundation trash service is unavailable.");

            try
            {
                var pool = PushAutoreleasePool();
                try
                {
                    var manager = Send(GetClass("NSFileManager"), GetSelector("defaultManager"));
                    if (manager == 0)
                        throw new NotSupportedException("The macOS file manager is unavailable.");

                    // An entry URL without a trailing slash also identifies the link in a link-to-directory path.
                    var url = FileURL(GetClass("NSURL"), GetSelector("fileURLWithFileSystemRepresentation:isDirectory:relativeToURL:"), path, 0, 0);
                    if (url == 0)
                        throw new IOException("The macOS trash service could not create a file URL.");

                    if (TrashItem(manager, GetSelector("trashItemAtURL:resultingItemURL:error:"), url, 0, out var error) != 0)
                        return;

                    var description = Send(error, GetSelector("localizedDescription"));
                    var message = Marshal.PtrToStringUTF8(Send(description, GetSelector("UTF8String")));
                    throw new IOException(message ?? "The macOS trash request failed.");
                }
                finally
                {
                    PopAutoreleasePool(pool);
                }
            }
            finally
            {
                NativeLibrary.Free(framework);
            }
        }

        [LibraryImport(ObjC, EntryPoint = "objc_getClass", StringMarshalling = StringMarshalling.Custom, StringMarshallingCustomType = typeof(NativeUTF8StringMarshaller))]
        private static partial nint GetClass(string name);

        [LibraryImport(ObjC, EntryPoint = "sel_registerName", StringMarshalling = StringMarshalling.Custom, StringMarshallingCustomType = typeof(NativeUTF8StringMarshaller))]
        private static partial nint GetSelector(string name);

        [LibraryImport(ObjC, EntryPoint = "objc_msgSend")]
        private static partial nint Send(nint receiver, nint selector);

        [LibraryImport(ObjC, EntryPoint = "objc_msgSend", StringMarshalling = StringMarshalling.Custom, StringMarshallingCustomType = typeof(NativeUTF8StringMarshaller))]
        private static partial nint FileURL(nint receiver, nint selector, string path, byte isDirectory, nint baseURL);

        [LibraryImport(ObjC, EntryPoint = "objc_msgSend")]
        private static partial byte TrashItem(nint receiver, nint selector, nint url, nint resultingURL, out nint error);

        [LibraryImport(ObjC, EntryPoint = "objc_autoreleasePoolPush")]
        private static partial nint PushAutoreleasePool();

        [LibraryImport(ObjC, EntryPoint = "objc_autoreleasePoolPop")]
        private static partial void PopAutoreleasePool(nint pool);
    }
}
