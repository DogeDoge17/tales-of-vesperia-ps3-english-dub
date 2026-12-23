// Conversores de audio: Definitive Edition (PC) -> PS3.
using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Numerics; using System.Threading.Tasks;

namespace VesperiaDub;

static class Datos {
    public static string[] Lineas(string n) { using var s = typeof(Datos).Assembly.GetManifestResourceStream(n)!; using var r = new StreamReader(s); return r.ReadToEnd().Split('\n', StringSplitOptions.RemoveEmptyEntries); }
}

// Bancos de voces: el audio IS14 es igual en PC y PS3; solo se invierten las cabeceras.
static class Nub {
    static void Gira(byte[] d, int p) { Array.Reverse(d, p, 4); }
    /// <summary>NUB de PC en d[ini..] -> PS3. banco: en los SE3 cada entrada lleva el id del banco.</summary>
    static void Convertir(byte[] d, int ini, bool banco) {
        d[ini] = 0; for (int p = 4; p < 0x20; p += 4) Gira(d, ini + p);
        int n = (int)B.BE(d, ini + 0x0C), tb = ini + (int)B.BE(d, ini + 0x18);
        for (int i = 0; i < n; i++) {
            Gira(d, tb + 4 * i); int e = ini + (int)B.BE(d, tb + 4 * i); if (B.BE(d, e) != 0x69733134 || B.BE(d, e + 0xBC) != 0x424E5346) throw new Fallo("unknown voice format");      // is14, BNSF
            for (int p = 4; p < 0xBC; p += 4) Gira(d, e + p);
            if (banco) Buffer.BlockCopy(d, ini + 8, d, e + 4, 4);
        }
    }
    public static byte[] Banco(string ruta) { var d = File.ReadAllBytes(ruta); Convertir(d, 0, false); return d; }
    public static byte[] Se3(string ruta) {
        var d = File.ReadAllBytes(ruta); if (B.BE(d, 0) != 0x20334553) throw new Fallo(Path.GetFileName(ruta) + " is not valid");
        foreach (int p in new[] { 0, 8, 12, 16, 20 }) Gira(d, p);
        int h = (int)B.BE(d, 12), c = (int)B.BE(d, 20); for (int i = 0; i < c; i++) for (int p = 0x20; p < 0x30; p += 4) Gira(d, 0x18 + 0x30 * i + p);
        Convertir(d, h, true); Array.Resize(ref d, h + (int)B.BE(d, h + 0x10) + (int)B.BE(d, h + 0x14)); return d;      // el PC rellena a 0x800; la PS3 no
    }
    /// <summary>Cambia tamaño y muestras de la entrada e (posición absoluta).</summary>
    public static void Entrada(byte[] d, int e, int pos, int tam, int muestras) { B.BE(d, e + 0x14, tam); B.BE(d, e + 0x18, pos); B.BE(d, e + 0xC0, tam + 0x28); B.BE(d, e + 0xD8, muestras); B.BE(d, e + 0xE8, tam); }
}

// Codificador IS14 (G.722.1 anexo C, 48 kbps): 640 muestras -> 120 bytes. Es el inverso del decodificador de vgmstream.
static class Is14 {
    const int N = 640, NREG = 28, RS = 20, BITS = 960; const double GAIN = 0.2490;      // ganancia calibrada con vgmstream
    static readonly Dictionary<string, int[]> T = Datos.Lineas("g7221.txt").Select(l => l.Trim().Split(' ')).ToDictionary(l => l[0], l => l.Skip(1).Select(int.Parse).ToArray());
    static readonly int[] WIN = T["imlt_samples_window"], ESP = T["expected_bits_table"], NVEC = T["number_of_vectors"], VDIM = T["vector_dimension"], MB = T["max_bin_plus1"], STD = T["region_standard_deviation_table"];
    static readonly double[] CEN = T["mlt_quant_centroid"].Select(x => x / 4096.0).ToArray();
    static readonly (int c, int l)[][] DRP = Enumerable.Range(0, 13).Select(i => Codigos(T["differential_region_power_decoder_tree"].AsSpan(i * 48, 48).ToArray(), 24)).ToArray();
    static readonly (int c, int l)[][] VEC = Enumerable.Range(0, 7).Select(i => Codigos(T["mlt_decoder_tree_category_" + i], (int)Math.Pow(MB[i], VDIM[i]))).ToArray();
    static readonly double[][] DCT = Enumerable.Range(0, NREG * RS).Select(k => Enumerable.Range(0, N).Select(j => Math.Cos(Math.PI / N * (j + 0.5) * (k + 0.5)) * 2 / N / GAIN).ToArray()).ToArray();

