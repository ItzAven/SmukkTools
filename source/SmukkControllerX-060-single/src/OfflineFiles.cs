using System;
using System.IO;
using System.Reflection;
using System.Security.Cryptography;

namespace Smukk.ControllerX {
    internal static class OfflineFiles {
        internal const string Sdl="SDL3.dll";
        internal const string Client="Nefarius.ViGEm.Client.dll";
        internal static readonly string Folder=Path.Combine(StateStore.Folder,"runtime","0.6.0-x64");
        internal static readonly string NativePath=Path.Combine(Folder,Sdl);
        internal static void Verify(string name, Stream file) {
            if(name==Client){ SdkInstaller.Verify(file); return; }
            if(name!=Sdl)throw new InvalidDataException(name);
            using(var h=SHA256.Create()){
                if(BitConverter.ToString(h.ComputeHash(file)).Replace("-","").ToLowerInvariant()!="6cffcf8abea2d0368ac7685e1e9bdf02a4f8d02bc33f623801f5898de70c9aa1")
                    throw new InvalidDataException("SDL3 3.4.22 x64 checksum mismatch");
            }
        }
        internal static void Save(string name,string target){
            string folder=Path.GetDirectoryName(target);
            Directory.CreateDirectory(folder);
            if(File.Exists(target)){
                using(var input=File.OpenRead(target)){
                    if(name==Client||name==Sdl)Verify(name,input);
                }
                return;
            }
            string temp=target+"."+Guid.NewGuid().ToString("N")+".tmp";
            try {
                using(var input=typeof(OfflineFiles).Assembly.GetManifestResourceStream("vendor."+name)){
                    if(input==null)throw new FileNotFoundException(name);
                    using(var output=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None))
                        input.CopyTo(output);
                }
                if(name==Client||name==Sdl)using(var check=File.OpenRead(temp))Verify(name,check);
                File.Move(temp,target);
            }finally{if(File.Exists(temp))File.Delete(temp);}
        }
        internal static void Prepare(){
            if(!Environment.Is64BitProcess)throw new PlatformNotSupportedException("Windows x64 required.");
            foreach(var n in new[]{"LICENSE.txt","THIRD-PARTY.txt",Sdl})Save(n,Path.Combine(Folder,n));
            Save(Client,VirtualXboxLink.SdkPath);
        }
    }
}
