// Tales of Vesperia PS3 (BLJS10053) - doblaje al inglés con las voces de la Definitive Edition.
using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Security.Cryptography; using System.Text; using System.Threading; using System.Threading.Tasks;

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
    public static string Md5(byte[] d) { return Convert.ToHexStringLower(MD5.HashData(d)); }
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

// Tiempos de un skit (data/skits.csv): qué fotograma japonés corresponde a cuál inglés.
class Skit {
    public string nombre, jp, en; public int voz, awb, muestras; readonly (int j, int e)[] a;
    public Skit(string l) { var c = l.Trim().Split(','); nombre = c[0] + "J.DAT"; voz = int.Parse(c[1]); awb = int.Parse(c[2]); muestras = int.Parse(c[3]); jp = c[4]; en = c[5]; a = Array.ConvertAll(c[6].Split(' '), x => (int.Parse(x.Split(':')[0]), int.Parse(x.Split(':')[1]))); }
    public static readonly List<Skit> Todos = new List<string>(Datos.Lineas("skits.csv")).ConvertAll(l => new Skit(l));
    double Mapa(int f) { var z = a[^1]; if (f >= z.j) return z.e + (f - z.j); int k = Array.FindLastIndex(a, x => x.j <= f); var (j0, e0) = a[k]; var (j1, e1) = a[k + 1]; return e0 + (double)((f - j0) * (e1 - e0)) / (j1 - j0); }

    /// <summary>Alarga o acorta las pausas de la animación; las transiciones conservan su velocidad.</summary>
    public byte[] Retimar(byte[] swg) {
        int ct = (int)B.BE(swg, 0x7C), cn = (int)B.BE(swg, 0x80), NJ = a[^1].j; var R = new List<int>(); for (int i = 0; i < cn; i++) if (B.BE(swg, ct + 8 * i) == 5) R.Add((int)B.BE(swg, ct + 8 * i + 4)); R.Sort();
        foreach (int r in R) {
            int et = (int)B.BE(swg, r + 4), ne = (int)B.BE(swg, r + 8), fo = (int)B.BE(swg, r + 12), nf = (int)B.BE(swg, r + 16); bool raiz = r == R[^1]; if (!(raiz || ne > 0 || nf == NJ || nf >= 0.9 * NJ && nf > 60)) continue;
            var ini = new List<int>(); ulong V(int f) { return (ulong)B.BE(swg, fo + 8 * f) << 32 | B.BE(swg, fo + 8 * f + 4); } for (int f = 0; f < nf; f++) if (f == 0 || V(f) != V(f - 1)) ini.Add(f);
            var des = new int[ini.Count]; int pos = 0; for (int i = 0; i < des.Length; i++) { des[i] = i == 0 ? 0 : ini[i] - ini[i - 1] == 1 ? pos : Math.Max(pos, (int)Math.Round(Mapa(ini[i]))); pos = des[i] + 1; }
            int n = Math.Max(raiz ? a[^1].e : Math.Max(1, (int)Math.Round(Mapa(nf))), pos); var nue = new ulong[n]; for (int i = 0; i < des.Length; i++) Array.Fill(nue, V(ini[i]), des[i], (i + 1 < des.Length ? des[i + 1] : n) - des[i]);
            if (n > nf) { fo = (int)B.Sube(swg.Length, 0x10); Array.Resize(ref swg, fo + 8 * n); }      // no cabe: la tabla va al final
            for (int i = 0; i < n; i++) { B.BE(swg, fo + 8 * i, (long)(nue[i] >> 32)); B.BE(swg, fo + 8 * i + 4, (long)(nue[i] & 0xFFFFFFFF)); }
            B.BE(swg, r + 12, fo); B.BE(swg, r + 16, n); for (int i = 0; i < ne; i++) { int p = et + 8 * i + 4; B.BE(swg, p, Math.Min(n - 1, (int)Math.Round(Mapa((int)B.BE(swg, p))))); }
        }
        return swg;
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
        string m = B.Md5(t.Leer(a[0], a[0] + s[0])); if (m != k.jp && m != k.en) throw new Fallo("chat.svo has a different modification in " + k.nombre + ".\nNothing was changed.");
        if (m != k.en) return false; var v = t.Leer(a[4], a[4] + 0x1000); return B.BE(v, Voz(v) + 0xD8) == k.muestras;
    }
    /// <summary>Posición de la entrada de audio dentro del SE3.</summary>
    public static int Voz(byte[] se3) { int h = (int)B.BE(se3, 12), e = h + (int)B.BE(se3, h + (int)B.BE(se3, h + 0x18)); if (B.BE(se3, h + 12) != 1 || B.BE(se3, e) != 0x69733134 || B.BE(se3, e + 0xBC) != 0x424E5346) throw new Fallo("unknown skit format"); return e; }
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
    const string RESP = "_DUB_BACKUP", NOTA = "dub.md5", VOCHT = "stream/VOCHT.nub", AWB = "chat_swf/SkitSoundFiles.awb"; readonly Action<string> di; readonly Action<int> av; long hecho, total;
    // nombre, tamaño y md5 del original, tamaño y md5 del doblaje hecho con las herramientas anteriores
    static readonly List<string[]> LISTA = new List<string>(Datos.Lineas("files.txt")).ConvertAll(l => l.Trim().Split(' '));
    public Parche(Action<string> d, Action<int> a) { di = d; av = a; }
    void Avance(long n) { long h = Interlocked.Add(ref hecho, n); if (total > 0) av((int)Math.Min(1000, h * 1000 / total)); }
    string Md5(string p) { using (var m = MD5.Create()) using (var f = File.OpenRead(p)) { var b = new byte[1 << 20]; int k; while ((k = f.Read(b, 0, b.Length)) > 0) { m.TransformBlock(b, 0, k, null, 0); Avance(k); } m.TransformFinalBlock(b, 0, 0); return Convert.ToHexStringLower(m.Hash!); } }
    static string? Primera(string c, string[] sub, Func<string, bool> vale) { c = Path.GetFullPath(c.Trim().Trim('"')); foreach (var r in sub) { var p = Path.TrimEndingDirectorySeparator(Path.GetFullPath(Path.Combine(c, r))); if (vale(p)) return p; } return null; }
    static string Buscar(string c) { return Primera(c, new[] { "", "USRDIR", "PS3_GAME/USRDIR" }, p => File.Exists(Path.Combine(p, "chat.svo")) && Directory.Exists(Path.Combine(p, "stream"))) is { } u && !File.Exists(Path.Combine(u, AWB)) ? u : throw new Fallo("The PS3 game was not found in that folder. Choose the one that contains PS3_GAME."); }
    static string BuscarDe(string c) { return Primera(c, new[] { "", "Data64" }, p => File.Exists(Path.Combine(p, AWB))) ?? throw new Fallo("The Definitive Edition was not found. Choose its Data64 folder."); }
    static string Raiz(string u) { var p = Path.GetDirectoryName(u)!; return Path.GetFileName(p).ToUpperInvariant() == "PS3_GAME" ? Path.GetDirectoryName(p)! : p; }
    static Dictionary<string, string> Nota(string resp) { var o = new Dictionary<string, string>(); var p = Path.Combine(resp, NOTA); if (File.Exists(p)) foreach (var l in File.ReadAllLines(p)) if (l.Length > 34) o[l[34..]] = l[..32]; return o; }

