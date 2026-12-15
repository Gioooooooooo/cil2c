# cil2c

Ahead-of-time compiler from .NET CIL bytecode to portable C99.

cil2c takes a .NET assembly (any program compiled by the C# compiler) and produces
a single C file that can be built with any C11 compiler on any platform. There is no
JIT, no .NET runtime dependency, and no emulator. The generated code links against a
small C runtime (~1,900 lines) that provides a garbage collector, exception handling,
string formatting, and file I/O.

**Production use:** cil2c compiles a full commercial Xbox 360 game (60,000+ lines of C#,
the XNA framework, 1,200+ methods) to native code that runs on the PlayStation 3's
Cell Broadband Engine via `ppu-gcc`, and on Windows via MSVC. Both targets produce
identical output for the 19-program test suite.

**Self-hosting:** cil2c compiles itself. cil2c (C#), together with
System.Reflection.Metadata and the cil2c corlib, is compiled to C (4,794 methods,
1,049 types, ~174,000 lines), and MSVC builds that into a native `cil2c.exe` (1.2 MB)
whose only dependency is `KERNEL32.dll`. The native compiler then compiles cil2c
again, and its output is **byte-for-byte identical** to the output of the .NET-hosted
compiler: the bootstrap reaches a fixed point. The native compiler also produces
identical C for every program in the test suite. A prebuilt `cil2c.exe` is attached
to the [Releases](../../releases) page; to reproduce it:

```powershell
powershell -ExecutionPolicy Bypass -File tools/selfhost.ps1   # stage 0 -> stage 1 -> fixed-point check
```

## Quick start

```powershell
# Prerequisites: .NET 9 SDK, Visual Studio 2022 (C++ workload), Python 3.8+

# Build the compiler and corlib
dotnet build compiler/Cil2C/Cil2C.csproj -c Release -o out/cil2c-bin
dotnet build bcl/corlib/Cil2C.Corlib.csproj -c Release -o out/corlib-bin

# Compile a test program: C# -> IL -> C -> native
csc -nologo -nostdlib -out:hello.dll -r:out/corlib-bin/Cil2C.Corlib.dll tests/programs/01_hello.cs
dotnet out/cil2c-bin/cil2c.dll -o hello.c hello.dll out/corlib-bin/Cil2C.Corlib.dll
cl /O2 /std:c11 /I runtime hello.c runtime/*.c runtime/platform/*.c
hello.exe

# Run the full test suite (19 programs x 2 configs = 38 tests, automated)
python tests/run_tests.py
```

## How it works

```
 program.dll ──┐
               ├──▶ cil2c ──▶ program.c ──┬──▶ cl.exe  (Windows)
 corlib.dll  ──┘      │                   ├──▶ gcc     (Linux/Mac)
                       │                   └──▶ ppu-gcc (PS3 Cell)
                       │
              runtime/*.c (GC, exceptions, strings, I/O)
```

1. **Load** all input assemblies via `System.Reflection.Metadata` (no Mono/Cecil dependency)
2. **Resolve** type references by namespace + name across all inputs (the program's references
   to `System.Runtime` / `mscorlib` bind to `Cil2C.Corlib`)
3. **Compile** reachability-driven from the entry point: methods are emitted only when called,
   addressed, or needed in a vtable of an instantiated type
4. **Monomorphize** all generics (value types and reference types alike) -- no runtime generic
   dictionaries, `constrained.` calls and `EqualityComparer<T>.Default` resolve statically
5. **Emit** one C99 translation unit where every method is `static`, enabling whole-program
   optimization by the C compiler; or `--split N` for parallel compilation

## Architecture

| Directory | Lines | What |
|---|---|---|
| `compiler/Cil2C/` | 3,300 | The compiler: CIL reader, type system, method compiler, C emitter, name mangler |
| `runtime/` | 1,900 | C runtime: mark-sweep GC (conservative stack scan, precise heap tracing), `setjmp`/`longjmp` exceptions, string formatting, file I/O, platform abstraction |
| `bcl/corlib/` | 3,800 | `Cil2C.Corlib`: replacement for mscorlib/System.Runtime in C# -- collections, delegates, strings, spans, I/O, exceptions |
| `tests/` | 2,000 | 19 test programs + differential runner (`run_tests.py`) |
| `docs/COMPILER.md` | -- | Full compiler specification: object model, opcode translation, exceptions, GC, name mangling |

**Total: ~11,000 lines of source.**

## Compiler design highlights

- **Evaluation stack to typed C locals.** CIL's stack-based IL becomes named locals (`s0i`, `s1o`, `s0f`),
  one per (depth, type kind). ECMA-335 guarantees the same stack shape at every instruction on every path.
- **`setjmp`/`longjmp` exceptions.** Each `try` region pushes a frame; `throw` pops and `longjmp`s to it.
  `leave` runs crossed `finally` blocks. No platform-specific unwinding.
- **Conservative stack + precise heap GC.** The collector scans the C stack conservatively (after
  `setjmp` spills registers), but traces heap objects precisely using compiler-generated reference
  offset tables. Interior pointers (into arrays, fields, spans) keep their object alive.
- **Big-endian safe.** `InitializeArray` (C# collection initializers) decodes RVA data from
  little-endian at compile time into typed C arrays, so the same generated code works on both
  little-endian (x86) and big-endian (Cell PPU) targets.
- **Devirtualization.** `callvirt` on non-virtual, `final`, or sealed-type methods becomes a direct call.
- **Whole-program dead code elimination.** Unreachable methods and type descriptors are never emitted.

## Object model

```c
// Every heap object
struct cil_object { const cil_type* type; };

// GC header (negative offset): cil_gchdr { next; size << 2 | flags }
// Classes: C struct, first member is base class struct (upcast = free)
// Strings: { header; int32 length; uint16 chars[] }  (UTF-16, NUL-terminated)
// Arrays:  { header; int32 length; int32 reserved; elements[] }  (8-byte aligned)
```

## Test suite

The 19 test programs cover:

| # | Test | What it exercises |
|---|---|---|
| 01 | hello | Console output, string interpolation, entry point |
| 02 | int_arith | 32/64-bit arithmetic, overflow, div-by-zero exceptions |
| 03 | float | IEEE 754 edge cases, NaN, infinity, float-to-int saturation |
| 04 | control_flow | Loops, switch, goto, nested branches |
| 05 | classes | Inheritance, virtual dispatch, abstract, sealed |
| 06 | structs | Value types, copy semantics, ref/out, nested structs |
| 07 | boxing_enums | Box/unbox, Nullable, enum operations |
| 08 | arrays | SZ arrays, multi-dimensional, covariance, bounds checks |
| 09 | strings | String operations, comparison, formatting, StringBuilder |
| 10 | generics | Monomorphization, constraints, generic collections |
| 11 | collections | List, Dictionary, Queue, Stack, sorting, LINQ-like patterns |
| 12 | delegates | Multicast delegates, events, closures, Combine/Remove |
| 13 | exceptions | try/catch/finally, nested, rethrow, type filters |
| 14 | gc_stress | Allocation-heavy workloads, interior pointers, weak survival |
| 15 | static_init | Static constructors, beforefieldinit, circular dependencies |
| 16 | iterators | yield return state machines, nested iterators |
| 17 | interfaces | Interface dispatch, explicit implementation, generics |
| 18 | algorithms | Sorting, binary search, graph traversal, complex generics |
| 19 | io_misc | File I/O, paths, environment, process exit codes |

Each test is compiled twice (optimized and debug), run on .NET 9, then compiled through
cil2c + MSVC and compared line-by-line. The GC threshold is lowered to 256 KB so collections
happen frequently. All 38 runs must match for the suite to pass.

## Cross-compilation

cil2c generates standard C99. The same `.c` output compiles on any target:

```bash
# Windows (MSVC)
cl /O2 /std:c11 /I runtime program.c runtime/*.c runtime/platform/*.c

# Linux/macOS (GCC or Clang)
gcc -O2 -std=c11 -I runtime program.c runtime/*.c runtime/platform/*.c -lm -o program

# PS3 (PSL1GHT ppu-gcc)
ppu-gcc -O2 -std=c11 -I runtime program.c runtime/*.c runtime/platform/*.c -lrt -lm -o program.elf
```

## Limitations

- **Single-threaded runtime.** The GC and exception system assume one thread. Thread support
  (safepoints, per-thread stack registration, allocator lock) is designed but not implemented.
- **No reflection beyond `typeof`.** `Type.GetTypeFromHandle` works; other reflection APIs do not.
- **No dynamic code generation.** `Reflection.Emit`, `Expression.Compile`, and `DynamicMethod`
  are not supported.
- **No finalizers or weak references.**
- **No stack traces.** `Exception.StackTrace` is not implemented.
- **No exception filters** (`catch when`), `calli`, `localloc`, generic virtual methods, or
  explicit-layout structs.

These limitations match the needs of the target application (a large XNA game written in C# 3)
and are documented in the compiler -- unsupported features produce a compile-time error naming
the method and IL offset.

## Environment variables

| Variable | Default | Effect |
|---|---|---|
| `CIL2C_GC_THRESHOLD` | 4194304 (4 MB) | Bytes allocated between collections |
| `CIL2C_GC_STATS` | 0 | Print collector statistics at exit |

## License

MIT
