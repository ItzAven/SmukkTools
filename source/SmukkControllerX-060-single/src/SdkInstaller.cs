using System;
using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Reflection;
using System.Xml;

namespace Smukk.ControllerX
{
    // Installs only the managed client from an official, version-pinned NuGet package.
    // No script shell, elevation, driver installation or Windows protection changes.
    internal static class SdkInstaller
    {
        public const string PackageId="Nefarius.ViGEm.Client";
        public const string Version="1.21.256";

        private const long MaxPackage=10L*1024*1024;
        private const long MaxDll=30L*1024*1024;
        private const string DllEntry="lib/netstandard2.0/Nefarius.ViGEm.Client.dll";

        private static void CopyBounded(Stream source,Stream dest,long limit)
        {
            byte[] buffer=new byte[32768];long total=0;int count;
            while((count=source.Read(buffer,0,buffer.Length))>0)
            {
                total+=count;
                if(total>limit)throw new InvalidDataException(L.T("File exceeds the expected SDK package size."));
                dest.Write(buffer,0,count);
            }
            if(total==0)throw new InvalidDataException(L.T("Invalid package metadata size."));
        }
        private static ZipArchiveEntry ExactEntry(ZipArchive zip,string name)
        {
            ZipArchiveEntry found=null;
            foreach(ZipArchiveEntry entry in zip.Entries)
            {
                if(!String.Equals(entry.FullName,name,StringComparison.OrdinalIgnoreCase))continue;
                if(found!=null)throw new InvalidDataException(L.T("Duplicate package entry: ")+name);
                found=entry;
            }
            if(found==null)throw new InvalidDataException(L.T("Missing package entry: ")+name);
            return found;
        }
        internal static ZipArchiveEntry Inspect(ZipArchive zip)
        {
            ZipArchiveEntry spec=ExactEntry(zip,PackageId+".nuspec");
            if(spec.Length<=0||spec.Length>256*1024)throw new InvalidDataException(L.T("Invalid package metadata size."));
            XmlDocument doc=new XmlDocument();doc.XmlResolver=null;
            using(Stream input=spec.Open())
            using(XmlReader reader=XmlReader.Create(input,new XmlReaderSettings{DtdProcessing=DtdProcessing.Prohibit,XmlResolver=null,MaxCharactersInDocument=256*1024}))
                doc.Load(reader);
            XmlNode id=doc.SelectSingleNode("/*[local-name()='package']/*[local-name()='metadata']/*[local-name()='id']");
            XmlNode version=doc.SelectSingleNode("/*[local-name()='package']/*[local-name()='metadata']/*[local-name()='version']");
            if(id==null||version==null||!String.Equals(id.InnerText.Trim(),PackageId,StringComparison.OrdinalIgnoreCase)||version.InnerText.Trim()!=Version)
                throw new InvalidDataException(L.T("Select the official ")+PackageId+" "+Version+L.T(" package (.nupkg)."));
            ZipArchiveEntry dll=ExactEntry(zip,DllEntry);
            if(dll.Length<10000||dll.Length>MaxDll)throw new InvalidDataException(L.T("Unexpected client DLL size."));
            return dll;
        }

        internal static bool LocalPath(string path)
        {
            if(String.IsNullOrWhiteSpace(path)||!Path.IsPathRooted(path))return false;
            string root=Path.GetPathRoot(path);
            if(root.Length!=3||root[1]!=':')return false;
            DriveType type=new DriveInfo(root).DriveType;
            return type==DriveType.Fixed||type==DriveType.Removable||type==DriveType.CDRom;
        }
        internal static bool Matches(Stream input)
        {
            // Exact length of the pinned 1.21.256 netstandard2.0 assembly.
            if(!input.CanSeek || input.Position!=0 || input.Length!=290304)return false;
            using(SHA256 sha=SHA256.Create())
                return BitConverter.ToString(sha.ComputeHash(input)).Replace("-","").ToLowerInvariant()=="4458301000b732d115521e99f9936f4edb70d6ceb3036ef158715e0e6b8902e0";
        }
        internal static void Verify(Stream input)
        {
            if(!Matches(input))throw new InvalidDataException(L.T("SDK check failed. Expected the original ViGEm Client 1.21.256 DLL."));
        }
        public static void Install(string localPackage,Action<string> progress)
        {
            string target=VirtualXboxLink.SdkPath;
            string folder=Path.GetDirectoryName(target);
            string staging=null;
            string stage=L.T("Checking selected file");
            try
            {
                using(MemoryStream package=new MemoryStream())
                {
                    if(!LocalPath(localPackage))throw new InvalidDataException(L.T("Choose a local file."));

                        stage=L.T("Reading selected official NuGet package");progress(stage);
                        using(FileStream stream=File.OpenRead(localPackage))CopyBounded(stream,package,MaxPackage);

                    package.Position=0;stage=L.T("Checking package ID, version and DLL");progress(stage);
                    using(ZipArchive zip=new ZipArchive(package,ZipArchiveMode.Read,true))
                    {
                        ZipArchiveEntry dll=Inspect(zip);
                        stage=L.T("Creating local SDK folder: ")+folder;progress(stage);
                        Directory.CreateDirectory(folder);
                        staging=Path.Combine(folder,"sdk-"+Guid.NewGuid().ToString("N")+".tmp");
                        stage=L.T("Extracting and validating the managed client");progress(stage);
                        using(Stream source=dll.Open())
                        using(FileStream dest=new FileStream(staging,FileMode.CreateNew,FileAccess.Write,FileShare.None))
                            CopyBounded(source,dest,MaxDll);
                    }
                }
                // Read identity from the file without loading or running package code.
                using(FileStream check=File.OpenRead(staging))Verify(check);
                AssemblyName name=AssemblyName.GetAssemblyName(staging);
                if(!String.Equals(name.Name,PackageId,StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException(L.T("Unexpected assembly identity: ")+name.Name);
                stage=L.T("Saving client SDK to ")+target;progress(stage);
                // Replace atomically on NTFS; if permissions or a file lock prevent it,
                // preserve the existing installation and report the exact failure.
                if(File.Exists(target))File.Replace(staging,target,null);
                else File.Move(staging,target);
                staging=null;
            }
            catch(Exception ex)
            {
                throw new IOException(stage+"\r\n"+ex.GetType().Name+": "+ex.Message,ex);
            }
            finally
            {
                if(staging!=null)try{File.Delete(staging);}catch{}
            }
        }
    }
}
