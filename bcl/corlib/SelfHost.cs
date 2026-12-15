// Types needed to self-host: compile cil2c with itself.
// ValueTuples, reflection enums, marker attributes, BitConverter, StringComparer,
// TextWriter, Directory, OpCode/OpCodes, BinaryPrimitives.
using System.Collections.Generic;
using System.IO;
using System.Text;
using Cil2C.Runtime;

// ---- ValueTuples ----
namespace System
{
    public struct ValueTuple<T1, T2>
    {
        public T1 Item1;
        public T2 Item2;
        public ValueTuple(T1 item1, T2 item2) { Item1 = item1; Item2 = item2; }
        public override string ToString() { return "(" + Item1 + ", " + Item2 + ")"; }
        public override int GetHashCode() { int h1 = Item1 == null ? 0 : Item1.GetHashCode(); int h2 = Item2 == null ? 0 : Item2.GetHashCode(); return ((h1 << 5) + h1) ^ h2; }
        public override bool Equals(object obj) { if (!(obj is ValueTuple<T1, T2>)) return false; var o = (ValueTuple<T1, T2>)obj; return EqualityComparer<T1>.Default.Equals(Item1, o.Item1) && EqualityComparer<T2>.Default.Equals(Item2, o.Item2); }
    }

    public struct ValueTuple<T1, T2, T3>
    {
        public T1 Item1;
        public T2 Item2;
        public T3 Item3;
        public ValueTuple(T1 item1, T2 item2, T3 item3) { Item1 = item1; Item2 = item2; Item3 = item3; }
        public override string ToString() { return "(" + Item1 + ", " + Item2 + ", " + Item3 + ")"; }
        public override int GetHashCode() { int h = Item1 == null ? 0 : Item1.GetHashCode(); h = ((h << 5) + h) ^ (Item2 == null ? 0 : Item2.GetHashCode()); return ((h << 5) + h) ^ (Item3 == null ? 0 : Item3.GetHashCode()); }
        public override bool Equals(object obj) { return obj is ValueTuple<T1, T2, T3> o && EqualityComparer<T1>.Default.Equals(Item1, o.Item1) && EqualityComparer<T2>.Default.Equals(Item2, o.Item2) && EqualityComparer<T3>.Default.Equals(Item3, o.Item3); }
    }

    public struct ValueTuple<T1, T2, T3, T4>
    {
        public T1 Item1;
        public T2 Item2;
        public T3 Item3;
        public T4 Item4;
        public ValueTuple(T1 item1, T2 item2, T3 item3, T4 item4) { Item1 = item1; Item2 = item2; Item3 = item3; Item4 = item4; }
        public override string ToString() { return "(" + Item1 + ", " + Item2 + ", " + Item3 + ", " + Item4 + ")"; }
    }

    public struct ValueTuple<T1, T2, T3, T4, T5>
    {
        public T1 Item1;
        public T2 Item2;
        public T3 Item3;
        public T4 Item4;
        public T5 Item5;
        public ValueTuple(T1 item1, T2 item2, T3 item3, T4 item4, T5 item5) { Item1 = item1; Item2 = item2; Item3 = item3; Item4 = item4; Item5 = item5; }
    }

    public struct ValueTuple<T1, T2, T3, T4, T5, T6>
    {
        public T1 Item1;
        public T2 Item2;
        public T3 Item3;
        public T4 Item4;
        public T5 Item5;
        public T6 Item6;
        public ValueTuple(T1 item1, T2 item2, T3 item3, T4 item4, T5 item5, T6 item6) { Item1 = item1; Item2 = item2; Item3 = item3; Item4 = item4; Item5 = item5; Item6 = item6; }
    }

    // ---- BitConverter ----
    public static class BitConverter
    {
        public static readonly bool IsLittleEndian = true;
        public static long DoubleToInt64Bits(double value) { return IORT.DoubleToBits(value); }
        public static double Int64BitsToDouble(long value) { return IORT.BitsToDouble(value); }
        public static int SingleToInt32Bits(float value) { return IORT.SingleToBits(value); }
        public static float Int32BitsToSingle(int value) { return IORT.BitsToSingle(value); }
        public static uint SingleToUInt32Bits(float value) { return (uint)IORT.SingleToBits(value); }
        public static ulong DoubleToUInt64Bits(double value) { return (ulong)IORT.DoubleToBits(value); }
    }

