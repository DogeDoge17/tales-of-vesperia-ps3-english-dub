// Tales of Vesperia PS3 (BLJS10053) - doblaje al inglés. Misma lógica que patch.py.
using System; using System.Collections.Generic; using System.IO; using System.IO.Compression; using System.Security.Cryptography; using System.Text;

namespace VesperiaDub;

class Fallo : Exception { public Fallo(string m) : base(m) { } }

// LZMA1 sin cabecera ni marca de fin, con diccionario = salida (bloques de 64 KB)
class Lzma {
    byte[] e; int p, fin; uint rango, cod;
    uint Bit(ushort[] t, int i) {
        uint q = (rango >> 11) * t[i], r;
        if (cod < q) { rango = q; t[i] += (ushort)((2048 - t[i]) >> 5); r = 0; } else { rango -= q; cod -= q; t[i] -= (ushort)(t[i] >> 5); r = 1; }
        if (rango < 1 << 24) { rango <<= 8; cod = cod << 8 | Leer(); } return r;
    }
    byte Leer() { if (p >= fin) { p++; return 0; } return e[p++]; }
    int Arbol(ushort[] t, int b, int n) { int m = 1; for (int i = 0; i < n; i++) m = m << 1 | (int)Bit(t, b + m); return m - (1 << n); }
    int Inverso(ushort[] t, int b, int n) { int m = 1, s = 0; for (int i = 0; i < n; i++) { int x = (int)Bit(t, b + m); m = m << 1 | x; s |= x << i; } return s; }
    static ushort[] T(int n) { var t = new ushort[n]; for (int i = 0; i < n; i++) t[i] = 1024; return t; }
    class Largo { public ushort[] c = T(2), b = T(16 * 8), m = T(16 * 8), a = T(256); }
    int LeerLargo(Largo l, int ps) { if (Bit(l.c, 0) == 0) return Arbol(l.b, ps * 8, 3); if (Bit(l.c, 1) == 0) return 8 + Arbol(l.m, ps * 8, 3); return 16 + Arbol(l.a, 0, 8); }
    public static byte[] Abrir(byte[] ent, int pos, int tam, int props, int sal) { return new Lzma().Hacer(ent, pos, tam, props, sal); }
    byte[] Hacer(byte[] ent, int pos, int tam, int props, int sal) {
        e = ent; p = pos + 1; fin = pos + tam; rango = 0xFFFFFFFF; cod = 0; for (int i = 0; i < 4; i++) cod = cod << 8 | Leer();
        int lc = props % 9, lp = props / 9 % 5, pb = props / 45, est = 0, r0 = 0, r1 = 0, r2 = 0, r3 = 0, o = 0; var d = new byte[sal];
        ushort[] lit = T(0x300 << (lc + lp)), esM = T(192), rep = T(12), g0 = T(12), g1 = T(12), g2 = T(12), r0l = T(192), ran = T(256), esp = T(128), ali = T(16); Largo L = new Largo(), R = new Largo();
        while (o < sal) {
            int ps = o & ((1 << pb) - 1);
            if (Bit(esM, est * 16 + ps) == 0) {
                int prev = o > 0 ? d[o - 1] : 0, b = 0x300 * (((o & ((1 << lp) - 1)) << lc) + (prev >> (8 - lc))), s = 1;
                if (est >= 7) { int m = d[o - r0 - 1]; do { int mb = m >> 7 & 1; m <<= 1; int x = (int)Bit(lit, b + (1 + mb << 8) + s); s = s << 1 | x; if (x != mb) break; } while (s < 256); }
                while (s < 256) s = s << 1 | (int)Bit(lit, b + s);
                d[o++] = (byte)s; est = est < 4 ? 0 : est < 10 ? est - 3 : est - 6; continue;
            }
            int len;
            if (Bit(rep, est) == 0) {
                r3 = r2; r2 = r1; r1 = r0; len = LeerLargo(L, ps); est = est < 7 ? 7 : 10; int q = Arbol(ran, Math.Min(len, 3) * 64, 6); r0 = q;
                if (q >= 4) {
                    int n = (q >> 1) - 1; r0 = (2 | q & 1) << n;
                    if (q < 14) r0 += Inverso(esp, r0 - q, n);
                    else { int v = 0; for (int i = 0; i < n - 4; i++) { rango >>= 1; v <<= 1; if (cod >= rango) { cod -= rango; v |= 1; } if (rango < 1 << 24) { rango <<= 8; cod = cod << 8 | Leer(); } } r0 += (v << 4) + Inverso(ali, 0, 4); }
                }
            } else {
                if (Bit(g0, est) == 0) { if (Bit(r0l, est * 16 + ps) == 0) { if (r0 >= o || r0 < 0) throw new Fallo("damaged skit"); est = est < 7 ? 9 : 11; d[o] = d[o - r0 - 1]; o++; continue; } }
                else { int x; if (Bit(g1, est) == 0) x = r1; else { if (Bit(g2, est) == 0) x = r2; else { x = r3; r3 = r2; } r2 = r1; } r1 = r0; r0 = x; }
                len = LeerLargo(R, ps); est = est < 7 ? 8 : 11;
            }
            len += 2; if (r0 >= o || r0 < 0 || o + len > sal) throw new Fallo("damaged skit");
            for (int i = 0; i < len; i++, o++) d[o] = d[o - r0 - 1];
        }
        if (p > fin) throw new Fallo("damaged skit"); return d;
    }
}

