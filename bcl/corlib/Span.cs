// Minimal ReadOnlySpan<T>/Span<T>: just enough for the code Roslyn emits when it targets
// .NET 8+ (string.Concat over spans for `string + char`). Layout { pointer, length } is
// relied on by runtime/cil_runtime.c (cil_span_init). A span only lives on the stack, where
// the conservative stack scan keeps the memory it points into alive.
using Cil2C.Runtime;

namespace System
{
    public unsafe struct ReadOnlySpan<T>
    {
        internal void* _pointer;
        internal int _length;

        [RuntimeImport("cil_span_init")] public extern ReadOnlySpan(ref T reference);
        public unsafe ReadOnlySpan(void* pointer, int length) { _pointer = pointer; _length = length; }

        public int Length { get { return _length; } }
        public bool IsEmpty { get { return _length == 0; } }

        public unsafe ref readonly T this[int index]
        {
            get
            {
                if ((uint)index >= (uint)_length) throw new IndexOutOfRangeException();
                return ref ((T*)_pointer)[index];
            }
        }

        public unsafe T[] ToArray()
        {
            if (_length == 0) return Array.Empty<T>();
            T[] arr = new T[_length];
            for (int i = 0; i < _length; i++) arr[i] = ((T*)_pointer)[i];
            return arr;
        }

        public unsafe ReadOnlySpan<T> Slice(int start, int length)
        {
            if ((uint)start > (uint)_length || (uint)length > (uint)(_length - start)) throw new ArgumentOutOfRangeException();
            ReadOnlySpan<T> s = default(ReadOnlySpan<T>);
            s._pointer = (byte*)_pointer + start * sizeof(T);
            s._length = length;
            return s;
        }

        public static implicit operator ReadOnlySpan<T>(T[] array)
        {
            ReadOnlySpan<T> s = default(ReadOnlySpan<T>);
            if (array != null && array.Length > 0) { s._pointer = RT.ArrayData(array); s._length = array.Length; }
            return s;
        }
    }

    public unsafe struct Span<T>
    {
        internal void* _pointer;
        internal int _length;

        [RuntimeImport("cil_span_init")] public extern Span(ref T reference);
        public unsafe Span(void* pointer, int length) { _pointer = pointer; _length = length; }

        public int Length { get { return _length; } }

        public unsafe Span<T> Slice(int start, int length)
        {
            if ((uint)start > (uint)_length || (uint)length > (uint)(_length - start)) throw new ArgumentOutOfRangeException();
            Span<T> s = default(Span<T>);
            s._pointer = (byte*)_pointer + start * sizeof(T);
            s._length = length;
            return s;
        }

        public unsafe void CopyTo(Span<T> destination)
        {
            for (int i = 0; i < _length; i++) ((T*)destination._pointer)[i] = ((T*)_pointer)[i];
        }

        public static implicit operator ReadOnlySpan<T>(Span<T> span)
        {
            ReadOnlySpan<T> s = default(ReadOnlySpan<T>);
            s._pointer = span._pointer;
            s._length = span._length;
            return s;
        }
    }
}
