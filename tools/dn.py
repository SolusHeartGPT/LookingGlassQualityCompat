import struct, sys

class PE:
    def __init__(self, path):
        self.d = open(path, 'rb').read()
        d = self.d
        pe = struct.unpack_from('<I', d, 0x3c)[0]
        nsec = struct.unpack_from('<H', d, pe + 6)[0]
        optsz = struct.unpack_from('<H', d, pe + 20)[0]
        opt = pe + 24
        magic = struct.unpack_from('<H', d, opt)[0]
        ddoff = opt + (96 if magic == 0x10b else 112)
        self.secs = []
        so = opt + optsz
        for i in range(nsec):
            o = so + i * 40
            vs, va, rs, rp = struct.unpack_from('<IIII', d, o + 8)
            self.secs.append((va, vs, rp, rs))
        clr_rva = struct.unpack_from('<I', d, ddoff + 14 * 8)[0]
        clr = self.off(clr_rva)
        md_rva, md_size = struct.unpack_from('<II', d, clr + 8)
        self.md = self.off(md_rva)
        self._parse_md()

    def off(self, rva):
        for va, vs, rp, rs in self.secs:
            if va <= rva < va + max(vs, rs):
                return rva - va + rp
        raise ValueError(hex(rva))

    def _parse_md(self):
        d = self.d; md = self.md
        assert struct.unpack_from('<I', d, md)[0] == 0x424A5342
        vl = struct.unpack_from('<I', d, md + 12)[0]
        o = md + 16 + vl
        o += 2
        ns = struct.unpack_from('<H', d, o)[0]; o += 2
        self.streams = {}
        for i in range(ns):
            so, ss = struct.unpack_from('<II', d, o); o += 8
            e = d.index(b'\0', o)
            name = d[o:e].decode()
            o = (e + 1 + 3) & ~3
            self.streams[name] = (md + so, ss)
        self.strs = self.streams['#Strings']
        self.us = self.streams['#US']
        self.blob = self.streams['#Blob']
        t, ts = self.streams['#~']
        hs = d[t + 6]
        self.ssz = 4 if hs & 1 else 2
        self.gsz = 4 if hs & 2 else 2
        self.bsz = 4 if hs & 4 else 2
        valid = struct.unpack_from('<Q', d, t + 8)[0]
        o = t + 24
        self.rows = {}
        for i in range(64):
            if valid >> i & 1:
                self.rows[i] = struct.unpack_from('<I', d, o)[0]; o += 4
        self._schema()
        self.tables = {}
        for i in sorted(self.rows):
            cols = self.schema[i]
            sizes = [self.colsize(c) for c in cols]
            rl = sum(sizes)
            rows = []
            for r in range(self.rows[i]):
                row = []
                p = o
                for c, s in zip(cols, sizes):
                    row.append(int.from_bytes(d[p:p + s], 'little')); p += s
                rows.append(row)
                o += rl
            self.tables[i] = rows

    def S(self, i):
        b, s = self.strs
        e = self.d.index(b'\0', b + i)
        return self.d[b + i:e].decode('utf8', 'replace')

    def US(self, i):
        b, s = self.us
        p = b + i
        l = self.d[p]
        if l & 0x80 == 0: p += 1
        elif l & 0xC0 == 0x80:
            l = ((l & 0x3f) << 8) | self.d[p + 1]; p += 2
        else:
            l = ((l & 0x1f) << 24) | (self.d[p + 1] << 16) | (self.d[p + 2] << 8) | self.d[p + 3]; p += 4
        return self.d[p:p + max(l - 1, 0)].decode('utf-16le', 'replace')

    def blobbytes(self, i):
        b, s = self.blob
        p = b + i
        l = self.d[p]
        if l & 0x80 == 0: p += 1
        elif l & 0xC0 == 0x80:
            l = ((l & 0x3f) << 8) | self.d[p + 1]; p += 2
        else:
            l = ((l & 0x1f) << 24) | (self.d[p + 1] << 16) | (self.d[p + 2] << 8) | self.d[p + 3]; p += 4
        return self.d[p:p + l]

    def idx(self, tbl):
        return 4 if self.rows.get(tbl, 0) > 0xFFFF else 2

    def coded(self, tables, bits):
        m = max(self.rows.get(t, 0) if t is not None else 0 for t in tables)
        return 4 if m >= (1 << (16 - bits)) else 2

    def colsize(self, c):
        if isinstance(c, int): return c
        k = c[0]
        if k == 'S': return self.ssz
        if k == 'G': return self.gsz
        if k == 'B': return self.bsz
        if k == 'T': return self.idx(c[1])
        if k == 'C': return self.coded(c[1], c[2])

    def _schema(self):
        S = ('S',); G = ('G',); B = ('B',)
        T = lambda n: ('T', n)
        C = lambda ts, b: ('C', ts, b)
        TDR = C([2, 1, 27], 2)
        HC = C([4, 8, 23], 2)
        HCA = C([6, 4, 1, 2, 8, 9, 10, 0, None, 23, 20, 17, 26, 27, 32, 35, 38, 39, 40, 42, 43, 44], 5)
        HFM = C([4, 8], 1)
        HDS = C([2, 6, 32], 2)
        MRP = C([2, 1, 26, 6, 27], 3)
        HS = C([20, 23], 1)
        MDR = C([6, 10], 1)
        MF = C([4, 6], 1)
        IMP = C([38, 35, 39], 2)
        CAT = C([None, None, 6, 10, None], 3)
        RS = C([0, 26, 35, 1], 2)
        TMD = C([2, 6], 1)
        self.schema = {
            0: [2, S, G, G, G], 1: [RS, S, S], 2: [4, S, S, TDR, T(4), T(6)],
            3: [T(4)], 4: [2, S, B], 5: [T(6)], 6: [4, 2, 2, S, B, T(8)], 7: [T(8)],
            8: [2, 2, S], 9: [T(2), TDR], 10: [MRP, S, B], 11: [2, HC, B],
            12: [HCA, CAT, B], 13: [HFM, B], 14: [2, HDS, B], 15: [2, 4, T(2)],
            16: [4, T(4)], 17: [B], 18: [T(2), T(20)], 19: [T(20)], 20: [2, S, TDR],
            21: [T(2), T(23)], 22: [T(23)], 23: [2, S, B], 24: [2, T(6), HS],
            25: [T(2), MDR, MDR], 26: [S], 27: [B], 28: [2, MF, S, T(26)],
            29: [4, T(4)], 30: [4, 4], 31: [4], 32: [4, 2, 2, 2, 2, 4, B, S, S],
            33: [4], 34: [4, 4, 4], 35: [2, 2, 2, 2, 4, B, S, S, B], 36: [4, T(35)],
            37: [4, 4, 4, T(35)], 38: [4, S, B], 39: [4, 4, S, S, IMP],
            40: [4, 4, S, IMP], 41: [T(2), T(2)], 42: [2, 2, TMD, S], 43: [MDR, B],
            44: [T(42), TDR],
        }

    # helpers
    def typename(self, i):  # TypeDef row index (1-based)
        r = self.tables[2][i - 1]
        return (self.S(r[2]) + '.' if self.S(r[2]) else '') + self.S(r[1])

    def typeref(self, i):
        r = self.tables[1][i - 1]
        return (self.S(r[2]) + '.' if self.S(r[2]) else '') + self.S(r[1])

    def tdr(self, v):
        t = v & 3; i = v >> 2
        if i == 0: return '?'
        if t == 0: return self.typename(i)
        if t == 1: return self.typeref(i)
        return 'TypeSpec#%d' % i

    def methods_of(self, ti):
        tds = self.tables[2]; md = self.tables[6]
        start = tds[ti][5] - 1
        end = (tds[ti + 1][5] - 1) if ti + 1 < len(tds) else len(md)
        return range(start, end)

    def fields_of(self, ti):
        tds = self.tables[2]; fl = self.tables[4]
        start = tds[ti][4] - 1
        end = (tds[ti + 1][4] - 1) if ti + 1 < len(tds) else len(fl)
        return range(start, end)

    def method_full(self, mi):
        # mi 0-based into MethodDef
        for ti in range(len(self.tables[2])):
            if mi in self.methods_of(ti):
                return self.typename(ti + 1) + '::' + self.S(self.tables[6][mi][3])
        return '?'

    def resolve(self, tok):
        t = tok >> 24; i = tok & 0xffffff
        if t == 0x70: return '"' + self.US(i) + '"'
        if t == 0x0a:
            r = self.tables[10][i - 1]
            p = r[0]; pt = p & 7; pi = p >> 3
            if pt == 0: cn = self.typename(pi)
            elif pt == 1: cn = self.typeref(pi)
            elif pt == 4: cn = self.method_full(pi - 1).split('::')[0]
            else: cn = 'spec#%d' % pi
            return cn + '::' + self.S(r[1])
        if t == 0x06: return self.method_full(i - 1)
        if t == 0x04:
            for ti in range(len(self.tables[2])):
                if i - 1 in self.fields_of(ti):
                    return self.typename(ti + 1) + '::' + self.S(self.tables[4][i - 1][1])
        if t == 0x01: return self.typeref(i)
        if t == 0x02: return self.typename(i)
        if t == 0x2b:
            r = self.tables[43][i - 1]
            m = r[0]
            return 'spec<' + self.resolve(((0x06 if m & 1 == 0 else 0x0a) << 24) | (m >> 1)) + '>'
        if t == 0x1b: return 'TypeSpec#%d' % i
        return hex(tok)

    def body(self, mi):
        rva = self.tables[6][mi][0]
        if rva == 0: return None
        o = self.off(rva)
        d = self.d
        b = d[o]
        if b & 3 == 2:
            sz = b >> 2
            return d[o + 1:o + 1 + sz], []
        flags_size = struct.unpack_from('<H', d, o)[0]
        hdr = (flags_size >> 12) * 4
        codesz = struct.unpack_from('<I', d, o + 4)[0]
        return d[o + hdr:o + hdr + codesz], []

