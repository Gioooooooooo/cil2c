using System.Buffers.Binary;
using System.Reflection;
using System.Reflection.Emit;
using System.Reflection.Metadata;

namespace Cil2C;

public sealed class Instr
{
    public int Offset, Next;
    public ILOpCode Op;
    public long I;          // integer operand / variable index
    public double R;        // ldc.r4 / ldc.r8
    public int Token;       // metadata token operand
    public int Target = -1; // branch target
    public int[] Targets;   // switch targets
}

/// <summary>Decodes a CIL byte stream (ECMA-335 Partition III) into instructions.</summary>
public static class ILDecoder
{
    static readonly Dictionary<int, OperandType> operandTypes = Build();

    // Operand kinds per ECMA-335 Partition III, written out rather than read from
    // System.Reflection.Emit.OpCodes by reflection so that cil2c can compile itself.
    static Dictionary<int, OperandType> Build()
    {
        var d = new Dictionary<int, OperandType>();
        void Range(int first, int last, OperandType t) { for (int c = first; c <= last; c++) d[c] = t; }
        const OperandType None = OperandType.InlineNone, Type = OperandType.InlineType;

        Range(0x00, 0x0D, None);                                  // nop .. stloc.3
        Range(0x0E, 0x13, OperandType.ShortInlineVar);            // ldarg.s .. stloc.s
        Range(0x14, 0x1E, None);                                  // ldnull, ldc.i4.m1 .. ldc.i4.8
        d[0x1F] = OperandType.ShortInlineI;                       // ldc.i4.s
        d[0x20] = OperandType.InlineI;                            // ldc.i4
        d[0x21] = OperandType.InlineI8;                           // ldc.i8
        d[0x22] = OperandType.ShortInlineR;                       // ldc.r4
        d[0x23] = OperandType.InlineR;                            // ldc.r8
        Range(0x25, 0x26, None);                                  // dup, pop
        d[0x27] = OperandType.InlineMethod;                       // jmp
        d[0x28] = OperandType.InlineMethod;                       // call
        d[0x29] = OperandType.InlineSig;                          // calli
        d[0x2A] = None;                                           // ret
        Range(0x2B, 0x37, OperandType.ShortInlineBrTarget);       // br.s .. blt.un.s
        Range(0x38, 0x44, OperandType.InlineBrTarget);            // br .. blt.un
        d[0x45] = OperandType.InlineSwitch;                       // switch
        Range(0x46, 0x6E, None);                                  // ldind.*, stind.*, arithmetic, conv.*
        d[0x6F] = OperandType.InlineMethod;                       // callvirt
        Range(0x70, 0x71, Type);                                  // cpobj, ldobj
        d[0x72] = OperandType.InlineString;                       // ldstr
        d[0x73] = OperandType.InlineMethod;                       // newobj
        Range(0x74, 0x75, Type);                                  // castclass, isinst
        d[0x76] = None;                                           // conv.r.un
        d[0x79] = Type;                                           // unbox
        d[0x7A] = None;                                           // throw
        Range(0x7B, 0x80, OperandType.InlineField);               // ldfld .. stsfld
        d[0x81] = Type;                                           // stobj
        Range(0x82, 0x8B, None);                                  // conv.ovf.*.un
        Range(0x8C, 0x8D, Type);                                  // box, newarr
        d[0x8E] = None;                                           // ldlen
        d[0x8F] = Type;                                           // ldelema
        Range(0x90, 0xA2, None);                                  // ldelem.* / stelem.*
        Range(0xA3, 0xA5, Type);                                  // ldelem, stelem, unbox.any
        Range(0xB3, 0xBA, None);                                  // conv.ovf.*
        d[0xC2] = Type;                                           // refanyval
        d[0xC3] = None;                                           // ckfinite
        d[0xC6] = Type;                                           // mkrefany
        d[0xD0] = OperandType.InlineTok;                          // ldtoken
        Range(0xD1, 0xDC, None);                                  // conv.u2 .. endfinally
        d[0xDD] = OperandType.InlineBrTarget;                     // leave
        d[0xDE] = OperandType.ShortInlineBrTarget;                // leave.s
        Range(0xDF, 0xE0, None);                                  // stind.i, conv.u
        Range(0xFE00, 0xFE05, None);                              // arglist, ceq .. clt.un
        Range(0xFE06, 0xFE07, OperandType.InlineMethod);          // ldftn, ldvirtftn
        Range(0xFE09, 0xFE0E, OperandType.InlineVar);             // ldarg .. stloc
        d[0xFE0F] = None;                                         // localloc
        d[0xFE11] = None;                                         // endfilter
        d[0xFE12] = OperandType.ShortInlineI;                     // unaligned.
        Range(0xFE13, 0xFE14, None);                              // volatile., tail.
        Range(0xFE15, 0xFE16, Type);                              // initobj, constrained.
        Range(0xFE17, 0xFE18, None);                              // cpblk, initblk
        d[0xFE19] = OperandType.ShortInlineI;                     // no.
        d[0xFE1A] = None;                                         // rethrow
        d[0xFE1C] = Type;                                         // sizeof
        Range(0xFE1D, 0xFE1E, None);                              // refanytype, readonly.
        return d;
    }