    static (int, int)[] Codigos(int[] arbol, int n) {
        var o = new (int, int)[n]; Array.Fill(o, (0, 1000000));
        void Baja(int nodo, int c, int l) { for (int b = 0; b < 2; b++) { int x = arbol[2 * nodo + b]; if (x > 0) Baja(x, c << 1 | b, l + 1); else if (-x < n) o[-x] = (c << 1 | b, l + 1); } }
        Baja(0, 0, 0); return o;
    }
    static double Punto(double[] a, double[] b) { var s = Vector<double>.Zero; int w = Vector<double>.Count, i = 0; for (; i <= N - w; i += w) s += new Vector<double>(a, i) * new Vector<double>(b, i); double r = Vector.Sum(s); for (; i < N; i++) r += a[i] * b[i]; return r; }

    public static byte[] Codificar(short[] pcm) {
        int nf = (pcm.Length + N - 1) / N + 1; var x = new double[(nf + 1) * N]; for (int i = 0; i < pcm.Length; i++) x[i] = pcm[i];      // un cuadro más para completar el final
        var sal = new byte[nf * 120]; var n = new double[N]; var u = new double[NREG * RS];
        for (int f = 0; f < nf; f++) {
            for (int i = 0; i < 320; i++) {
                double lo = WIN[i], hi = WIN[639 - i], den = 8192.0 / (lo * lo + hi * hi); int a = f * N, b = a + N;
                n[319 - i] = (x[a + i] * lo + x[a + 639 - i] * hi) * den; n[320 + i] = f + 1 < nf ? (x[b + i] * hi - x[b + 639 - i] * lo) * den : 0;
            }
            for (int k = 0; k < u.Length; k++) u[k] = Punto(n, DCT[k]);
            Cuadro(u, sal.AsSpan(f * 120, 120));
        }
        return sal;
    }
    ref struct Bits {
        readonly Span<byte> d; public int n; public Bits(Span<byte> s) { d = s; d.Fill(255); n = 0; }
        public void Pon(int c, int l) { for (int i = l - 1; i >= 0; i--, n++) if ((c >> i & 1) == 0) d[n >> 3 ^ 1] &= (byte)~(128 >> (n & 7)); }      // palabras de 16 bits en little-endian
    }
    static int Cat(int x) { return Math.Clamp(x / 2, 0, 7); }
    static void Cuadro(double[] u, Span<byte> sal) {
        var p = new int[NREG]; for (int r = 0; r < NREG; r++) { double s = 0; for (int i = 0; i < RS; i++) s += u[r * RS + i] * u[r * RS + i]; p[r] = Math.Clamp((int)Math.Floor(24 + 2 * Math.Log2((Math.Sqrt(s / RS) + 1e-9) / 8192) + 0.5), -7, 24); }
        for (int r = NREG - 2; r >= 0; r--) p[r] = Math.Max(p[r], p[r + 1] - 11);
        for (int r = 1; r < NREG; r++) p[r] = Math.Max(p[r], p[r - 1] - 12);
        var w = new Bits(sal); w.Pon(p[0] + 7, 5); for (int r = 1; r < NREG; r++) { var q = DRP[Math.Min(r, 13) - 1][p[r] - p[r - 1] + 12]; w.Pon(q.c, q.l); }
        int mx = p.Max() + 24, ri = 9; while (ri >= 0 && mx > 28) { mx -= 2; ri--; }
        var y = new double[NREG * RS]; for (int r = 0; r < NREG; r++) { double e = Math.Pow(2, ri - 1) / STD[Math.Clamp(p[r] + 24 + ri * 2, 0, 63)]; for (int i = 0; i < RS; i++) y[r * RS + i] = u[r * RS + i] * e; }
        int disp = BITS - w.n - 5; var (cat, bal) = Repartir(disp, p); var coste = new int[NREG, 8]; int cc = 0;
        for (; ; cc++) {
            if (cc > 0) cat[bal[cc - 1]]++; int t = 0;
            for (int r = 0; r < NREG; r++) { int c = cat[r]; if (c >= 7) continue; if (coste[r, c] == 0) { var no = new Bits(default); coste[r, c] = Vectores(y.AsSpan(r * RS, RS), c, ref no, false); } t += coste[r, c]; }
            if (t <= disp || cc == 31) break;
        }
        w.Pon(cc, 5); for (int r = 0; r < NREG; r++) if (cat[r] < 7 && Vectores(y.AsSpan(r * RS, RS), cat[r], ref w, true) < 0) return;      // sin sitio: el decodificador rellena con ruido
    }
    static int Vectores(ReadOnlySpan<double> y, int c, ref Bits w, bool escribir) {
        int d = VDIM[c], mb = MB[c], bits = 0; Span<int> k = stackalloc int[8];
        for (int v = 0; v < NVEC[c]; v++) {
            int ix = 0; for (int j = 0; j < d; j++) { double a = Math.Abs(y[v * d + j]), m = double.MaxValue; for (int q = 0; q < mb; q++) { double e = Math.Abs(a - CEN[c * 16 + q]); if (e < m) { m = e; k[j] = q; } } ix = ix * mb + k[j]; }
            var h = VEC[c][ix]; bits += h.l; if (escribir) { if (w.n + h.l > BITS) return -1; w.Pon(h.c, h.l); }
            for (int j = 0; j < d; j++) if (k[j] > 0) { bits++; if (escribir) { if (w.n + 1 > BITS) return -1; w.Pon(y[v * d + j] >= 0 ? 1 : 0, 1); } }
        }
        return bits;
    }
    // igual que en el decodificador
    static (int[], int[]) Repartir(int disp, int[] p) {
        if (disp > N) disp = 5 * (disp - N) / 8 + N; int off = -32;
        for (int de = 32; de > 0; de /= 2) { int t = off + de, b = 0; foreach (int q in p) b += ESP[Cat(t - q)]; if (b >= disp - 32) off = t; }
        int[] a = p.Select(q => Cat(off - q)).ToArray(), z = (int[])a.Clone(), tmp = new int[64]; int ma = a.Sum(c => ESP[c]), mz = ma, pa = 32, pz = 32;
        for (int n = 0; n < 31; n++) {
            int id = 0;
            if (ma + mz <= disp * 2) { int m = 10000; for (int r = 0; r < NREG; r++) if (a[r] > 0) { int v = off - p[r] - a[r] * 2; if (v < m) { m = v; id = r; } } tmp[--pa] = id; ma += ESP[a[id] - 1] - ESP[a[id]]; a[id]--; }
            else { int m = -10000; id = NREG - 1; for (int r = NREG - 1; r >= 0; r--) if (z[r] < 7) { int v = off - p[r] - z[r] * 2; if (v > m) { m = v; id = r; } } tmp[pz++] = id; mz += ESP[z[id] + 1] - ESP[z[id]]; z[id]++; }
        }
        return (a, tmp[pa..(pa + 31)]);
    }
}