OPS = {}
def _init_ops():
    one = """00 nop;01 break;02 ldarg.0;03 ldarg.1;04 ldarg.2;05 ldarg.3;06 ldloc.0;07 ldloc.1;08 ldloc.2;09 ldloc.3;0a stloc.0;0b stloc.1;0c stloc.2;0d stloc.3;
14 ldnull;15 ldc.i4.m1;16 ldc.i4.0;17 ldc.i4.1;18 ldc.i4.2;19 ldc.i4.3;1a ldc.i4.4;1b ldc.i4.5;1c ldc.i4.6;1d ldc.i4.7;1e ldc.i4.8;
25 dup;26 pop;2a ret;46 ldind.i1;47 ldind.u1;48 ldind.i2;49 ldind.u2;4a ldind.i4;4b ldind.u4;4c ldind.i8;4d ldind.i;4e ldind.r4;4f ldind.r8;50 ldind.ref;51 stind.ref;52 stind.i1;53 stind.i2;54 stind.i4;55 stind.i8;56 stind.r4;57 stind.r8;
58 add;59 sub;5a mul;5b div;5c div.un;5d rem;5e rem.un;5f and;60 or;61 xor;62 shl;63 shr;64 shr.un;65 neg;66 not;
67 conv.i1;68 conv.i2;69 conv.i4;6a conv.i8;6b conv.r4;6c conv.r8;6d conv.u4;6e conv.u8;76 conv.r.un;7a throw;8e ldlen;
90 ldelem.i1;91 ldelem.u1;92 ldelem.i2;93 ldelem.u2;94 ldelem.i4;95 ldelem.u4;96 ldelem.i8;97 ldelem.i;98 ldelem.r4;99 ldelem.r8;9a ldelem.ref;
9b stelem.i;9c stelem.i1;9d stelem.i2;9e stelem.i4;9f stelem.i8;a0 stelem.r4;a1 stelem.r8;a2 stelem.ref;
d1 conv.u2;d2 conv.u1;d3 conv.i;d6 add.ovf;d8 mul.ovf;dc endfinally;"""
    for e in one.replace('\n', '').split(';'):
        if e.strip():
            a, n = e.split(); OPS[int(a, 16)] = (n, '')
    for a, n, k in [(0x0e, 'ldarg.s', 'u1'), (0x0f, 'ldarga.s', 'u1'), (0x10, 'starg.s', 'u1'), (0x11, 'ldloc.s', 'u1'), (0x12, 'ldloca.s', 'u1'), (0x13, 'stloc.s', 'u1'),
                    (0x1f, 'ldc.i4.s', 'i1'), (0x20, 'ldc.i4', 'i4'), (0x21, 'ldc.i8', 'i8'), (0x22, 'ldc.r4', 'r4'), (0x23, 'ldc.r8', 'r8'),
                    (0x27, 'jmp', 'tok'), (0x28, 'call', 'tok'), (0x29, 'calli', 'tok'), (0x6f, 'callvirt', 'tok'), (0x73, 'newobj', 'tok'),
                    (0x70, 'cpobj', 'tok'), (0x71, 'ldobj', 'tok'), (0x72, 'ldstr', 'tok'), (0x74, 'castclass', 'tok'), (0x75, 'isinst', 'tok'), (0x79, 'unbox', 'tok'),
                    (0x7b, 'ldfld', 'tok'), (0x7c, 'ldflda', 'tok'), (0x7d, 'stfld', 'tok'), (0x7e, 'ldsfld', 'tok'), (0x7f, 'ldsflda', 'tok'), (0x80, 'stsfld', 'tok'),
                    (0x81, 'stobj', 'tok'), (0x8c, 'box', 'tok'), (0x8d, 'newarr', 'tok'), (0x8f, 'ldelema', 'tok'), (0xa3, 'ldelem', 'tok'), (0xa4, 'stelem', 'tok'),
                    (0xa5, 'unbox.any', 'tok'), (0xc2, 'refanyval', 'tok'), (0xd0, 'ldtoken', 'tok'),
                    (0x2b, 'br.s', 'b1'), (0x2c, 'brfalse.s', 'b1'), (0x2d, 'brtrue.s', 'b1'), (0x2e, 'beq.s', 'b1'), (0x2f, 'bge.s', 'b1'), (0x30, 'bgt.s', 'b1'), (0x31, 'ble.s', 'b1'), (0x32, 'blt.s', 'b1'), (0x33, 'bne.un.s', 'b1'),
                    (0x34, 'bge.un.s', 'b1'), (0x35, 'bgt.un.s', 'b1'), (0x36, 'ble.un.s', 'b1'), (0x37, 'blt.un.s', 'b1'),
                    (0x38, 'br', 'b4'), (0x39, 'brfalse', 'b4'), (0x3a, 'brtrue', 'b4'), (0x3b, 'beq', 'b4'), (0x3c, 'bge', 'b4'), (0x3d, 'bgt', 'b4'), (0x3e, 'ble', 'b4'), (0x3f, 'blt', 'b4'), (0x40, 'bne.un', 'b4'),
                    (0x41, 'bge.un', 'b4'), (0x42, 'bgt.un', 'b4'), (0x43, 'ble.un', 'b4'), (0x44, 'blt.un', 'b4'), (0xde, 'leave.s', 'b1'), (0xdd, 'leave', 'b4'), (0x45, 'switch', 'sw')]:
        OPS[a] = (n, k)
    for a, n, k in [(0xfe01, 'ceq', ''), (0xfe02, 'cgt', ''), (0xfe03, 'cgt.un', ''), (0xfe04, 'clt', ''), (0xfe05, 'clt.un', ''), (0xfe06, 'ldftn', 'tok'), (0xfe07, 'ldvirtftn', 'tok'),
                    (0xfe09, 'ldarg', 'u2'), (0xfe0a, 'ldarga', 'u2'), (0xfe0b, 'starg', 'u2'), (0xfe0c, 'ldloc', 'u2'), (0xfe0d, 'ldloca', 'u2'), (0xfe0e, 'stloc', 'u2'),
                    (0xfe15, 'initobj', 'tok'), (0xfe16, 'constrained.', 'tok'), (0xfe1a, 'rethrow', ''), (0xfe1c, 'sizeof', 'tok'), (0xfe19, 'no.', 'u1'), (0xfe14, 'readonly.', '')]:
        OPS[a] = (n, k)