static class B {
    public static uint BE(byte[] d, int p) { return (uint)(d[p] << 24 | d[p + 1] << 16 | d[p + 2] << 8 | d[p + 3]); }
    public static void BE(byte[] d, int p, long v) { d[p] = (byte)(v >> 24); d[p + 1] = (byte)(v >> 16); d[p + 2] = (byte)(v >> 8); d[p + 3] = (byte)v; }
    public static void LE(byte[] d, int p, int v) { d[p] = (byte)v; d[p + 1] = (byte)(v >> 8); d[p + 2] = (byte)(v >> 16); d[p + 3] = (byte)(v >> 24); }
    public static bool Igual(byte[] a, byte[] b) { if (a.Length != b.Length) return false; for (int i = 0; i < a.Length; i++) if (a[i] != b[i]) return false; return true; }
    public static long Sube(long n, int a) { return (n + a - 1) / a * a; }
    public static byte[] Leer(Stream f, long n) { var b = new byte[n]; int k = 0; while (k < n) { int r = f.Read(b, k, (int)n - k); if (r <= 0) throw new Fallo("incomplete file"); k += r; } return b; }
}

class Tlzc {
    public const int BL = 0x10000; public byte[] r; public int n, nb; public int[] tam, pos;
    public Tlzc(byte[] d) {
        if (d.Length < 0x20 || d[0] != 'T' || d[1] != 'L' || d[2] != 'Z' || d[3] != 'C' || d[5] != 4) throw new Fallo("unknown skit format");
        r = d; n = BitConverter.ToInt32(d, 12); nb = (n + BL - 1) / BL; tam = new int[nb]; pos = new int[nb]; int p = 0x1D + 2 * nb;
        for (int i = 0; i < nb; i++) { tam[i] = BitConverter.ToUInt16(d, 0x1D + 2 * i); pos[i] = p; p += tam[i] == 0 ? Largo(i) : tam[i]; }
    }
    public int Largo(int i) { return Math.Min(BL, n - i * BL); }
    public byte[] Crudo(int i) { var o = new byte[tam[i] == 0 ? Largo(i) : tam[i]]; Buffer.BlockCopy(r, pos[i], o, 0, o.Length); return o; }
    public byte[] Bloque(int i) { return tam[i] == 0 ? Crudo(i) : Lzma.Abrir(r, pos[i], tam[i], r[0x18], Largo(i)); }
    public byte[] Leer(long a, long z) {
        z = Math.Min(z, n); var o = new byte[Math.Max(0, z - a)];
        for (long k = a / BL; k * BL < z; k++) { var b = Bloque((int)k); long x = Math.Max(a, k * BL), y = Math.Min(z, k * BL + b.Length); Buffer.BlockCopy(b, (int)(x - k * BL), o, (int)(x - a), (int)(y - x)); }
        return o;
    }
}