// Pista inglesa (canal 1) de una película de la Definitive Edition: contenedor USM, audio ADX.
static class Usm {
    public static short[] Ingles(string ruta) {
        var m = new MemoryStream(); using (var f = new FileStream(ruta, FileMode.Open, FileAccess.Read, FileShare.Read, 4096)) {
            var h = new byte[16]; for (long p = 0; p + 32 <= f.Length;) {
                f.Position = p; f.ReadExactly(h); long l = B.BE(h, 4); if (B.BE(h, 0) == 0x40534641 && h[12] == 1 && (h[15] & 3) == 0) { f.Position = p + 8 + h[9]; m.Write(B.Leer(f, l - h[9] - (h[10] << 8 | h[11]))); }      // @SFA
                p += 8 + l;
            }
        }
        var d = m.ToArray(); if (d.Length < 32 || d[0] != 0x80 || d[1] != 0 || d[4] != 3 || d[5] != 18 || d[6] != 4 || d[7] != 2 || B.BE(d, 8) is not (48000 or 44100) || d[19] != 0) throw new Fallo("the English audio of " + Path.GetFileName(ruta) + " was not found");
        int n = (int)B.BE(d, 12), hz = (int)B.BE(d, 8), pos = (d[2] << 8 | d[3]) + 4; double r2 = Math.Sqrt(2), a = r2 - Math.Cos(2 * Math.PI * (d[16] << 8 | d[17]) / hz), b = r2 - 1, c = (a - Math.Sqrt((a + b) * (a - b))) / b; int c1 = (int)(c * 8192), c2 = (int)(c * c * -4096);
        var o = new short[2 * n]; int H(int q) { return (short)(d[q] << 8 | d[q + 1]); } var h1 = new[] { H(24), H(28) }; var h2 = new[] { H(26), H(30) };
        for (int i = 0; i < n; i += 32) for (int ch = 0; ch < 2; ch++, pos += 18) {
            if (pos + 18 > d.Length) throw new Fallo("the English audio of " + Path.GetFileName(ruta) + " is incomplete"); int e = (d[pos] << 8 | d[pos + 1]) + 1;
            for (int j = 0; j < 32; j++) { int x = d[pos + 2 + j / 2] >> (j % 2 == 0 ? 4 : 0) & 15; x = Math.Clamp((x > 7 ? x - 16 : x) * e + (c1 * h1[ch] + c2 * h2[ch] >> 12), -32768, 32767); h2[ch] = h1[ch]; h1[ch] = x; if (i + j < n) o[2 * (i + j) + ch] = (short)x; }
        }
        return hz == 48000 ? o : A48(o);
    }
    /// <summary>De 44,1 a 48 kHz (160/147), con un filtro sinc de 64 puntos. Solo I-11.</summary>
    static short[] A48(short[] x) {
        const int T = 32; var F = new double[160][]; for (int f = 0; f < 160; f++) { F[f] = new double[2 * T]; for (int i = 0; i < 2 * T; i++) { double t = i - T + 1 - f / 160.0, w = Math.Cos(Math.PI * t / (2 * T)); F[f][i] = (t == 0 ? 1 : Math.Sin(Math.PI * t) / (Math.PI * t)) * w * w; } }
        int n = (int)(x.Length / 2 * 160L / 147); var o = new short[2 * n];
        Parallel.For(0, n, k => { long p = k * 147L; int e = (int)(p / 160); var h = F[p % 160]; for (int ch = 0; ch < 2; ch++) { double s = 0; for (int i = 0; i < 2 * T; i++) { long q = 2L * (e + i - T + 1) + ch; if (q >= 0 && q < x.Length) s += h[i] * x[q]; } o[2 * k + ch] = (short)Math.Clamp(Math.Round(s), -32768, 32767); } });
        return o;
    }
}