_init_ops()

def disasm(pe, mi):
    b = pe.body(mi)
    if not b: return []
    code, _ = b
    out = []; p = 0
    while p < len(code):
        st = p
        op = code[p]; p += 1
        if op == 0xfe:
            op = 0xfe00 | code[p]; p += 1
        n, k = OPS.get(op, ('op_%x' % op, ''))
        arg = ''
        if k == 'u1': arg = code[p]; p += 1
        elif k == 'i1': arg = struct.unpack_from('<b', code, p)[0]; p += 1
        elif k == 'u2': arg = struct.unpack_from('<H', code, p)[0]; p += 2
        elif k == 'i4': arg = struct.unpack_from('<i', code, p)[0]; p += 4
        elif k == 'i8': arg = struct.unpack_from('<q', code, p)[0]; p += 8
        elif k == 'r4': arg = struct.unpack_from('<f', code, p)[0]; p += 4
        elif k == 'r8': arg = struct.unpack_from('<d', code, p)[0]; p += 8
        elif k == 'tok':
            t = struct.unpack_from('<I', code, p)[0]; p += 4
            try: arg = pe.resolve(t)
            except Exception as e: arg = hex(t)
        elif k == 'b1':
            r = struct.unpack_from('<b', code, p)[0]; p += 1; arg = 'IL_%04x' % (p + r)
        elif k == 'b4':
            r = struct.unpack_from('<i', code, p)[0]; p += 4; arg = 'IL_%04x' % (p + r)
        elif k == 'sw':
            c = struct.unpack_from('<I', code, p)[0]; p += 4
            ts = struct.unpack_from('<%di' % c, code, p); p += 4 * c
            arg = ','.join('IL_%04x' % (p + t) for t in ts)
        out.append('IL_%04x: %s %s' % (st, n, arg))
    return out

