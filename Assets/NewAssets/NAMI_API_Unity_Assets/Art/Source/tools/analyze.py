import sys, os, glob, hashlib
from PIL import Image, ImageSequence
import numpy as np
def frames(p):
    im = Image.open(p); return [f.convert('RGBA').copy() for f in ImageSequence.Iterator(im)]
def block(a):
    h,w = a.shape[:2]
    for k in range(min(h,w),1,-1):
        if h%k or w%k: continue
        s = a[::k, ::k]
        if np.array_equal(np.repeat(np.repeat(s,k,0),k,1), a): return k
    return 1
def native(fr):
    a = np.array(fr); k = block(a); return k, a[::k, ::k]
def h(a): return hashlib.md5(a.tobytes()+str(a.shape).encode()).hexdigest()[:10]
if __name__=='__main__':
    for p in sorted(glob.glob(sys.argv[1]+'/*')):
        fs = frames(p); ks=[]; hs=[]
        for f in fs: k,a = native(f); ks.append(k); hs.append(h(a))
        a0 = np.array(fs[0]); alpha = a0[...,3]
        print(f"{os.path.basename(p):16} {fs[0].size} frames={len(fs)} scale={sorted(set(ks))} native={fs[0].size[0]//ks[0]}x{fs[0].size[1]//ks[0]} alpha_min={alpha.min()} transp%={round((alpha==0).mean()*100)} h0={hs[0]}")