    // ---- StringComparer ----
    public abstract class StringComparer : IComparer<string>, IEqualityComparer<string>
    {
        private static readonly StringComparer _ordinal = new OrdinalComparer(false);
        private static readonly StringComparer _ordinalIgnoreCase = new OrdinalComparer(true);

        public static StringComparer Ordinal { get { return _ordinal; } }
        public static StringComparer OrdinalIgnoreCase { get { return _ordinalIgnoreCase; } }

        public abstract int Compare(string x, string y);
        public abstract bool Equals(string x, string y);
        public abstract int GetHashCode(string obj);

        private sealed class OrdinalComparer : StringComparer
        {
            private readonly bool ignoreCase;
            internal OrdinalComparer(bool ignoreCase) { this.ignoreCase = ignoreCase; }
            public override int Compare(string x, string y)
            {
                if ((object)x == (object)y) return 0;
                if (x == null) return -1;
                if (y == null) return 1;
                if (ignoreCase) return string.Compare(x.ToLowerInvariant(), y.ToLowerInvariant());
                return string.Compare(x, y);
            }
            public override bool Equals(string x, string y)
            {
                if ((object)x == (object)y) return true;
                if (x == null || y == null) return false;
                if (ignoreCase) return x.ToLowerInvariant() == y.ToLowerInvariant();
                return x == y;
            }
            public override int GetHashCode(string obj)
            {
                if (obj == null) throw new ArgumentNullException("obj");
                if (ignoreCase) obj = obj.ToLowerInvariant();
                return obj.GetHashCode();
            }
        }
    }
}

// ---- TextWriter and Console.Error ----
namespace System.IO
{
    public abstract class TextWriter : IDisposable
    {
        public abstract void Write(string value);
        public virtual void Write(char value) { Write(value.ToString()); }
        public virtual void Write(object value) { if (value != null) Write(value.ToString()); }
        public virtual void Write(int value) { Write(value.ToString()); }
        public virtual void Write(long value) { Write(value.ToString()); }
        public virtual void Write(bool value) { Write(value ? "True" : "False"); }
        public virtual void Write(char[] buffer) { if (buffer != null) Write(new string(buffer)); }
        public virtual void WriteLine() { Write(Environment.NewLine); }
        public virtual void WriteLine(string value) { Write(value); Write(Environment.NewLine); }
        public virtual void WriteLine(object value) { Write(value); Write(Environment.NewLine); }
        public virtual void WriteLine(string format, object arg0) { WriteLine(string.Format(format, arg0)); }
        public virtual void Flush() { }
        public virtual void Close() { Dispose(true); }
        public void Dispose() { Close(); }
        protected virtual void Dispose(bool disposing) { }
    }

    internal sealed class ConsoleErrorWriter : TextWriter
    {
        public override void Write(string value) { Console.Write(value); }
    }

    public class DirectoryInfo
    {
        internal string path;
        public DirectoryInfo(string path) { this.path = path; }
        public string FullName { get { return path; } }
    }

    public static class Directory
    {
        [RuntimeImport("cil_mkdir")] private static extern int MkDir(string path);
        public static DirectoryInfo CreateDirectory(string path)
        {
            if (path == null) throw new ArgumentNullException("path");
            MkDir(path);
            return new DirectoryInfo(path);
        }
    }
}

// ---- Reflection enums and attributes ----
namespace System.Reflection
{
    [Flags] public enum MethodAttributes
    {
        MemberAccessMask = 0x0007, PrivateScope = 0x0000, Private = 0x0001, FamANDAssem = 0x0002,
        Assembly = 0x0003, Family = 0x0004, FamORAssem = 0x0005, Public = 0x0006,
        Static = 0x0010, Final = 0x0020, Virtual = 0x0040, HideBySig = 0x0080,
        VtableLayoutMask = 0x0100, ReuseSlot = 0x0000, NewSlot = 0x0100,
        CheckAccessOnOverride = 0x0200, Abstract = 0x0400, SpecialName = 0x0800,
        PinvokeImpl = 0x2000, UnmanagedExport = 0x0008, RTSpecialName = 0x1000,
        HasSecurity = 0x4000, RequireSecObject = 0x8000
    }