if __name__ == '__main__':
    pe = PE(sys.argv[1])
    cmd = sys.argv[2]
    if cmd == 'sigs': sys.exit(0) if False else None
    if cmd == 'types':
        for ti, r in enumerate(pe.tables[2]):
            print(pe.typename(ti + 1), '| extends', pe.tdr(r[3]))
    elif cmd == 'members':
        pat = sys.argv[3] if len(sys.argv) > 3 else ''
        for ti, r in enumerate(pe.tables[2]):
            tn = pe.typename(ti + 1)
            if pat.lower() not in tn.lower(): continue
            print('TYPE', tn, '| extends', pe.tdr(r[3]))
            for f in pe.fields_of(ti): print('   F', pe.S(pe.tables[4][f][1]))
            for m in pe.methods_of(ti): print('   M', pe.S(pe.tables[6][m][3]))
    elif cmd == 'il':
        pat = sys.argv[3]
        for ti, r in enumerate(pe.tables[2]):
            for m in pe.methods_of(ti):
                full = pe.typename(ti + 1) + '::' + pe.S(pe.tables[6][m][3])
                if pat.lower() in full.lower():
                    print('====', full)
                    print('\n'.join(disasm(pe, m)))
    elif cmd == 'refs':
        for i, r in enumerate(pe.tables[35]): print(pe.S(r[6]))
    elif cmd == 'strings':
        pat = sys.argv[3] if len(sys.argv) > 3 else ''
        b, s = pe.us
        p = 1
        while p < s:
            l = pe.d[b + p]
            if l & 0x80 == 0: hl = 1
            elif l & 0xC0 == 0x80: hl = 2
            else: hl = 4
            try:
                st = pe.US(p)
                if pat.lower() in st.lower() and st: print(p, repr(st))
            except Exception: pass
            ll = l if hl == 1 else (((l & 0x3f) << 8) | pe.d[b + p + 1] if hl == 2 else 0)
            if hl == 4: break
            p += hl + ll