    // ---- conversiones ----
    /// <summary>VOCHT.nub: las voces de los skits, de HCA a IS14.</summary>
    void Voces(string viejo, string nuevo, string awb) {
        var d = File.ReadAllBytes(viejo); int n = (int)B.BE(d, 12), so = (int)B.BE(d, 16), tb = (int)B.BE(d, 24); var S = Skit.Todos; var nue = new byte[n][]; var mu = new int[n]; long parte = d.Length / S.Count;
        using (var f = File.OpenHandle(awb)) {
            byte[] Lee(long p, int l) { var b = new byte[l]; int k = 0; while (k < l) { int r = RandomAccess.Read(f, b.AsSpan(k), p + k); if (r <= 0) throw new Fallo("SkitSoundFiles.awb is incomplete"); k += r; } return b; }
            var h = Lee(0, 16); int c = BitConverter.ToInt32(h, 8), al = BitConverter.ToUInt16(h, 12); if (h[0] != 'A' || h[1] != 'F' || h[2] != 'S' || h[3] != '2' || h[5] != 4 || c != 1104) throw new Fallo("SkitSoundFiles.awb is not the expected file. Verify the game files in Steam.");
            var t = Lee(16 + h[6] * c, 4 * (c + 1));
            Parallel.ForEach(S, k => {
                long a = B.Sube(BitConverter.ToUInt32(t, 4 * k.awb), al), z = BitConverter.ToUInt32(t, 4 * k.awb + 4); var pcm = ((VGAudio.Formats.CriHca.CriHcaFormat)new VGAudio.Containers.Hca.HcaReader().ReadFormat(Lee(a, (int)(z - a)))).ToPcm16();
                if (pcm.SampleCount != k.muestras || pcm.SampleRate != 48000) throw new Fallo("SkitSoundFiles.awb is not the expected file. Verify the game files in Steam."); mu[k.voz] = pcm.SampleCount; nue[k.voz] = Is14.Codificar(pcm.Channels[0].AsSpan(0, pcm.SampleCount).ToArray()); Avance(parte);
            });
        }
        using var o = new FileStream(nuevo, FileMode.Create, FileAccess.Write); o.Position = so; int pos = 0;
        for (int i = 0; i < n; i++) { int e = (int)B.BE(d, tb + 4 * i), a = so + (int)B.BE(d, e + 0x18); var v = nue[i] ?? d.AsSpan(a, (int)B.BE(d, e + 0x14)).ToArray(); if (nue[i] != null) Nub.Entrada(d, e, pos, v.Length, mu[i]); else B.BE(d, e + 0x18, pos); o.Write(v); pos += v.Length; }
        B.BE(d, 0x14, pos); o.Position = 0; o.Write(d, 0, so);
    }
    /// <summary>Skit con la voz y los tiempos ingleses; lo demás, incluidos los subtítulos, queda igual.</summary>
    static byte[] Cambiar(byte[] r, Skit k, byte[] voz) {
        var t = new Tlzc(r); var q = new Partes(t); if (q.Doblado(t, k)) return r; const int BL = Tlzc.BL;
        var v = t.Leer(0, t.n); byte[] Sub(int i) { return v.AsSpan((int)q.a[i], (int)q.s[i]).ToArray(); }
        var sw = k.Retimar(Sub(0)); if (B.Md5(sw) != k.en) throw new Fallo("skit " + k.nombre + " failed its check");
        var se = Sub(4); int e = Partes.Voz(se), hn = (int)B.BE(se, 12), cab = hn + (int)B.BE(se, hn + 0x10); Nub.Entrada(se, e, 0, voz.Length, k.muestras); B.BE(se, hn + 0x14, voz.Length); Array.Resize(ref se, cab + voz.Length); voz.CopyTo(se, cab);
        var P = new[] { sw, Sub(1), Sub(2), Sub(3), se }; long n = 0x80; foreach (var x in P) n += B.Sube(x.Length, 0x80); var d = new byte[n]; Buffer.BlockCopy(q.c, 0, d, 0, 0x80); int pos = 0x80, ps = 0;
        for (int i = 0; i < 5; i++) { int h = (int)B.Sube(P[i].Length, 0x80); B.BE(d, 0x1C + 16 * i, pos); B.BE(d, 0x20 + 16 * i, h); B.BE(d, 0x24 + 16 * i, P[i].Length); P[i].CopyTo(d, pos); if (i == 4) ps = pos + cab; pos += h; } B.BE(d, 0x6C, pos); B.BE(d, 0x70, 0); B.BE(d, 0x74, 0);
        int nb = (d.Length + BL - 1) / BL; var tam = new int[nb]; var cu = new byte[nb][]; var lz = new SevenZip.Compression.LZMA.Encoder();
        lz.SetCoderProperties(new[] { SevenZip.CoderPropID.DictionarySize, SevenZip.CoderPropID.LitContextBits, SevenZip.CoderPropID.LitPosBits, SevenZip.CoderPropID.PosStateBits, SevenZip.CoderPropID.NumFastBytes, SevenZip.CoderPropID.EndMarker }, new object[] { BL, r[0x18] % 9, r[0x18] / 9 % 5, r[0x18] / 45, 64, false });
        for (int i = 0; i < nb; i++) {
            var b = d.AsSpan(i * BL, Math.Min(BL, d.Length - i * BL)).ToArray();
            if (i < t.nb && b.AsSpan().SequenceEqual(v.AsSpan(i * BL, t.Largo(i)))) { cu[i] = t.Crudo(i); tam[i] = t.tam[i]; continue; }      // sin cambios: el bloque comprimido del original
            var m = new MemoryStream(); lz.Code(new MemoryStream(b), m, b.Length, -1, null); var c = m.ToArray(); bool cabe = c.Length < b.Length; cu[i] = cabe ? c : b; tam[i] = cabe ? c.Length : 0;
            if (cabe && !B.Igual(Lzma.Abrir(c, 0, c.Length, r[0x18], b.Length), b)) throw new Fallo("skit " + k.nombre + " failed its check");
        }
        var s = new MemoryStream(); s.Write(r, 0, 0x1D); foreach (int x in tam) s.Write(BitConverter.GetBytes((ushort)x)); foreach (var b in cu) s.Write(b); var o = s.ToArray(); B.LE(o, 8, o.Length); B.LE(o, 12, d.Length); return o;
    }
    static int Doblados(string p) {
        int r = 0; using (var f = File.OpenRead(p)) {
            var x = new Indice(f); foreach (var k in Skit.Todos) { int i = Array.IndexOf(x.nom, k.nombre); if (i < 0) throw new Fallo("chat.svo does not contain all the skits: it is not from this game"); f.Position = x.a[i]; var t = new Tlzc(B.Leer(f, x.s[i])); if (new Partes(t).Doblado(t, k)) r++; }
        } return r;
    }
    /// <summary>Rehace un .svo (FPS4) cambiando los archivos que diga la función.</summary>
    void Svo(string viejo, string nuevo, Func<string, byte[], byte[]> cambia) {
        using (var f = File.OpenRead(viejo)) using (var o = new FileStream(nuevo, FileMode.Create, FileAccess.Write, FileShare.None, 1 << 20)) {
            var x = new Indice(f); o.Write(x.pre, 0, x.pre.Length); long p = x.pre.Length; int G = 2 * Environment.ProcessorCount;
            for (int g = 0; g < x.n; g += G) {
                var D = new byte[Math.Min(G, x.n - g)][]; for (int i = 0; i < D.Length; i++) { f.Position = x.a[g + i]; D[i] = B.Leer(f, x.s[g + i]); } long l = 0; foreach (var d in D) l += d.Length;
                Parallel.For(0, D.Length, i => D[i] = cambia(x.nom[g + i], D[i]));
                for (int i = 0; i < D.Length; i++) { long h = B.Sube(D[i].Length, 0x800); int e = x.hs + (g + i) * x.es; B.BE(x.pre, e, p); B.BE(x.pre, e + 4, h); B.BE(x.pre, e + 8, D[i].Length); o.Write(D[i]); o.Write(new byte[h - D[i].Length]); p += h; } Avance(l);
            }
            B.BE(x.pre, x.hs + x.n * x.es, p); o.Position = 0; o.Write(x.pre, 0, x.pre.Length);
        }
    }
    void SvoSkits(string viejo, string nuevo, string vocht) {
        var S = new Dictionary<string, Skit>(); foreach (var k in Skit.Todos) S[k.nombre] = k; var c = File.ReadAllBytes(vocht); int so = (int)B.BE(c, 16), tb = (int)B.BE(c, 24);
        Svo(viejo, nuevo, (n, d) => { if (!S.TryGetValue(n, out var k)) return d; int e = (int)B.BE(c, tb + 4 * k.voz); return Cambiar(d, k, c.AsSpan(so + (int)B.BE(c, e + 0x18), (int)B.BE(c, e + 0x14)).ToArray()); });
    }

