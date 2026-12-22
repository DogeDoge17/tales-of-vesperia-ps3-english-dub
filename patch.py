#!/usr/bin/env python3
"""Tales of Vesperia PS3 (BLJS10053) - English dub.

  python3 patch.py [game folder]            installs the dub
  python3 patch.py --restore [game folder]  goes back to the Japanese voices

Works with the original Japanese game, the English fan patch and the Spanish patch: text is not touched.
Needs Python 3.6 or later and nothing else. dub_patch.dat must be next to this file."""
import hashlib, lzma, os, shutil, struct, sys, zipfile
VERSION = '1.0'
RESPALDO = '_DUB_BACKUP'; RESPALDO_VIEJO = '_RESPALDO_DOBLAJE'     # name used by the first Spanish-language build
AQUI = os.path.dirname(os.path.abspath(__file__))
BLOQUE = 0x10000
NUEVO = 2**64 - 1
class Fallo(Exception): pass

def buscar(c):
    """USRDIR folder from whatever the user gives"""
    c = os.path.abspath(os.path.expanduser(c.strip().strip('"\'')))
    for r in ('', 'USRDIR', os.path.join('PS3_GAME', 'USRDIR')):
        p = os.path.join(c, r) if r else c
        if os.path.isdir(p) and (os.path.isfile(os.path.join(p, 'chat.svo')) or os.path.isfile(os.path.join(p, 'map.svo'))): return p
    raise Fallo('The game was not found in that folder. Choose the one that contains PS3_GAME.')
def raiz(u):
    p = os.path.dirname(u); return os.path.dirname(p) if os.path.basename(p).upper() == 'PS3_GAME' else p
def respaldo(u):
    v = os.path.join(raiz(u), RESPALDO_VIEJO); return v if os.path.isdir(v) else os.path.join(raiz(u), RESPALDO)
def es_bljs(u):
    s = os.path.join(os.path.dirname(u), 'PARAM.SFO')
    if not os.path.isfile(s): return True
    with open(s, 'rb') as f: return b'BLJS10053' in f.read()
def md5(p):
    h = hashlib.md5()
    with open(p, 'rb') as f:
        while True:
            b = f.read(1 << 22)
            if not b: return h.hexdigest()
            h.update(b)