    [Flags] public enum TypeAttributes
    {
        VisibilityMask = 0x00000007, NotPublic = 0x00000000, Public = 0x00000001,
        NestedPublic = 0x00000002, NestedPrivate = 0x00000003, NestedFamily = 0x00000004,
        NestedAssembly = 0x00000005, NestedFamANDAssem = 0x00000006, NestedFamORAssem = 0x00000007,
        LayoutMask = 0x00000018, AutoLayout = 0x00000000, SequentialLayout = 0x00000008, ExplicitLayout = 0x00000010,
        ClassSemanticsMask = 0x00000020, Class = 0x00000000, Interface = 0x00000020,
        Abstract = 0x00000080, Sealed = 0x00000100, SpecialName = 0x00000400,
        Import = 0x00001000, Serializable = 0x00002000,
        StringFormatMask = 0x00030000, AnsiClass = 0x00000000, UnicodeClass = 0x00010000,
        BeforeFieldInit = 0x00100000, RTSpecialName = 0x00000800, HasSecurity = 0x00040000
    }

    [Flags] public enum FieldAttributes
    {
        FieldAccessMask = 0x0007, PrivateScope = 0x0000, Private = 0x0001, FamANDAssem = 0x0002,
        Assembly = 0x0003, Family = 0x0004, FamORAssem = 0x0005, Public = 0x0006,
        Static = 0x0010, InitOnly = 0x0020, Literal = 0x0040, NotSerialized = 0x0080,
        SpecialName = 0x0200, PinvokeImpl = 0x2000, RTSpecialName = 0x0400,
        HasFieldMarshal = 0x1000, HasDefault = 0x8000, HasFieldRVA = 0x0100
    }

    [Flags] public enum BindingFlags
    {
        Default = 0, IgnoreCase = 1, DeclaredOnly = 2, Instance = 4, Static = 8,
        Public = 16, NonPublic = 32, FlattenHierarchy = 64, InvokeMethod = 256,
        CreateInstance = 512, GetField = 1024, SetField = 2048, GetProperty = 4096,
        SetProperty = 8192
    }

    public abstract class FieldInfo : MemberInfo
    {
        public abstract object GetValue(object obj);
        public abstract Type FieldType { get; }
    }

    [AttributeUsage(AttributeTargets.Assembly)] public sealed class AssemblyConfigurationAttribute : Attribute { public AssemblyConfigurationAttribute(string configuration) { } }
    [AttributeUsage(AttributeTargets.Assembly)] public sealed class AssemblyFileVersionAttribute : Attribute { public AssemblyFileVersionAttribute(string version) { } }
    [AttributeUsage(AttributeTargets.Assembly)] public sealed class AssemblyInformationalVersionAttribute : Attribute { public AssemblyInformationalVersionAttribute(string informationalVersion) { } }
}

namespace System.Reflection.Emit
{
    public enum OperandType
    {
        InlineBrTarget = 0, InlineField = 1, InlineI = 2, InlineI8 = 3,
        InlineMethod = 4, InlineNone = 5, InlineR = 7, InlineSig = 9,
        InlineString = 10, InlineSwitch = 11, InlineTok = 12, InlineType = 13,
        InlineVar = 14, ShortInlineBrTarget = 15, ShortInlineI = 16,
        ShortInlineR = 17, ShortInlineVar = 18
    }

    public struct OpCode
    {
        internal short value;
        internal OperandType operandType;
        public short Value { get { return value; } }
        public OperandType OperandType { get { return operandType; } }
        internal OpCode(short value, OperandType operandType) { this.value = value; this.operandType = operandType; }
    }

    public static class OpCodes
    {
        // cil2c's ILDecoder only checks OperandType and Value; it doesn't need every field.
        // Add entries as needed.
    }
}

namespace System.Runtime.CompilerServices
{
    public static class IsExternalInit { }

