# Slims the exported cats for phones: slim.py from_folder to_folder. Colours and ear weights come from the nearest old point.
import struct,sys,numpy as np,fast_simplification as fs
from scipy.spatial import cKDTree
LIMIT=[10000,99999,6000,4000,99999]      # head, face, hat, neckwear, whiskers
total=0
for i in range(15):
    d=open(f'{sys.argv[1]}/cat_{i}.bytes','rb').read(); n,=struct.unpack_from('<i',d,4); o=8; out=d[:8]
    for g in range(n):
        v,t=struct.unpack_from('<ii',d,o); o+=8
        P=np.frombuffer(d,'<i2',v*3,o).reshape(-1,3); o+=v*6
        C=np.frombuffer(d,'u1',v*3,o).reshape(-1,3); o+=v*3
        E=np.frombuffer(d,'i1',v,o); o+=v
        T=np.frombuffer(d,'<u2',t*3,o).reshape(-1,3); o+=t*6
        if t>LIMIT[g]:
            p2,t2=fs.simplify((P/20000).astype('f4'),T.astype('i4'),target_count=LIMIT[g],agg=4)
            _,k=cKDTree(P/20000).query(p2)
            P=np.round(p2*20000).astype('<i2'); C=C[k]; E=E[k]; T=t2.astype('<u2')
        total+=len(T); out+=struct.pack('<ii',len(P),len(T))+P.tobytes()+C.tobytes()+E.tobytes()+T.tobytes()
    open(f'{sys.argv[2]}/cat_{i}.bytes','wb').write(out)
print('triangles per cat',total//15)