# ---- signature decoding ----
def _cu(b, p):
    x = b[p]
    if x & 0x80 == 0: return x, p + 1
    if x & 0xC0 == 0x80: return ((x & 0x3f) << 8) | b[p + 1], p + 2
    return ((x & 0x1f) << 24) | (b[p + 1] << 16) | (b[p + 2] << 8) | b[p + 3], p + 4

PRIM = {1: 'void', 2: 'bool', 3: 'char', 4: 'sbyte', 5: 'byte', 6: 'short', 7: 'ushort', 8: 'int', 9: 'uint', 10: 'long', 11: 'ulong', 12: 'float', 13: 'double', 14: 'string', 0x16: 'TypedRef', 0x18: 'IntPtr', 0x19: 'UIntPtr', 0x1c: 'object'}

def dtype(pe, b, p):
    t = b[p]; p += 1
    if t in PRIM: return PRIM[t], p
    if t in (0x11, 0x12):
        v, p = _cu(b, p)
        return pe.tdr(v).split('.')[-1] if False else pe.tdr(v), p
    if t == 0x0f:
        s, p = dtype(pe, b, p); return s + '*', p
    if t == 0x10:
        s, p = dtype(pe, b, p); return 'ref ' + s, p
    if t == 0x1d:
        s, p = dtype(pe, b, p); return s + '[]', p
    if t == 0x14:
        s, p = dtype(pe, b, p)
        r, p = _cu(b, p); n, p = _cu(b, p)
        for _ in range(n): _, p = _cu(b, p)
        n, p = _cu(b, p)
        for _ in range(n): _, p = _cu(b, p)
        return s + '[' + ','*(r-1) + ']', p
    if t == 0x15:
        s, p = dtype(pe, b, p)
        n, p = _cu(b, p); args = []
        for _ in range(n):
            a, p = dtype(pe, b, p); args.append(a)
        return s + '<' + ','.join(args) + '>', p
    if t == 0x13:
        n, p = _cu(b, p); return 'T%d' % n, p
    if t == 0x1e:
        n, p = _cu(b, p); return 'M%d' % n, p
    if t in (0x1f, 0x20):
        v, p = _cu(b, p); s, p = dtype(pe, b, p); return s, p
    if t == 0x45: return dtype(pe, b, p)
    return '?%x' % t, p