    public static unsafe class Unsafe
    {
        public static ref T Add<T>(ref T source, int elementOffset) { fixed (T* p = &source) return ref *(p + elementOffset); }
        public static ref T Add<T>(ref T source, nint elementOffset) { fixed (T* p = &source) return ref *(p + (int)elementOffset); }
        public static T As<T>(object o) where T : class { return (T)o; }
        public static ref TTo As<TFrom, TTo>(ref TFrom source) { fixed (TFrom* p = &source) return ref *(TTo*)p; }
        public static ref T AsRef<T>(in T source) { fixed (T* p = &source) return ref *p; }
        public static int SizeOf<T>() { return sizeof(T); }
        public static bool AreSame<T>(ref T left, ref T right) { fixed (T* l = &left, r = &right) return l == r; }
        public static bool IsNullRef<T>(ref T source) { fixed (T* p = &source) return p == null; }
        public static ref T NullRef<T>() { return ref *(T*)null; }
        public static T ReadUnaligned<T>(ref byte source) { fixed (byte* p = &source) return *(T*)p; }
        public static T ReadUnaligned<T>(void* source) { return *(T*)source; }
        public static void WriteUnaligned<T>(ref byte destination, T value) { fixed (byte* p = &destination) *(T*)p = value; }
        public static void WriteUnaligned<T>(void* destination, T value) { *(T*)destination = value; }
    }
    [AttributeUsage(AttributeTargets.All)] public sealed class IsReadOnlyAttribute : Attribute { }
    [AttributeUsage(AttributeTargets.All)] public sealed class TupleElementNamesAttribute : Attribute { public TupleElementNamesAttribute(string[] transformNames) { } }
}

namespace System.Runtime.InteropServices
{
    [AttributeUsage(AttributeTargets.Parameter)] public sealed class InAttribute : Attribute { }

    public static class MemoryMarshal
    {
        public static unsafe ReadOnlySpan<T> CreateReadOnlySpan<T>(ref T reference, int length)
        {
            ReadOnlySpan<T> s;
            fixed (T* p = &reference) { s = default(ReadOnlySpan<T>); *(void**)&s = (void*)p; *(int*)((byte*)&s + sizeof(void*)) = length; }
            return s;
        }
        public static unsafe ref T GetReference<T>(ReadOnlySpan<T> span)
        {
            return ref *(T*)span._pointer;
        }
    }
}

namespace System
{
    public static class AppContext
    {
        public static bool TryGetSwitch(string switchName, out bool isEnabled) { isEnabled = false; return false; }
    }
}

namespace System.Buffers
{
    public abstract class ArrayPool<T>
    {
        private static ArrayPool<T> _shared;
        public static ArrayPool<T> Shared
        {
            get
            {
                if (_shared == null) _shared = new DefaultArrayPool<T>();
                return _shared;
            }
        }
        public abstract T[] Rent(int minimumLength);
        public abstract void Return(T[] array, bool clearArray = false);
    }
    internal class DefaultArrayPool<T> : ArrayPool<T>
    {
        public override T[] Rent(int minimumLength) { return new T[minimumLength]; }
        public override void Return(T[] array, bool clearArray) { }
    }
}

namespace System.Runtime.ConstrainedExecution
{
    public abstract class CriticalFinalizerObject
    {
        protected CriticalFinalizerObject() { }
    }
}

namespace System.Runtime.InteropServices
{
    public struct GCHandle
    {
        private IntPtr handle;
        public static GCHandle Alloc(object value) { return default(GCHandle); }
        public static GCHandle Alloc(object value, GCHandleType type) { return default(GCHandle); }
        public object Target { get { return null; } set { } }
        public IntPtr AddrOfPinnedObject() { return IntPtr.Zero; }
        public bool IsAllocated { get { return false; } }
        public void Free() { }
    }
    public enum GCHandleType { Weak = 0, WeakTrackResurrection = 1, Normal = 2, Pinned = 3 }

    public abstract class SafeBuffer : SafeHandle
    {
        protected SafeBuffer(bool ownsHandle) : base(System.IntPtr.Zero, ownsHandle) { }
        public unsafe void AcquirePointer(ref byte* pointer) { pointer = null; }
        public void ReleasePointer() { }
        public ulong ByteLength { get; set; }
    }