    public static List<Instr> Decode(byte[] il)
    {
        var list = new List<Instr>();
        int p = 0;
        while (p < il.Length)
        {
            var ins = new Instr { Offset = p };
            int code = il[p++];
            if (code == 0xFE) code = 0xFE00 | il[p++];
            ins.Op = (ILOpCode)code;
            if (!operandTypes.TryGetValue(code, out var ot)) throw new CompileError($"invalid opcode 0x{code:X} at IL_{ins.Offset:X4}");
            var s = il.AsSpan();
            switch (ot)
            {
                case OperandType.InlineNone: break;
                case OperandType.ShortInlineBrTarget: { int d = (sbyte)il[p]; p += 1; ins.Target = p + d; break; }
                case OperandType.InlineBrTarget: { int d = BinaryPrimitives.ReadInt32LittleEndian(s[p..]); p += 4; ins.Target = p + d; break; }
                case OperandType.ShortInlineI: ins.I = ins.Op == ILOpCode.Ldc_i4_s ? (sbyte)il[p] : il[p]; p += 1; break;
                case OperandType.ShortInlineVar: ins.I = il[p]; p += 1; break;
                case OperandType.InlineVar: ins.I = BinaryPrimitives.ReadUInt16LittleEndian(s[p..]); p += 2; break;
                case OperandType.InlineI: ins.I = BinaryPrimitives.ReadInt32LittleEndian(s[p..]); p += 4; break;
                case OperandType.InlineI8: ins.I = BinaryPrimitives.ReadInt64LittleEndian(s[p..]); p += 8; break;
                case OperandType.ShortInlineR: ins.R = BitConverter.Int32BitsToSingle(BinaryPrimitives.ReadInt32LittleEndian(s[p..])); p += 4; break;
                case OperandType.InlineR: ins.R = BitConverter.Int64BitsToDouble(BinaryPrimitives.ReadInt64LittleEndian(s[p..])); p += 8; break;
                case OperandType.InlineSwitch:
                    {
                        int n = BinaryPrimitives.ReadInt32LittleEndian(s[p..]); p += 4;
                        int baseOff = p + 4 * n;
                        ins.Targets = new int[n];
                        for (int i = 0; i < n; i++) { ins.Targets[i] = baseOff + BinaryPrimitives.ReadInt32LittleEndian(s[p..]); p += 4; }
                        break;
                    }
                default: ins.Token = BinaryPrimitives.ReadInt32LittleEndian(s[p..]); p += 4; break; // field/method/type/string/sig/tok
            }
            ins.Next = p;
            list.Add(ins);
        }
        return list;
    }
}