// Películas de PS3: Bink 1. Se copia el video y se cambia la pista de audio 1 (Bink Audio DCT, estéreo, 48 kHz).
static class Bink {
    // CORTE: 16 kHz, igual que hace la herramienta oficial
    const int L = 2048, SOL = 128, PASO = L - SOL, DEC = PASO * 4, NB = 25, CORTE = L * 2 / 3; const double RAIZ = 1 / 45.254833995939045;      // 1/sqrt(2048), comprobado con vgmstream
    static readonly int[] CRIT = { 100, 200, 300, 400, 510, 630, 770, 920, 1080, 1270, 1480, 1720, 2000, 2320, 2700, 3150, 3700, 4400, 5300, 6400, 7700, 9500, 12000, 15500, 24500 };
    static readonly int[] LIM = Enumerable.Range(0, NB + 1).Select(i => i == 0 ? 2 : i == NB ? L : CRIT[i - 1] * L / 24000 & ~1).ToArray(), TRAMO = { 2, 3, 4, 5, 6, 8, 9, 10, 11, 12, 13, 14, 15, 16, 32, 64 };
    static readonly double[] PASOQ = Enumerable.Range(0, 96).Select(i => Math.Exp(i * 0.15289164787221953823)).ToArray();

    class Escritor {
        public readonly byte[] d = new byte[32768]; public int n;
        public void Pon(uint v, int l) { for (int i = 0; i < l; i++, n++) if ((v >> i & 1) != 0) d[n >> 3] |= (byte)(1 << (n & 7)); }
        public void Real(double x) { uint m = 0; int e = 0; double a = Math.Abs(x); if (a > 0) { e = Math.Clamp((int)Math.Floor(Math.Log2(a)) + 1, 0, 31); m = (uint)Math.Min(Math.Round(a * Math.Pow(2, 23 - e)), 8388607); } Pon((uint)e, 5); Pon(m, 23); Pon(x < 0 ? 1u : 0u, 1); }
    }
    static void Fft(Complex[] a) {
        int n = a.Length; for (int i = 1, j = 0; i < n; i++) { int b = n >> 1; for (; (j & b) != 0; b >>= 1) j ^= b; j ^= b; if (i < j) (a[i], a[j]) = (a[j], a[i]); }
        for (int l = 2; l <= n; l <<= 1) for (int k = 0; k < l / 2; k++) { var w = Giro[k * (L / l)]; for (int i = k; i < n; i += l) { var u = a[i]; var v = a[i + l / 2] * w; a[i] = u + v; a[i + l / 2] = u - v; } }
    }
    static readonly Complex[] Giro = Enumerable.Range(0, L / 2).Select(k => Complex.FromPolarCoordinates(1, -2 * Math.PI * k / L)).ToArray(), Giro4 = Enumerable.Range(0, L).Select(k => Complex.FromPolarCoordinates(1, -Math.PI * k / (2 * L))).ToArray();
    static double[] Dct2(double[] x) { var c = new Complex[L]; for (int i = 0; i < L / 2; i++) { c[i] = x[2 * i]; c[L - 1 - i] = x[2 * i + 1]; } Fft(c); var o = new double[L]; for (int k = 0; k < L; k++) o[k] = (c[k] * Giro4[k]).Real; return o; }