def sube(n, a): return -(-n // a) * a

# ---- audio and video: differences from the original, identical in every version ----
def aplicar_delta(z, n, viejo, nuevo, suma):
    ops = z.read(n + '.ops'); h = hashlib.md5()
    with z.open(n + '.dat') as dat, open(viejo, 'rb') as a, open(nuevo, 'wb') as o:
        for k in range(struct.unpack_from('<I', ops)[0]):
            org, l = struct.unpack_from('<QQ', ops, 4 + 16 * k); f = dat
            if org != NUEVO: f = a; a.seek(org)
            while l:
                b = f.read(min(l, 1 << 22))
                if not b: raise Fallo(n + ': data is missing')
                h.update(b); o.write(b); l -= len(b)
    if h.hexdigest() != suma: raise Fallo(n + ' is not the original game file.\nNothing was changed.')

# ---- skits: voice and timing change; subtitles stay as they are ----
class Tlzc:
    """TLZC type 4: independent 64 KB LZMA blocks; size 0 = stored"""
    def __init__(s, r):
        if r[:4] != b'TLZC' or r[5] != 4: raise Fallo('unknown skit format')
        s.r = r; s.n, = struct.unpack_from('<I', r, 12); s.props = r[0x18:0x1D]; nb = -(-s.n // BLOQUE)
        s.tam = list(struct.unpack_from('<%dH' % nb, r, 0x1D)); s.pos = []; p = 0x1D + 2 * nb
        for i, t in enumerate(s.tam): s.pos.append(p); p += t or s.largo(i)
    def largo(s, i): return min(BLOQUE, s.n - i * BLOQUE)
    def crudo(s, i): return s.r[s.pos[i]:s.pos[i] + (s.tam[i] or s.largo(i))]
    def bloque(s, i):
        b = s.crudo(i)
        if s.tam[i] == 0: return b
        q = s.props[0]; f = {'id': lzma.FILTER_LZMA1, 'lc': q % 9, 'lp': q // 9 % 5, 'pb': q // 45, 'dict_size': struct.unpack_from('<I', s.props, 1)[0]}
        d = lzma.LZMADecompressor(lzma.FORMAT_RAW, filters=[f]).decompress(b, s.largo(i))
        if len(d) != s.largo(i): raise Fallo('damaged skit')
        return d
    def leer(s, a, b): i = a // BLOQUE; return b''.join(s.bloque(k) for k in range(i, -(-b // BLOQUE)))[a - i * BLOQUE:b - i * BLOQUE]
def partes(t):
    """header and [(offset, padded size, size)] of: animation, table, textures, subtitles, voice, end"""
    c = t.leer(0, 0x80); n, hs, st, es = struct.unpack_from('>IIIH', c, 4)
    if c[:4] != b'FPS4' or (n, hs, st, es) != (6, 0x1C, 0x80, 0x10): raise Fallo('unknown skit format')
    T = [struct.unpack_from('>III', c, 0x1C + 16 * i) for i in range(6)]
    if any(T[i][0] + T[i][1] != T[i + 1][0] for i in range(5)): raise Fallo('unknown skit format')
    return bytearray(c), T
class Skit:
    """dub data of one skit (skits.bin)"""
    def __init__(s, b, p):
        s.nombre = b[p:p+16].rstrip(b'\0').decode(); s.md5_jp = b[p+16:p+32]; s.md5_en = b[p+32:p+48]
        s.voz, s.anim, s.ncab, nb, s.subs = struct.unpack_from('<5I', b, p + 48); p += 68
        s.cabeza = b[p:p+BLOQUE]; p += BLOQUE; s.cab = b[p:p+s.ncab]; p += s.ncab; s.bloques = {}
        for _ in range(nb): k, t, l = struct.unpack_from('<III', b, p); s.bloques[k] = (t, b[p+12:p+12+l]); p += 12 + l
        s.fin = p
def leer_skits(z):
    b = z.read('skits.bin'); p = 4; o = {}
    for _ in range(struct.unpack_from('<I', b)[0]): s = Skit(b, p); o[s.nombre] = s; p = s.fin
    return o
def doblado(t, T, s):
    m = hashlib.md5(t.leer(T[0][0], T[0][0] + T[0][2])).digest()
    if m not in (s.md5_jp, s.md5_en): raise Fallo('chat.svo has a different modification in ' + s.nombre + '.\nNothing was changed.')
    return m == s.md5_en and t.leer(T[4][0], T[4][0] + min(s.ncab, T[4][2])) == s.cab
def voces(p):
    """[(offset, size)] of each voice in VOCHT.nub"""
    with open(p, 'rb') as f:
        c = f.read(0x20); n, so, _, tb = struct.unpack_from('>4I', c, 0x0C); f.seek(0); c = f.read(so)
    return [(so + struct.unpack_from('>I', c, e + 0x18)[0], struct.unpack_from('>I', c, e + 0x14)[0]) for e in struct.unpack_from('>%dI' % n, c, tb)]
def cambiar_skit(r, s, voz):
    t = Tlzc(r); c, T = partes(t)
    if doblado(t, T, s): return r
    h0 = sube(s.anim, 0x80); dif = h0 - T[0][1]; se = s.cab + voz; h4 = sube(len(se), 0x80)
    if T[3][0] + dif != s.subs: raise Fallo('skit %s is not from this game' % s.nombre)
    N = [(T[0][0], h0, s.anim)] + [(a + dif, h, l) for a, h, l in T[1:4]] + [(T[4][0] + dif, h4, len(se)), (T[4][0] + dif + h4, 0, 0)]
    for i, x in enumerate(N): struct.pack_into('>III', c, 0x1C + 16 * i, *x)
    k0 = s.subs // BLOQUE; ini = k0 * BLOQUE     # from here: end of textures + subtitles + voice
    zona = t.leer(ini - dif, T[4][0]) + se.ljust(h4, b'\0'); n2 = ini + len(zona); nb = -(-n2 // BLOQUE); tam = []; cuerpo = []
    for k in range(nb):
        if k == 0: x, b = 0, bytes(c) + s.cabeza[0x80:]
        elif k in s.bloques: x, b = s.bloques[k]
        elif k < k0: x, b = t.tam[k], t.crudo(k)
        else: x, b = 0, zona[(k - k0) * BLOQUE:(k - k0 + 1) * BLOQUE]
        tam.append(x); cuerpo.append(b)
    x = t.props + struct.pack('<%dH' % nb, *tam) + b''.join(cuerpo); o = r[:8] + struct.pack('<II', 0x18 + len(x), n2) + r[16:24] + x
    q = Tlzc(o); _, Q = partes(q)
    if not doblado(q, Q, s) or q.leer(Q[3][0], Q[3][0] + Q[3][2]) != t.leer(T[3][0], T[3][0] + T[3][2]): raise Fallo('skit %s failed its check' % s.nombre)
    return o
def indice(f):
    c = f.read(0x1C)
    if c[:4] != b'FPS4': raise Fallo('chat.svo is not valid')
    n, hs, st, es = struct.unpack_from('>IIIH', c, 4); f.seek(0); pre = bytearray(f.read(st)); T = []
    for i in range(n - 1): a, b, s = struct.unpack_from('>III', pre, hs + i * es); T.append((pre[hs+i*es+12:hs+i*es+44].split(b'\0')[0].decode('latin1'), a, s))
    return pre, T, hs, es
def cuantos_doblados(p, S):
    c = 0
    with open(p, 'rb') as f:
        T = indice(f)[1]
        if not set(S) <= {x[0] for x in T}: raise Fallo('chat.svo does not contain all the skits: it is not from this game')
        for n, a, s in T:
            if n in S: f.seek(a); t = Tlzc(f.read(s)); c += doblado(t, partes(t)[1], S[n])
    return c
def aplicar_skits(viejo, nuevo, S, vocht):
    V = voces(vocht)
    with open(viejo, 'rb') as f, open(nuevo, 'wb') as o, open(vocht, 'rb') as v:
        pre, T, hs, es = indice(f); o.write(pre); p = len(pre)
        for i, (n, a, s) in enumerate(T):
            f.seek(a); d = f.read(s)
            if len(d) != s: raise Fallo('chat.svo is incomplete')
            if n in S: x, l = V[S[n].voz]; v.seek(x); d = cambiar_skit(d, S[n], v.read(l))
            h = sube(len(d), 0x800); struct.pack_into('>III', pre, hs + i * es, p, h, len(d)); o.write(d.ljust(h, b'\0')); p += h
        struct.pack_into('>I', pre, hs + len(T) * es, p); o.seek(0); o.write(pre)

# ---- install and restore ----
def ruta(c, n): return os.path.join(c, *n.split('/'))
def guardar(u, resp, n):
    d = ruta(resp, n); os.makedirs(os.path.dirname(d), exist_ok=True)
    if os.path.exists(d):                     # never overwrite an earlier backup
        k = 1
        while os.path.exists('%s.old%d' % (d, k)): k += 1
        os.replace(d, '%s.old%d' % (d, k))
    os.replace(ruta(u, n), d)
def abrir_parche():
    dat = os.path.join(AQUI, 'dub_patch.dat')
    if not os.path.isfile(dat): raise Fallo('dub_patch.dat is missing. It must be next to the patcher.')
    return zipfile.ZipFile(dat)
def instalar(carpeta, di=print):
    u = buscar(carpeta); resp = respaldo(u)
    if not es_bljs(u): raise Fallo('This game is not BLJS10053 (Tales of Vesperia for PS3).')
    with abrir_parche() as z:
        L = [x.split() for x in z.read('lista.txt').decode().splitlines() if x]; S = leer_skits(z); hacer = []; di('Checking the game files...')
        for x in L:
            n = x[1]; p = ruta(u, n)
            if not os.path.exists(p) and os.path.exists(ruta(resp, n)): os.replace(ruta(resp, n), p)      # a previous run was interrupted
            if not os.path.isfile(p): raise Fallo('Missing file: ' + n)
            if x[0] == 'skits': listo = cuantos_doblados(p, S) == len(S)
            else:
                t = os.path.getsize(p); listo = t == int(x[4]) and md5(p) == x[5]
                if not listo and t != int(x[2]): raise Fallo(n + ' is not the original game file.\nNothing was changed.')
            di('  %-18s %s' % (n, 'already dubbed' if listo else 'ready to patch'))
            if not listo: hacer.append(x)
        if not hacer: di('The dub is already installed. Nothing to do.'); return
        falta = sum(int(x[4]) if x[0] != 'skits' else os.path.getsize(ruta(u, x[1])) + (100 << 20) for x in hacer) + (50 << 20); libre = shutil.disk_usage(u).free
        if libre < falta: raise Fallo('Not enough disk space: %.1f GB needed, %.1f GB free.' % (falta / 1e9, libre / 1e9))
        nuevos = {x[1]: ruta(u, x[1]) + '.new' for x in hacer}
        try:
            for x in hacer:                  # create and check everything first, only then swap
                n = x[1]; di('Creating %s...' % n)
                if x[0] == 'delta': aplicar_delta(z, n, ruta(u, n), nuevos[n], x[5])
                else: aplicar_skits(ruta(u, n), nuevos[n], S, nuevos.get('stream/VOCHT.nub', ruta(u, 'stream/VOCHT.nub')))
            os.makedirs(resp, exist_ok=True)
            if 'chat.svo' in nuevos:
                with open(os.path.join(resp, 'chat.md5'), 'w') as f: f.write(md5(nuevos['chat.svo']))
            for n, t in nuevos.items(): guardar(u, resp, n); os.replace(t, ruta(u, n))
        finally:
            for t in nuevos.values():
                if os.path.exists(t): os.remove(t)
    di('Done: the game now has the English dub.\nThe previous files are in ' + resp)
def restaurar(carpeta, di=print):
    u = buscar(carpeta); resp = respaldo(u); chat = ruta(u, 'chat.svo'); nota = os.path.join(resp, 'chat.md5')
    with abrir_parche() as z:
        N = [n for n in (x.split()[1] for x in z.read('lista.txt').decode().splitlines() if x) if os.path.isfile(ruta(resp, n))]
        if not N: raise Fallo('There is no backup to restore for this game.')
        if 'chat.svo' in N and os.path.isfile(chat) and os.path.isfile(nota):
            with open(nota) as f: igual = f.read().strip() == md5(chat)
            if not igual:                    # another patch changed chat.svo later
                if cuantos_doblados(chat, leer_skits(z)): raise Fallo('Another patch changed the skits after the dub was installed (for example, the Spanish one).\nRemove that patch first, then remove the dub, then reinstall the other patch.\nNothing was changed.')
                N.remove('chat.svo'); os.remove(ruta(resp, 'chat.svo')); di('  chat.svo no longer has the dub: left as it is')
    for n in N: os.replace(ruta(resp, n), ruta(u, n)); di('  restored ' + n)
    if os.path.isfile(nota): os.remove(nota)
    for d in ('stream', 'movie', ''):
        d = os.path.join(resp, d)
        if os.path.isdir(d) and not os.listdir(d): os.rmdir(d)
    di('Done: the game is back to how it was before the dub.')
def main():
    a = sys.argv[1:]; r = '--restore' in a; a = [x for x in a if x != '--restore']; print('Tales of Vesperia PS3 (BLJS10053) - English dub v%s\n' % VERSION)
    try:
        c = a[0] if a else input('Game folder (the one that contains PS3_GAME): ')
        (restaurar if r else instalar)(c)
    except (Fallo, OSError, zipfile.BadZipFile) as e: print('\nERROR: %s' % e); return 1
    except (KeyboardInterrupt, EOFError): print('\nCancelled.'); return 1
    return 0
if __name__ == '__main__': sys.exit(main())
