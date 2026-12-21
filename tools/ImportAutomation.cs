using System;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
public class ImportAutomation : ITypeLibImporterNotifySink {
    [DllImport("oleaut32.dll",CharSet=CharSet.Unicode,PreserveSig=false)]
    static extern void LoadTypeLibEx(string file,int mode,out ITypeLib obj);
    public void ReportEvent(ImporterEventKind k,int n,string s){if(k==ImporterEventKind.ERROR_REFTOINVALIDTYPELIB)Console.WriteLine(s);}
    public Assembly ResolveRef(object lib){return null;}
    public static void Main(string[] args){
        ITypeLib lib;
        LoadTypeLibEx(System.IO.Path.Combine(Environment.SystemDirectory,"UIAutomationCore.dll"),2,out lib);
        var c=new TypeLibConverter();
        var a=c.ConvertTypeLibToAssembly(lib,"NativeAutomation.dll",TypeLibImporterFlags.None,new ImportAutomation(),null,null,"NativeAutomation",null);
        a.Save("NativeAutomation.dll");
    }
}