    static void Canal(Escritor w, double[] c, double g) {
        w.Real(c[0] / 2); w.Real(c[1]); Span<double> q = stackalloc double[NB];
        for (int b = 0; b < NB; b++) { double s = 0; for (int i = LIM[b]; i < LIM[b + 1]; i++) s += c[i] * c[i]; int ix = Math.Clamp((int)Math.Round(Math.Log(g * Math.Pow(Math.Sqrt(s / Math.Max(1, LIM[b + 1] - LIM[b])) + 1e-3, 0.15)) / 0.15289164787221953823), 0, 95); w.Pon((uint)ix, 8); q[b] = PASOQ[ix]; }
        Span<int> v = stackalloc int[L]; for (int b = 0; b < NB; b++) for (int i = LIM[b]; i < Math.Min(LIM[b + 1], CORTE); i++) v[i] = (int)Math.Clamp(Math.Round(c[i] / q[b]), -32767, 32767);
        Span<int> an = stackalloc int[L / 8]; for (int j = 0; j < L / 8; j++) { int m = 0; for (int i = 2 + 8 * j; i < Math.Min(L, 10 + 8 * j); i++) m |= Math.Abs(v[i]); an[j] = 32 - BitOperations.LeadingZeroCount((uint)m); }
        for (int j = 0; j < L / 8;) {      // tramos de 8 coeficientes con el mismo ancho
            int r = 1; while (j + r < L / 8 && an[j + r] == an[j]) r++; int t = Array.FindLastIndex(TRAMO, x => x <= r);
            if (t < 0) { w.Pon(0, 1); r = 1; } else { w.Pon(1, 1); w.Pon((uint)t, 4); r = TRAMO[t]; }
            int a = an[j]; w.Pon((uint)a, 4); if (a > 0) for (int i = 2 + 8 * j; i < Math.Min(L, 2 + 8 * (j + r)); i++) { w.Pon((uint)Math.Abs(v[i]), a); if (v[i] != 0) w.Pon(v[i] < 0 ? 1u : 0u, 1); }
            j += r;
        }
    }
    /// <summary>Bloque de 1920 muestras estéreo (más 128 de solape) en un máximo de bytes.</summary>
    static byte[] Bloque(short[] pcm, long ini, int max) {
        var c = new double[2][]; for (int ch = 0; ch < 2; ch++) { var x = new double[L]; for (int i = 0; i < L; i++) { long p = 2 * (ini + i) + ch; x[i] = p < pcm.Length ? pcm[p] : 0; } c[ch] = Dct2(x); for (int i = 0; i < L; i++) c[ch][i] *= RAIZ; }
        byte[]? mejor = null; int lo = 0, hi = 95;      // el paso más fino que quepa
        while (lo <= hi) { int m = (lo + hi) / 2; var w = new Escritor(); w.Pon(0, 2); foreach (var y in c) Canal(w, y, 0.02 * Math.Exp(m * 0.15289164787221953823)); int l = (w.n + 31) / 32 * 4; if (l <= max) { mejor = w.d[..l]; hi = m - 1; } else lo = m + 1; }
        return mejor ?? throw new Fallo("the audio could not be compressed");
    }
    public static void Cambiar(string viejo, string nuevo, short[] pcm, Action<int> av) {
        using var f = new FileStream(viejo, FileMode.Open, FileAccess.Read, FileShare.Read, 1 << 20); var h = B.Leer(f, 44); int U(byte[] d, int p) { return BitConverter.ToInt32(d, p); }
        int nf = U(h, 8), nt = U(h, 40); if (h[0] != 'B' || h[1] != 'I' || h[2] != 'K' || nt < 1 || nt > 8) throw new Fallo(Path.GetFileName(viejo) + " is not valid");
        f.Position = 0; int cab = 44 + 12 * nt; h = B.Leer(f, cab + 4 * (nf + 1)); int pista = Enumerable.Range(0, nt).First(i => U(h, 44 + 8 * nt + 4 * i) == 1); if (U(h, 44 + 4 * nt + 4 * pista) != (0x7000 << 16 | 48000)) throw new Fallo("unknown movie audio format");
        var ix = Enumerable.Range(0, nf + 1).Select(i => U(h, cab + 4 * i)).ToArray(); var dec = new int[nf]; var des = new int[nf]; long bytes = 0; int nb = 0; var a = new int[nf];
        for (int i = 0; i < nf; i++) { f.Position = ix[i] & ~1; for (int t = 0; ; t++) { int l = U(B.Leer(f, 4), 0); if (t == pista) { a[i] = l; des[i] = nb; if (l >= 4) { dec[i] = U(B.Leer(f, 4), 0); nb += (dec[i] + DEC - 1) / DEC; bytes += l - 4; } break; } f.Position += l; } }
        int max = (int)(bytes / nb + 3) / 4 * 4; var bl = new byte[nb][]; Parallel.For(0, nb, i => bl[i] = Bloque(pcm, (long)i * PASO, max));      // mismo tamaño medio que el original
        using var o = new FileStream(nuevo, FileMode.Create, FileAccess.Write, FileShare.None, 1 << 20); o.Write(h); int mayor = 0;
        for (int i = 0; i < nf; i++) {
            int ini = ix[i] & ~1, fin = ix[i + 1] & ~1, n0 = (int)o.Position; f.Position = ini; var d = B.Leer(f, fin - ini); int p = 0; for (int t = 0; t < pista; t++) p += 4 + U(d, p);
            o.Write(d, 0, p); int c = (dec[i] + DEC - 1) / DEC, l = 0; for (int k = 0; k < c; k++) l += bl[des[i] + k].Length; o.Write(BitConverter.GetBytes(c == 0 ? a[i] : l + 4));
            if (c == 0) o.Write(d, p + 4, a[i]); else { o.Write(BitConverter.GetBytes(dec[i])); for (int k = 0; k < c; k++) o.Write(bl[des[i] + k]); }
            p += 4 + a[i]; o.Write(d, p, d.Length - p); BitConverter.GetBytes(n0 | ix[i] & 1).CopyTo(h, cab + 4 * i); mayor = Math.Max(mayor, (int)o.Position - n0); av(d.Length);
        }
        int total = (int)o.Position; BitConverter.GetBytes(total | ix[nf] & 1).CopyTo(h, cab + 4 * nf); BitConverter.GetBytes(total - 8).CopyTo(h, 4); BitConverter.GetBytes(Math.Max(mayor, U(h, 12))).CopyTo(h, 12); o.Position = 0; o.Write(h);
    }
}