    static void Guardar(string u, string resp, string n) {
        var d = Path.Combine(resp, n); Directory.CreateDirectory(Path.GetDirectoryName(d)!); if (File.Exists(d)) { int k = 1; while (File.Exists(d + ".old" + k)) k++; File.Move(d, d + ".old" + k); } File.Move(Path.Combine(u, n), d);
    }
    public void Instalar(string carpeta, string steam) {
        try { Instalar2(carpeta, steam); } catch (AggregateException e) { throw e.InnerExceptions[0]; }
    }
    void Instalar2(string carpeta, string steam) {
        string u = Buscar(carpeta), de = BuscarDe(steam), resp = Path.Combine(Raiz(u), RESP), sfo = Path.Combine(Path.GetDirectoryName(u)!, "PARAM.SFO"); string R(string n) => Path.Combine(u, n);
        if (File.Exists(sfo) && !Encoding.ASCII.GetString(File.ReadAllBytes(sfo)).Contains("BLJS10053")) throw new Fallo("This game is not BLJS10053 (Tales of Vesperia for PS3).");
        string De(string n) { var p = Path.Combine(de, n); return File.Exists(p) ? p : throw new Fallo("Missing file in the Definitive Edition: " + n); }
        string Origen(string n) => n == VOCHT ? AWB : n.StartsWith("stream/") ? n.Replace(".nub", "_us.nub") : n;
        di("Checking the game files..."); var nota = Nota(resp); var hacer = new List<string>(); hecho = 0; total = 0; var nombres = LISTA.ConvertAll(x => x[0]); nombres.Add("chat.svo");
        foreach (var n in nombres) { if (!File.Exists(R(n)) && File.Exists(Path.Combine(resp, n))) File.Move(Path.Combine(resp, n), R(n)); if (!File.Exists(R(n))) throw new Fallo("Missing file: " + n); if (n.EndsWith(".nub") || n.StartsWith("movie/")) De(Origen(n)); total += new FileInfo(R(n)).Length; }
        total = total * 5 / 2;      // comprobar, crear y verificar
        foreach (var x in LISTA) { string m = Md5(R(x[0])); bool listo = m == x[4] || nota.TryGetValue(x[0], out var y) && m == y; if (!listo && m != x[2]) throw new Fallo(x[0] + " is not the original game file.\nNothing was changed."); di("  " + x[0].PadRight(18) + " " + (listo ? "already dubbed" : "ready to patch")); if (!listo) hacer.Add(x[0]); }
        if (Doblados(R("chat.svo")) < Skit.Todos.Count) { hacer.Add("chat.svo"); di("  " + "chat.svo".PadRight(18) + " ready to patch"); } else di("  " + "chat.svo".PadRight(18) + " already dubbed");
        if (hacer.Count == 0) { av(1000); di("The dub is already installed. Nothing to do."); return; }
        long falta = 200L << 20, libre = long.MaxValue; foreach (var n in hacer) falta += new FileInfo(R(n)).Length; try { libre = new DriveInfo(u).AvailableFreeSpace; } catch (ArgumentException) { }
        if (libre < falta) throw new Fallo(string.Format("Not enough disk space: {0:F1} GB needed, {1:F1} GB free.", falta / 1e9, libre / 1e9));
        try {
            foreach (var n in hacer) {      // primero se crean y comprueban todos; solo después se cambian
                string p = R(n), t = p + ".new"; di("Creating " + n + "...");
                if (n == "chat.svo") SvoSkits(p, t, hacer.Contains(VOCHT) ? R(VOCHT) + ".new" : R(VOCHT));
                else if (n == VOCHT) Voces(p, t, De(AWB));
                else if (n == "snd.svo") Svo(p, t, (s, d) => s.StartsWith("VB") || s.StartsWith("BTL_M") ? Nub.Se3(De("snd/US_" + s)) : d);
                else if (n.StartsWith("movie/")) Bink.Cambiar(p, t, Usm.Ingles(De(n)), l => Avance(l));
                else { File.WriteAllBytes(t, Nub.Banco(De(Origen(n)))); Avance(new FileInfo(p).Length); }
                string m = Md5(t); if ((n == "snd.svo" || n.StartsWith("stream/") && n != VOCHT) && m != LISTA.Find(x => x[0] == n)![4]) throw new Fallo("The English audio for " + n + " is not the expected one. Verify the game files in Steam.\nNothing was changed."); nota[n] = m;
            }
            Directory.CreateDirectory(resp); File.WriteAllLines(Path.Combine(resp, NOTA), nota.Select(x => x.Value + "  " + x.Key));
            foreach (var n in hacer) { Guardar(u, resp, n); File.Move(R(n) + ".new", R(n)); }
        } finally { foreach (var n in hacer) File.Delete(R(n) + ".new"); }
        av(1000); di("Done: the game now has the English dub.\nThe previous files are in " + resp);
    }
    public void Restaurar(string carpeta) {
        string u = Buscar(carpeta), resp = Path.Combine(Raiz(u), RESP), chat = Path.Combine(u, "chat.svo"); var nota = Nota(resp); total = 0; var N = LISTA.ConvertAll(x => x[0]); N.Add("chat.svo"); N.RemoveAll(n => !File.Exists(Path.Combine(resp, n))); if (N.Count == 0) throw new Fallo("There is no backup to restore for this game.");
        if (N.Contains("chat.svo") && File.Exists(chat) && nota.TryGetValue("chat.svo", out var m) && m != Md5(chat)) {      // otro parche cambió chat.svo después
            if (Doblados(chat) > 0) throw new Fallo("Another patch changed the skits after the dub was installed.\nRemove that patch first, then remove the dub, then reinstall the other patch.\nNothing was changed.");
            N.Remove("chat.svo"); File.Delete(Path.Combine(resp, "chat.svo")); di("  chat.svo no longer has the dub: left as it is");
        }
        foreach (var n in N) { File.Move(Path.Combine(resp, n), Path.Combine(u, n), true); di("  restored " + n); }
        File.Delete(Path.Combine(resp, NOTA)); foreach (var d in new[] { "stream", "movie", "" }) { var p = Path.Combine(resp, d); if (Directory.Exists(p) && Directory.GetFileSystemEntries(p).Length == 0) Directory.Delete(p); }
        av(1000); di("Done: the game is back to how it was before the dub.");
    }
}
