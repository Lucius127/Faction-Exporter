using System;
using System.IO;
using System.Security;
using System.Xml;

namespace FactionExporterTool;

public sealed partial class FactionExporterWindow
{
    private static string ActionFailureMessage(string action, Exception exception, string xmlFileDescription)
    {
        Exception cause = exception.GetBaseException();
        string reason;
        switch (cause)
        {
            case FileNotFoundException:
                reason = "file not found";
                break;
            case DirectoryNotFoundException:
                reason = "folder not found";
                break;
            case UnauthorizedAccessException:
            case SecurityException:
                reason = "access to the file or folder was denied";
                break;
            case PathTooLongException:
                reason = "file path is too long";
                break;
            case XmlException:
                reason = xmlFileDescription + " is damaged or invalid";
                break;
            case IOException when (cause.HResult & 0xffff) == 32 || (cause.HResult & 0xffff) == 33:
                reason = "file or folder is in use";
                break;
            case IOException when (cause.HResult & 0xffff) == 39 || (cause.HResult & 0xffff) == 112:
                reason = "not enough disk space";
                break;
            default:
                reason = cause.Message;
                break;
        }

        return "Could not " + action + " - " + reason;
    }
}