    public abstract class SafeHandle : IDisposable
    {
        protected IntPtr handle;
        private bool _ownsHandle;
        protected SafeHandle(IntPtr invalidHandleValue, bool ownsHandle) { handle = invalidHandleValue; _ownsHandle = ownsHandle; }
        public abstract bool IsInvalid { get; }
        public bool IsClosed { get { return false; } }
        public IntPtr DangerousGetHandle() { return handle; }
        public void DangerousAddRef(ref bool success) { success = true; }
        public void DangerousRelease() { }
        protected abstract bool ReleaseHandle();
        public void Dispose() { if (_ownsHandle) ReleaseHandle(); }
        public void Close() { Dispose(); }
    }

    public static unsafe class Marshal
    {
        [Cil2C.Runtime.RuntimeImport("cil_native_alloc")] private static extern void* Malloc(int size);
        [Cil2C.Runtime.RuntimeImport("cil_native_free")] private static extern void Free(void* ptr);

        public static IntPtr AllocHGlobal(int cb) { return new IntPtr(Malloc(cb)); }
        public static void FreeHGlobal(IntPtr hglobal) { Free(hglobal.ToPointer()); }
        public static void Copy(byte[] source, int startIndex, IntPtr destination, int length)
        {
            byte* dst = (byte*)destination.ToPointer();
            for (int i = 0; i < length; i++) dst[i] = source[startIndex + i];
        }
        public static void Copy(IntPtr source, byte[] destination, int startIndex, int length)
        {
            byte* src = (byte*)source.ToPointer();
            for (int i = 0; i < length; i++) destination[startIndex + i] = src[i];
        }
    }

    public static class ImmutableCollectionsMarshal
    {
        public static System.Collections.Immutable.ImmutableArray<T> AsImmutableArray<T>(T[] array)
        {
            return new System.Collections.Immutable.ImmutableArray<T>(array);
        }
    }
}

namespace System.IO.MemoryMappedFiles
{
    public class MemoryMappedFile : IDisposable
    {
        public static MemoryMappedFile CreateFromFile(System.IO.FileStream fileStream, string mapName, long capacity, MemoryMappedFileAccess access, System.IO.HandleInheritability inheritability, bool leaveOpen)
        {
            // No file mapping in this runtime; null makes System.Reflection.Metadata read the stream instead.
            return null;
        }
        public MemoryMappedViewAccessor CreateViewAccessor(long offset, long size, MemoryMappedFileAccess access) { return new MemoryMappedViewAccessor(); }
        public void Dispose() { }
    }
    public class MemoryMappedViewAccessor : IDisposable
    {
        public Microsoft.Win32.SafeHandles.SafeMemoryMappedViewHandle SafeMemoryMappedViewHandle { get { return new Microsoft.Win32.SafeHandles.SafeMemoryMappedViewHandle(); } }
        public long Capacity { get { return 0; } }
        public long PointerOffset { get { return 0; } }
        public void Dispose() { }
    }
    public enum MemoryMappedFileAccess { ReadWrite = 0, Read = 1, Write = 2, CopyOnWrite = 3, ReadExecute = 4, ReadWriteExecute = 5 }

}

namespace System.IO
{
    public enum HandleInheritability { None = 0, Inheritable = 1 }
}

namespace Microsoft.Win32.SafeHandles
{
    public unsafe class SafeMemoryMappedViewHandle : System.Runtime.InteropServices.SafeHandle
    {
        public SafeMemoryMappedViewHandle() : base(System.IntPtr.Zero, true) { }
        public override bool IsInvalid { get { return true; } }
        protected override bool ReleaseHandle() { return true; }
        public void AcquirePointer(ref byte* pointer) { pointer = null; }
        public void ReleasePointer() { }
    }
}

namespace System.Threading
{
    public static class Volatile
    {
        public static T Read<T>(ref T location) where T : class { return location; }
        public static int Read(ref int location) { return location; }
        public static long Read(ref long location) { return location; }
        public static void Write<T>(ref T location, T value) where T : class { location = value; }
        public static void Write(ref int location, int value) { location = value; }
    }

}

namespace System.Runtime.Versioning
{
    [AttributeUsage(AttributeTargets.Assembly)] public sealed class TargetFrameworkAttribute : Attribute { public TargetFrameworkAttribute(string frameworkName) { } public string FrameworkDisplayName { get; set; } }
}