def msig(pe, mi):
    r = pe.tables[6][mi]
    b = pe.blobbytes(r[4]); p = 0
    cc = b[p]; p += 1
    if cc & 0x10: _, p = _cu(b, p)
    n, p = _cu(b, p)
    ret, p = dtype(pe, b, p)
    ps = []
    for _ in range(n):
        s, p = dtype(pe, b, p); ps.append(s)
    return ret, ps, True

def fsig(pe, fi):
    r = pe.tables[4][fi]
    b = pe.blobbytes(r[2])
    s, _ = dtype(pe, b, 1)
    return s

def sigs(pe, pat=''):
    for ti, r in enumerate(pe.tables[2]):
        tn = pe.typename(ti + 1)
        if pat.lower() not in tn.lower(): continue
        print('TYPE', tn, '| extends', pe.tdr(r[3]), '| flags %x' % r[0])
        for f in pe.fields_of(ti):
            fr = pe.tables[4][f]
            print('   F %s %s  [fl=%x]' % (fsig(pe, f), pe.S(fr[1]), fr[0]))
        for m in pe.methods_of(ti):
            mr = pe.tables[6][m]
            try:
                ret, ps, inst = msig(pe, m)
            except Exception as e:
                ret, ps, inst = '?', ['?'], True
            print('   M %s%s %s(%s)  [fl=%x]' % ('static ' if mr[2] & 0x10 else '', ret, pe.S(mr[3]), ', '.join(ps), mr[2]))

if __name__ == '__main__' and sys.argv[2] == 'sigs':
    sigs(PE(sys.argv[1]), sys.argv[3] if len(sys.argv) > 3 else '')
