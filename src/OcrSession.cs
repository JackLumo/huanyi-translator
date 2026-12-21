using System;
using System.IO;
using System.Runtime.InteropServices;

namespace HuanYi {
    // Only the local CPU inference calls are bound. Slot numbers refer to the
    // stable OrtApi table in onnxruntime_c_api.h. The packaged library has a
    // unique filename so it cannot resolve to a system Windows ML installation.
    internal sealed class OcrSession : IDisposable {
        [DllImport("HuanYiOnnx.dll",ExactSpelling=true)]
        static extern IntPtr OrtGetApiBase();
        delegate IntPtr GetApi(uint version);
        delegate IntPtr CreateEnv(int severity,string id,out IntPtr env);
        delegate IntPtr CreateMemory(int allocator,int type,out IntPtr value);
        delegate IntPtr CreateSession(IntPtr env,[MarshalAs(UnmanagedType.LPWStr)]string path,IntPtr options,out IntPtr session);
        delegate IntPtr Make(out IntPtr value);
        delegate IntPtr SetOption(IntPtr obj,int value);
        delegate IntPtr SetConfig(IntPtr obj,string key,string value);
        delegate IntPtr OneArg(IntPtr obj);
        delegate IntPtr Child(IntPtr obj,out IntPtr value);
        delegate IntPtr FieldType(IntPtr obj,out int type);
        delegate IntPtr Name(IntPtr session,UIntPtr index,IntPtr allocator,out IntPtr name);
        delegate IntPtr FreeName(IntPtr allocator,IntPtr name);
        delegate IntPtr Tensor(IntPtr memory,IntPtr data,UIntPtr bytes,long[] shape,UIntPtr size,int type,out IntPtr tensor);
        delegate IntPtr Run(IntPtr session,IntPtr options,ref IntPtr inName,ref IntPtr input,UIntPtr inputCount,
            ref IntPtr outName,UIntPtr outputCount,ref IntPtr output);
        delegate void Release(IntPtr ptr);
        static readonly IntPtr api,environment,memory,allocator;
        static T Bind<T>(int slot) where T:class {
            return (T)(object)Marshal.GetDelegateForFunctionPointer(Marshal.ReadIntPtr(api,slot*IntPtr.Size),typeof(T));
        }
        static void Check(IntPtr error) {
            if(error==IntPtr.Zero)return;
            Bind<Release>(93)(error);
            throw new InvalidOperationException("Local OCR runtime error");
        }
        static OcrSession(){
            if(!RuntimeFiles.Ready)throw new InvalidOperationException("Components unavailable");
            var resolve=(GetApi)Marshal.GetDelegateForFunctionPointer(Marshal.ReadIntPtr(OrtGetApiBase()),typeof(GetApi));
            api=resolve(17);
            if(api==IntPtr.Zero)throw new NotSupportedException();
            Check(Bind<CreateEnv>(3)(4,"HuanYi",out environment));
            Check(Bind<OneArg>(6)(environment)); // DisableTelemetryEvents, before loading any model.
            Check(Bind<CreateMemory>(69)(1,0,out memory));
            Check(Bind<Make>(78)(out allocator));
        }
        IntPtr session,inputName,outputName;
        internal OcrSession(string model) {
            IntPtr config;
            Check(Bind<Make>(10)(out config));
            try {
                Check(Bind<SetOption>(24)(config,Math.Min(3,Math.Max(1,Environment.ProcessorCount/3))));
                Check(Bind<SetOption>(25)(config,1));
                Check(Bind<SetOption>(23)(config,99));
                Check(Bind<SetConfig>(130)(config,"session.intra_op.allow_spinning","0"));
                Check(Bind<SetConfig>(130)(config,"session.inter_op.allow_spinning","0"));
                Check(Bind<OneArg>(19)(config));
                Check(Bind<CreateSession>(7)(environment,Path.GetFullPath(model),config,out session));
                Check(Bind<Name>(36)(session,UIntPtr.Zero,allocator,out inputName));
                Check(Bind<Name>(37)(session,UIntPtr.Zero,allocator,out outputName));
            }catch{Dispose();throw;}
            finally{Bind<Release>(100)(config);}
        }
        internal unsafe void Evaluate(float[] data,int w,int h,Action<IntPtr,int> inspect) {
            if(session==IntPtr.Zero)throw new ObjectDisposedException("OCR");
            if(data.Length!=checked(w*h*3) || w<1 || h<1)throw new ArgumentOutOfRangeException("data");
            IntPtr input=IntPtr.Zero,output=IntPtr.Zero,info=IntPtr.Zero;
            fixed(float* buffer=data)try {
                Check(Bind<Tensor>(49)(memory,(IntPtr)buffer,(UIntPtr)(data.Length*4),new long[]{1,3,h,w},(UIntPtr)4,1,out input));
                Check(Bind<Run>(9)(session,IntPtr.Zero,ref inputName,ref input,(UIntPtr)1,ref outputName,(UIntPtr)1,ref output));
                Check(Bind<Child>(65)(output,out info));
                int type;Check(Bind<FieldType>(60)(info,out type));
                IntPtr count,pixels;
                Check(Bind<Child>(64)(info,out count));
                Check(Bind<Child>(51)(output,out pixels));
                if(type!=1 || count.ToInt64()<1 || count.ToInt64()>32000000 || pixels==IntPtr.Zero)
                    throw new InvalidDataException();
                inspect(pixels,count.ToInt32());
            }finally{
                if(info!=IntPtr.Zero)Bind<Release>(99)(info);
                if(output!=IntPtr.Zero)Bind<Release>(96)(output);
                if(input!=IntPtr.Zero)Bind<Release>(96)(input);
                Array.Clear(data,0,data.Length);
            }
        }
        public void Dispose(){
            if(inputName!=IntPtr.Zero){Bind<FreeName>(76)(allocator,inputName);inputName=IntPtr.Zero;}
            if(outputName!=IntPtr.Zero){Bind<FreeName>(76)(allocator,outputName);outputName=IntPtr.Zero;}
            if(session!=IntPtr.Zero){Bind<Release>(95)(session);session=IntPtr.Zero;}
        }
    }
}