class Skit {
    public string nombre; public byte[] jp, en, cabeza, cab; public int voz, anim, subs, fin; public Dictionary<int, KeyValuePair<int, byte[]>> bloques = new Dictionary<int, KeyValuePair<int, byte[]>>();
    static byte[] Trozo(byte[] b, int p, int l) { var o = new byte[l]; Buffer.BlockCopy(b, p, o, 0, l); return o; }
    public Skit(byte[] b, int p) {
        nombre = Encoding.ASCII.GetString(b, p, 16).TrimEnd('\0'); jp = Trozo(b, p + 16, 16); en = Trozo(b, p + 32, 16); voz = BitConverter.ToInt32(b, p + 48); anim = BitConverter.ToInt32(b, p + 52); int nc = BitConverter.ToInt32(b, p + 56), nb = BitConverter.ToInt32(b, p + 60); subs = BitConverter.ToInt32(b, p + 64); p += 68;
        cabeza = Trozo(b, p, Tlzc.BL); p += Tlzc.BL; cab = Trozo(b, p, nc); p += nc;
        for (; nb > 0; nb--) { int l = BitConverter.ToInt32(b, p + 8); bloques[BitConverter.ToInt32(b, p)] = new KeyValuePair<int, byte[]>(BitConverter.ToInt32(b, p + 4), Trozo(b, p + 12, l)); p += 12 + l; } fin = p;
    }
}

// cabecera de un skit: animación, tabla, texturas, subtítulos, voz, fin
class Partes {
    public byte[] c; public long[] a = new long[6], h = new long[6], s = new long[6];
    public Partes(Tlzc t) {
        c = t.Leer(0, 0x80); if (c.Length < 0x80 || c[0] != 'F' || c[1] != 'P' || c[2] != 'S' || c[3] != '4' || B.BE(c, 4) != 6 || B.BE(c, 8) != 0x1C || B.BE(c, 12) != 0x80 || c[0x10] != 0 || c[0x11] != 0x10) throw new Fallo("unknown skit format");
        for (int i = 0; i < 6; i++) { a[i] = B.BE(c, 0x1C + 16 * i); h[i] = B.BE(c, 0x20 + 16 * i); s[i] = B.BE(c, 0x24 + 16 * i); if (i > 0 && a[i - 1] + h[i - 1] != a[i]) throw new Fallo("unknown skit format"); }
    }
    public bool Doblado(Tlzc t, Skit k) {
        byte[] m; using (var x = MD5.Create()) m = x.ComputeHash(t.Leer(a[0], a[0] + s[0]));
        if (!B.Igual(m, k.jp) && !B.Igual(m, k.en)) throw new Fallo("chat.svo has a different modification in " + k.nombre + ".\nNothing was changed.");
        return B.Igual(m, k.en) && B.Igual(t.Leer(a[4], a[4] + Math.Min(k.cab.Length, s[4])), k.cab);
    }
}