// ---- BinaryPrimitives ----
namespace System.Buffers.Binary
{
    public static class BinaryPrimitives
    {
        public static short ReadInt16LittleEndian(ReadOnlySpan<byte> source) { unsafe { byte* p = (byte*)source._pointer; return (short)(p[0] | (p[1] << 8)); } }
        public static ushort ReadUInt16LittleEndian(ReadOnlySpan<byte> source) { return (ushort)ReadInt16LittleEndian(source); }
        public static int ReadInt32LittleEndian(ReadOnlySpan<byte> source) { unsafe { byte* p = (byte*)source._pointer; return p[0] | (p[1] << 8) | (p[2] << 16) | (p[3] << 24); } }
        public static uint ReadUInt32LittleEndian(ReadOnlySpan<byte> source) { return (uint)ReadInt32LittleEndian(source); }
        public static long ReadInt64LittleEndian(ReadOnlySpan<byte> source) { unsafe { byte* p = (byte*)source._pointer; uint lo = (uint)(p[0] | (p[1] << 8) | (p[2] << 16) | (p[3] << 24)); uint hi = (uint)(p[4] | (p[5] << 8) | (p[6] << 16) | (p[7] << 24)); return (long)(((ulong)hi << 32) | lo); } }
        public static ulong ReadUInt64LittleEndian(ReadOnlySpan<byte> source) { return (ulong)ReadInt64LittleEndian(source); }

        public static ushort ReverseEndianness(ushort value) { return (ushort)((value >> 8) | (value << 8)); }
        public static short ReverseEndianness(short value) { return (short)ReverseEndianness((ushort)value); }
        public static uint ReverseEndianness(uint value) { return (value >> 24) | ((value >> 8) & 0xFF00) | ((value << 8) & 0xFF0000) | (value << 24); }
        public static int ReverseEndianness(int value) { return (int)ReverseEndianness((uint)value); }
        public static ulong ReverseEndianness(ulong value) { return ((ulong)ReverseEndianness((uint)value) << 32) | ReverseEndianness((uint)(value >> 32)); }
        public static long ReverseEndianness(long value) { return (long)ReverseEndianness((ulong)value); }
    }
}

namespace System
{
    public static class MemoryExtensions
    {
        public static Span<T> AsSpan<T>(this T[] array)
        {
            Span<T> s = default(Span<T>);
            if (array != null && array.Length > 0)
            {
                unsafe { s._pointer = RT.ArrayData(array); }
                s._length = array.Length;
            }
            return s;
        }
        public static unsafe int IndexOf<T>(this ReadOnlySpan<T> span, T value)
        {
            var c = System.Collections.Generic.EqualityComparer<T>.Default;
            for (int i = 0; i < span.Length; i++)
                if (c.Equals(((T*)span._pointer)[i], value)) return i;
            return -1;
        }
        public static unsafe int IndexOfAny<T>(this ReadOnlySpan<T> span, T value0, T value1)
        {
            var c = System.Collections.Generic.EqualityComparer<T>.Default;
            for (int i = 0; i < span.Length; i++)
            {
                T v = ((T*)span._pointer)[i];
                if (c.Equals(v, value0) || c.Equals(v, value1)) return i;
            }
            return -1;
        }
        public static unsafe int IndexOfAny<T>(this ReadOnlySpan<T> span, T value0, T value1, T value2)
        {
            var c = System.Collections.Generic.EqualityComparer<T>.Default;
            for (int i = 0; i < span.Length; i++)
            {
                T v = ((T*)span._pointer)[i];
                if (c.Equals(v, value0) || c.Equals(v, value1) || c.Equals(v, value2)) return i;
            }
            return -1;
        }
        public static unsafe bool SequenceEqual<T>(this ReadOnlySpan<T> span, ReadOnlySpan<T> other)
        {
            if (span.Length != other.Length) return false;
            var c = System.Collections.Generic.EqualityComparer<T>.Default;
            for (int i = 0; i < span.Length; i++)
                if (!c.Equals(((T*)span._pointer)[i], ((T*)other._pointer)[i])) return false;
            return true;
        }
    }
}