class Indice {
    public byte[] pre; public int hs, es, n; public string[] nom; public long[] a, s;
    public Indice(Stream f) {
        var c = B.Leer(f, 0x1C); if (c[0] != 'F' || c[1] != 'P' || c[2] != 'S' || c[3] != '4') throw new Fallo("chat.svo is not valid");
        n = (int)B.BE(c, 4) - 1; hs = (int)B.BE(c, 8); es = c[0x10] << 8 | c[0x11]; f.Position = 0; pre = B.Leer(f, B.BE(c, 12)); nom = new string[n]; a = new long[n]; s = new long[n];
        for (int i = 0; i < n; i++) { int p = hs + i * es; a[i] = B.BE(pre, p); s[i] = B.BE(pre, p + 8); nom[i] = Encoding.ASCII.GetString(pre, p + 12, 32).Split('\0')[0]; }
    }
}

class Parche {
    const string RESP = "_DUB_BACKUP", RESP10 = "_RESPALDO_DOBLAJE", VOCHT = "stream/VOCHT.nub"; const long NUEVO = -1; readonly Action<string> di; readonly Action<int> av; long hecho, total;
    public Parche(Action<string> d, Action<int> a) { di = d; av = a; }
    void Avance(long n) { hecho += n; if (total > 0) av((int)Math.Min(1000, hecho * 1000 / total)); }
    static string Hex(byte[] h) { return BitConverter.ToString(h).Replace("-", "").ToLowerInvariant(); }
    static string Ruta(string c, string n) { return Path.Combine(c, n); }
    string Md5(string p) { using (var m = MD5.Create()) using (var f = File.OpenRead(p)) { var b = new byte[1 << 20]; int k; while ((k = f.Read(b, 0, b.Length)) > 0) { m.TransformBlock(b, 0, k, null, 0); Avance(k); } m.TransformFinalBlock(b, 0, 0); return Hex(m.Hash); } }
    static string Buscar(string c) {
        c = Path.GetFullPath(c.Trim().Trim('"'));
        foreach (var r in new[] { "", "USRDIR", "PS3_GAME/USRDIR" }) { var p = Path.GetFullPath(Path.TrimEndingDirectorySeparator(Path.Combine(c, r))); if (File.Exists(Path.Combine(p, "chat.svo")) || File.Exists(Path.Combine(p, "map.svo"))) return p; }
        throw new Fallo("The game was not found in that folder. Choose the one that contains PS3_GAME.");
    }
    static string Raiz(string u) { var p = Path.GetDirectoryName(u); return Path.GetFileName(p).ToUpperInvariant() == "PS3_GAME" ? Path.GetDirectoryName(p) : p; }
    static string Respaldo(string u) { var v = Path.Combine(Raiz(u), RESP10); return Directory.Exists(v) ? v : Path.Combine(Raiz(u), RESP); }      // RESP10: nombre de la v1.0
    static ZipArchive Abrir() { string dat = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "dub_patch.dat"); if (!File.Exists(dat)) throw new Fallo("dub_patch.dat is missing. It must be next to the patcher.\nExtract the whole zip before opening it."); return ZipFile.OpenRead(dat); }
    static byte[] Entrada(ZipArchive z, string n) { var e = z.GetEntry(n); if (e == null) throw new Fallo("dub_patch.dat is damaged"); using (var s = e.Open()) return B.Leer(s, e.Length); }
    static List<string[]> Lista(ZipArchive z) { var L = new List<string[]>(); foreach (var l in Encoding.UTF8.GetString(Entrada(z, "lista.txt")).Split('\n')) if (l.Trim() != "") L.Add(l.Trim().Split(' ')); return L; }
    void Delta(ZipArchive z, string n, string viejo, string nuevo, string suma) {
        var ops = Entrada(z, n + ".ops"); var b = new byte[1 << 20];
        using (var m = MD5.Create()) using (var dat = z.GetEntry(n + ".dat").Open()) using (var a = new FileStream(viejo, FileMode.Open, FileAccess.Read, FileShare.Read, 1 << 16)) using (var o = new FileStream(nuevo, FileMode.Create, FileAccess.Write, FileShare.None, 1 << 20)) {
            int c = BitConverter.ToInt32(ops, 0);
            for (int k = 0; k < c; k++) {
                long org = BitConverter.ToInt64(ops, 4 + 16 * k), l = BitConverter.ToInt64(ops, 12 + 16 * k); Stream f = dat; if (org != NUEVO) { f = a; if (a.Position != org) a.Seek(org, SeekOrigin.Begin); }
                while (l > 0) { int r = f.Read(b, 0, (int)Math.Min(l, b.Length)); if (r <= 0) throw new Fallo(n + ": data is missing"); m.TransformBlock(b, 0, r, null, 0); o.Write(b, 0, r); l -= r; Avance(r); }
            }
            m.TransformFinalBlock(b, 0, 0); if (Hex(m.Hash) != suma) throw new Fallo(n + " is not the original game file.\nNothing was changed.");
        }
    }
    static byte[] Cambiar(byte[] r, Skit k, byte[] voz) {
        var t = new Tlzc(r); var q = new Partes(t); if (q.Doblado(t, k)) return r;
        int BL = Tlzc.BL, k0 = k.subs / BL; long h0 = B.Sube(k.anim, 0x80), dif = h0 - q.h[0], ini = (long)k0 * BL, ls = k.cab.Length + voz.Length, h4 = B.Sube(ls, 0x80); if (q.a[3] + dif != k.subs) throw new Fallo("skit " + k.nombre + " is not from this game");
        B.BE(q.c, 0x20, h0); B.BE(q.c, 0x24, k.anim); for (int i = 1; i < 5; i++) B.BE(q.c, 0x1C + 16 * i, q.a[i] + dif); B.BE(q.c, 0x60, h4); B.BE(q.c, 0x64, ls); B.BE(q.c, 0x6C, q.a[4] + dif + h4); B.BE(q.c, 0x70, 0); B.BE(q.c, 0x74, 0);
        byte[] antes = t.Leer(ini - dif, q.a[4]), zona = new byte[antes.Length + h4]; Buffer.BlockCopy(antes, 0, zona, 0, antes.Length); Buffer.BlockCopy(k.cab, 0, zona, antes.Length, k.cab.Length); Buffer.BlockCopy(voz, 0, zona, antes.Length + k.cab.Length, voz.Length);
        int n2 = (int)ini + zona.Length, nb = (n2 + BL - 1) / BL, tot = 5 + 2 * nb; var tam = new int[nb]; var cu = new List<byte[]>();
        for (int i = 0; i < nb; i++) {
            byte[] b; KeyValuePair<int, byte[]> x;
            if (i == 0) { b = (byte[])k.cabeza.Clone(); Buffer.BlockCopy(q.c, 0, b, 0, 0x80); }
            else if (k.bloques.TryGetValue(i, out x)) { tam[i] = x.Key; b = x.Value; }
            else if (i < k0) { tam[i] = t.tam[i]; b = t.Crudo(i); }
            else { int y = (i - k0) * BL; b = new byte[Math.Min(BL, zona.Length - y)]; Buffer.BlockCopy(zona, y, b, 0, b.Length); }
            cu.Add(b); tot += b.Length;
        }
        var o = new byte[0x18 + tot]; Buffer.BlockCopy(r, 0, o, 0, 0x1D); B.LE(o, 8, o.Length); B.LE(o, 12, n2); int p = 0x1D; foreach (int s in tam) { o[p++] = (byte)s; o[p++] = (byte)(s >> 8); } foreach (var b in cu) { Buffer.BlockCopy(b, 0, o, p, b.Length); p += b.Length; }
        var t2 = new Tlzc(o); var q2 = new Partes(t2); if (!q2.Doblado(t2, k) || !B.Igual(t2.Leer(q2.a[3], q2.a[3] + q2.s[3]), t.Leer(q.a[3], q.a[3] + q.s[3]))) throw new Fallo("skit " + k.nombre + " failed its check"); return o;
    }
    static Dictionary<string, Skit> LeerSkits(ZipArchive z) { var b = Entrada(z, "skits.bin"); var o = new Dictionary<string, Skit>(); int p = 4; for (int k = BitConverter.ToInt32(b, 0); k > 0; k--) { var s = new Skit(b, p); o[s.nombre] = s; p = s.fin; } return o; }
    static int Doblados(string p, Dictionary<string, Skit> S) {
        int r = 0; using (var f = File.OpenRead(p)) {
            var x = new Indice(f); int c = 0; foreach (var n in x.nom) if (S.ContainsKey(n)) c++; if (c != S.Count) throw new Fallo("chat.svo does not contain all the skits: it is not from this game");
            for (int i = 0; i < x.n; i++) if (S.ContainsKey(x.nom[i])) { f.Position = x.a[i]; var t = new Tlzc(B.Leer(f, x.s[i])); if (new Partes(t).Doblado(t, S[x.nom[i]])) r++; }
        } return r;
    }
    void Skits(string viejo, string nuevo, Dictionary<string, Skit> S, string vocht) {
        using (var f = File.OpenRead(viejo)) using (var v = File.OpenRead(vocht)) using (var o = new FileStream(nuevo, FileMode.Create, FileAccess.Write, FileShare.None, 1 << 20)) {
            var c = B.Leer(v, 0x20); long so = B.BE(c, 0x10); int tb = (int)B.BE(c, 0x18); v.Position = 0; c = B.Leer(v, so);
            var x = new Indice(f); o.Write(x.pre, 0, x.pre.Length); long p = x.pre.Length;
            for (int i = 0; i < x.n; i++) {
                f.Position = x.a[i]; var d = B.Leer(f, x.s[i]); Avance(d.Length); Skit k;
                if (S.TryGetValue(x.nom[i], out k)) { int en = (int)B.BE(c, tb + 4 * k.voz); v.Position = so + B.BE(c, en + 0x18); d = Cambiar(d, k, B.Leer(v, B.BE(c, en + 0x14))); }
                long h = B.Sube(d.Length, 0x800); int e = x.hs + i * x.es; B.BE(x.pre, e, p); B.BE(x.pre, e + 4, h); B.BE(x.pre, e + 8, d.Length); o.Write(d, 0, d.Length); o.Write(new byte[h - d.Length], 0, (int)(h - d.Length)); p += h;
            }
            B.BE(x.pre, x.hs + x.n * x.es, p); o.Position = 0; o.Write(x.pre, 0, x.pre.Length);
        }
    }
    static void Guardar(string u, string resp, string n) {
        var d = Ruta(resp, n); Directory.CreateDirectory(Path.GetDirectoryName(d)); if (File.Exists(d)) { int k = 1; while (File.Exists(d + ".old" + k)) k++; File.Move(d, d + ".old" + k); } File.Move(Ruta(u, n), d);
    }
    public void Instalar(string carpeta) {
        string u = Buscar(carpeta), resp = Respaldo(u), sfo = Path.Combine(Path.GetDirectoryName(u), "PARAM.SFO");
        if (File.Exists(sfo) && !Encoding.ASCII.GetString(File.ReadAllBytes(sfo)).Contains("BLJS10053")) throw new Fallo("This game is not BLJS10053 (Tales of Vesperia for PS3).");
        using (var z = Abrir()) {
            var L = Lista(z); var S = LeerSkits(z); var hacer = new List<string[]>(); di("Checking the game files..."); hecho = 0; total = 0;
            foreach (var x in L) { var p = Ruta(u, x[1]); if (!File.Exists(p) && File.Exists(Ruta(resp, x[1]))) File.Move(Ruta(resp, x[1]), p); if (!File.Exists(p)) throw new Fallo("Missing file: " + x[1]); if (x[0] != "skits" && new FileInfo(p).Length == long.Parse(x[4])) total += new FileInfo(p).Length; }
            foreach (var x in L) {
                string n = x[1], p = Ruta(u, n); bool listo;
                if (x[0] == "skits") listo = Doblados(p, S) == S.Count;
                else { long t = new FileInfo(p).Length; listo = t == long.Parse(x[4]) && Md5(p) == x[5]; if (!listo && t != long.Parse(x[2])) throw new Fallo(n + " is not the original game file.\nNothing was changed."); }
                di("  " + n.PadRight(18) + " " + (listo ? "already dubbed" : "ready to patch")); if (!listo) hacer.Add(x);
            }
            if (hacer.Count == 0) { av(1000); di("The dub is already installed. Nothing to do."); return; }
            long falta = 50L << 20; total = 0; hecho = 0; foreach (var x in hacer) { long t = x[0] != "skits" ? long.Parse(x[4]) : new FileInfo(Ruta(u, x[1])).Length; total += t; falta += t + (x[0] == "skits" ? 100L << 20 : 0); }
            long libre = long.MaxValue; try { libre = new DriveInfo(u).AvailableFreeSpace; } catch (ArgumentException) { }
            if (libre < falta) throw new Fallo(string.Format("Not enough disk space: {0:F1} GB needed, {1:F1} GB free.", falta / 1e9, libre / 1e9));
            string vo = Ruta(u, VOCHT);
            try {
                foreach (var x in hacer) {      // primero se crean y comprueban todos; solo después se cambian
                    string n = x[1], p = Ruta(u, n), t = p + ".new"; di("Creating " + n + "...");
                    if (x[0] == "delta") { Delta(z, n, p, t, x[5]); if (n == VOCHT) vo = t; } else Skits(p, t, S, vo);
                }
                Directory.CreateDirectory(resp); foreach (var x in hacer) if (x[0] == "skits") File.WriteAllText(Path.Combine(resp, "chat.md5"), Md5(Ruta(u, x[1]) + ".new"));
                foreach (var x in hacer) { Guardar(u, resp, x[1]); File.Move(Ruta(u, x[1]) + ".new", Ruta(u, x[1])); }
            } finally { foreach (var x in hacer) { var t = Ruta(u, x[1]) + ".new"; if (File.Exists(t)) File.Delete(t); } }
        }
        av(1000); di("Done: the game now has the English dub.\nThe previous files are in " + resp);
    }
    public void Restaurar(string carpeta) {
        string u = Buscar(carpeta), resp = Respaldo(u), chat = Ruta(u, "chat.svo"), nota = Path.Combine(resp, "chat.md5"); var N = new List<string>(); total = 0;
        using (var z = Abrir()) {
            foreach (var x in Lista(z)) if (File.Exists(Ruta(resp, x[1]))) N.Add(x[1]); if (N.Count == 0) throw new Fallo("There is no backup to restore for this game.");
            if (N.Contains("chat.svo") && File.Exists(chat) && File.Exists(nota) && File.ReadAllText(nota).Trim() != Md5(chat)) {      // otro parche cambió chat.svo después
                if (Doblados(chat, LeerSkits(z)) > 0) throw new Fallo("Another patch changed the skits after the dub was installed (for example, the Spanish one).\nRemove that patch first, then remove the dub, then reinstall the other patch.\nNothing was changed.");
                N.Remove("chat.svo"); File.Delete(Ruta(resp, "chat.svo")); di("  chat.svo no longer has the dub: left as it is");
            }
        }
        foreach (var n in N) { var p = Ruta(u, n); if (File.Exists(p)) File.Delete(p); File.Move(Ruta(resp, n), p); di("  restored " + n); }
        if (File.Exists(nota)) File.Delete(nota); foreach (var d in new[] { "stream", "movie", "" }) { var p = Path.Combine(resp, d); if (Directory.Exists(p) && Directory.GetFileSystemEntries(p).Length == 0) Directory.Delete(p); }
        av(1000); di("Done: the game is back to how it was before the dub.");
    }
}
